using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using static MtgEngine.Tests.Support.FourPlayerMatchHelper;

namespace MtgEngine.Tests.Effects;

public sealed class DeckCardsBlockTwoTests
{
    [Fact]
    public void BloodArtist_GaryDevotion_And_SyrKonrad_ShouldResolvePerOracle()
    {
        var (engine, state) = CreateMain1();
        var artist = state.CreateCardInstance(Def("ba", "Blood Artist", ["Creature"], "0", "1", manaCost: "{1}{B}", mv: 2), 0, Zone.Battlefield);
        var hybrid = state.CreateCardInstance(Def("hy", "Rakdos Cackler", ["Creature"], "1", "1", manaCost: "{B/R}", mv: 1), 0, Zone.Battlefield);
        var konrad = state.CreateCardInstance(Def("sk", "Syr Konrad, the Grim", ["Creature"], "5", "4", manaCost: "{3}{B}{B}", mv: 5), 0, Zone.Battlefield);
        var garyHand = state.CreateCardInstance(Def("gm", "Gray Merchant of Asphodel", ["Creature"], "2", "4", manaCost: "{3}{B}{B}", mv: 5), 0, Zone.Hand).InstanceId;
        var oppBear = state.CreateCardInstance(Def("ob", "Grizzly Bears", ["Creature"], "2", "2"), 1, Zone.Battlefield).InstanceId;
        var bolt = state.CreateCardInstance(Def("lb", "Lightning Bolt", ["Instant"], manaCost: "{R}", mv: 1), 0, Zone.Hand).InstanceId;
        var millCreature = state.CreateCardInstance(Def("mc", "Llanowar Elves", ["Creature"], "1", "1"), 0, Zone.Library);
        var gyCreature = state.CreateCardInstance(Def("gc", "Runeclaw Bear", ["Creature"], "2", "2"), 0, Zone.Graveyard);
        _ = artist; _ = hybrid; _ = konrad;

        // 1) Gary ETB: devocion a negro = Blood Artist (1) + hybrid {B/R} (1) + Konrad (2) + Gary (2) = 6
        // 3 oponentes pierden 6 (quedan en 34) y J0 gana 18 (40 -> 58)
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 5);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, garyHand)).IsSuccess);
        PassRound(engine); // resuelve Gary -> ETB en pila
        PassRound(engine); // resuelve ETB de Gary
        Assert.Equal(34, state.GetPlayer(1).Life);
        Assert.Equal(34, state.GetPlayer(2).Life);
        Assert.Equal(34, state.GetPlayer(3).Life);
        Assert.Equal(58, state.GetPlayer(0).Life);

        // 2) Lightning Bolt mata Grizzly Bears rival -> disparan Blood Artist y Syr Konrad
        state.GetPlayer(0).ManaPool.Add(ManaColor.Red, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, bolt, [oppBear])).IsSuccess);
        PassRound(engine); // resuelve Bolt -> muere oppBear -> triggers de Blood Artist y Syr Konrad
        PassRound(engine); // resuelve el trigger superior
        if (state.PendingTargetChoices.Count > 0)
        {
            var baChoice = Assert.Single(state.PendingTargetChoices);
            Assert.True(engine.ExecuteAction(new ResolveTargetChoiceAction(0, baChoice.ChoiceId, 2, TargetIsPlayer: true)).IsSuccess);
        }
        PassRound(engine); // resuelve el segundo trigger
        if (state.PendingTargetChoices.Count > 0)
        {
            var baChoice = Assert.Single(state.PendingTargetChoices);
            Assert.True(engine.ExecuteAction(new ResolveTargetChoiceAction(0, baChoice.ChoiceId, 2, TargetIsPlayer: true)).IsSuccess);
        }

        // J2 perdió 1 por Blood Artist y 1 por Syr Konrad (34 -> 32); J1/J3 perdieron 1 por Konrad (34 -> 33); J0 ganó 1 por Blood Artist (58 -> 59)
        Assert.Equal(33, state.GetPlayer(1).Life);
        Assert.Equal(32, state.GetPlayer(2).Life);
        Assert.Equal(33, state.GetPlayer(3).Life);
        Assert.Equal(59, state.GetPlayer(0).Life);

        // 3) Syr Konrad dispara cuando una criatura cae al cementerio desde biblioteca (mill) o sale del propio cementerio
        var libBefore = state.GetPlayer(0).Library;
        libBefore.Remove(millCreature.InstanceId);
        libBefore.Add(millCreature.InstanceId); // asegurar en el tope
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 2);
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, konrad.InstanceId, 0)).IsSuccess);
        PassRound(engine); // cada jugador muele 1 -> millCreature va al cementerio -> trigger Konrad
        PassRound(engine); // resuelve Konrad -> -1 a cada oponente
        Assert.Equal(32, state.GetPlayer(1).Life);

        // Criatura sale del cementerio de J0 (ej. Bojuka Bog o Regrowth) -> dispara Konrad
        var reanimate = state.CreateCardInstance(Def("re", "Reanimate", ["Sorcery"], manaCost: "{B}", mv: 1), 0, Zone.Hand).InstanceId;
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, reanimate, [gyCreature.InstanceId])).IsSuccess);
        PassRound(engine); // Reanimate saca gyCreature del cementerio -> trigger Konrad
        PassRound(engine); // resuelve Konrad -> -1 a cada oponente
        Assert.Equal(31, state.GetPlayer(1).Life);
    }

    [Fact]
    public void BrashTaunter_FearOfBurningAlive_RollercrusherDelirium_And_RoilingVortex_ShouldWork()
    {
        var (engine, state) = CreateMain1();
        // Sembrar 4 tipos distintos en cementerio de J0 para activar Delirium (Artifact, Creature, Instant, Land)
        state.CreateCardInstance(Def("d1", "Sol Ring", ["Artifact"]), 0, Zone.Graveyard);
        state.CreateCardInstance(Def("d2", "Bear", ["Creature"]), 0, Zone.Graveyard);
        state.CreateCardInstance(Def("d3", "Opt", ["Instant"]), 0, Zone.Graveyard);
        state.CreateCardInstance(Def("d4", "Mountain", ["Land"]), 0, Zone.Graveyard);

        var taunter = state.CreateCardInstance(Def("bt", "Brash Taunter", ["Creature"], "1", "1", keywords: ["Indestructible"]), 0, Zone.Battlefield);
        var fear = state.CreateCardInstance(Def("fb", "Fear of Burning Alive", ["Enchantment", "Creature"], "4", "4"), 0, Zone.Battlefield);
        var roller = state.CreateCardInstance(Def("rr", "The Rollercrusher Ride", ["Enchantment"]), 0, Zone.Battlefield);
        var vortex = state.CreateCardInstance(Def("rv", "Roiling Vortex", ["Enchantment"]), 0, Zone.Battlefield);
        var oppCreature = state.CreateCardInstance(Def("oc", "Hill Giant", ["Creature"], "3", "3"), 1, Zone.Battlefield);
        var bolt = state.CreateCardInstance(Def("lb", "Lightning Bolt", ["Instant"], manaCost: "{R}", mv: 1), 0, Zone.Hand).InstanceId;
        var freeSpell = state.CreateCardInstance(Def("fs", "Mox Amber", ["Artifact"], manaCost: "{0}", mv: 0), 0, Zone.Hand).InstanceId;
        _ = fear; _ = roller; _ = vortex;

        // 1) Lightning Bolt pagado ({R}) a Brash Taunter: NO dispara Roiling Vortex (se pagó maná).
        //    The Rollercrusher Ride (Delirium) duplica el daño no-combate (3 -> 6) sobre Brash Taunter (Indestructible).
        //    Brash Taunter dispara y refleja 6 (duplicado a 12 por Rollercrusher) a J1!
        //    Al recibir J1 daño no-combate de fuente de J0 con Delirium, Fear of Burning Alive dispara sobre criatura de J1 (Hill Giant)!
        state.GetPlayer(0).ManaPool.Add(ManaColor.Red, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, bolt, [taunter.InstanceId])).IsSuccess);
        PassRound(engine); // resuelve Bolt -> 6 daño a Taunter -> dispara Taunter
        Assert.Equal(40, state.GetPlayer(0).Life); // Roiling Vortex NO disparó por Bolt pagado
        PassRound(engine); // resuelve trigger Taunter -> elegir oponente
        var taunterChoice = Assert.Single(state.PendingTargetChoices);
        Assert.DoesNotContain(0, taunterChoice.EligiblePlayerIds);
        Assert.True(engine.ExecuteAction(new ResolveTargetChoiceAction(0, taunterChoice.ChoiceId, 1, TargetIsPlayer: true)).IsSuccess);
        // Taunter hace 6*2 = 12 daño a J1 -> dispara Fear of Burning Alive (única criatura de J1: Hill Giant muere automáticamente)
        Assert.Equal(28, state.GetPlayer(1).Life);
        PassRound(engine); // resuelve trigger Fear of Burning Alive -> mata a Hill Giant
        Assert.Equal(Zone.Graveyard, oppCreature.CurrentZone);

        // 2) Hechizo con 0 maná gastado (Mox Amber {0}) -> SÍ dispara Roiling Vortex (5 daño * 2 por Delirium de J0 = 10)
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, freeSpell)).IsSuccess);
        PassRound(engine); // resuelve trigger de Roiling Vortex (en tope sobre Mox Amber)
        Assert.Equal(30, state.GetPlayer(0).Life);
    }

    [Fact]
    public void AllWillBeOne_ShouldTriggerOnCountersAddedAndDamageChosenOpponentOrCreature()
    {
        var (engine, state) = CreateMain1();
        state.CreateCardInstance(Def("awbo", "All Will Be One", ["Enchantment"]), 0, Zone.Battlefield);
        var targetCreature = state.CreateCardInstance(Def("tc", "Bear", ["Creature"], "2", "2"), 0, Zone.Battlefield);
        var shield = state.CreateCardInstance(Def("tus", "Take Up the Shield", ["Instant"], manaCost: "{1}{W}", mv: 2), 0, Zone.Hand).InstanceId;
        var oppElf = state.CreateCardInstance(Def("oe", "Llanowar Elves", ["Creature"], "1", "1"), 2, Zone.Battlefield);

        state.GetPlayer(0).ManaPool.Add(ManaColor.White, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, shield, [targetCreature.InstanceId])).IsSuccess);
        PassRound(engine); // Take Up the Shield pone +1/+1 -> dispara All Will Be One
        PassRound(engine); // resuelve All Will Be One -> PendingTargetChoice (solo oponentes o sus criaturas)

        var choice = Assert.Single(state.PendingTargetChoices);
        Assert.DoesNotContain(0, choice.EligiblePlayerIds);
        Assert.DoesNotContain(targetCreature.InstanceId, choice.EligibleCardIds);
        Assert.Contains(oppElf.InstanceId, choice.EligibleCardIds);

        Assert.True(engine.ExecuteAction(new ResolveTargetChoiceAction(0, choice.ChoiceId, oppElf.InstanceId, TargetIsPlayer: false)).IsSuccess);
        Assert.Equal(Zone.Graveyard, oppElf.CurrentZone);
    }

    [Fact]
    public void Chatterfang_GarruksUprising_TranceKuja_And_BalothPrime_ShouldApplyCorrectRules()
    {
        var (engine, state) = CreateMain1();
        state.CreateCardInstance(Def("cf", "Chatterfang, Squirrel General", ["Creature"], "3", "3"), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("gu", "Garruk's Uprising", ["Enchantment"]), 0, Zone.Battlefield);
        var kuja = state.CreateCardInstance(Def("kj", "Kuja, Genome Sorcerer // Trance Kuja, Fate Defied", ["Creature"], "3", "4", subtypes: ["Wizard"]), 0, Zone.Battlefield);
        kuja.IsTransformed = true;
        var baloth = state.CreateCardInstance(Def("bp", "Baloth Prime", ["Creature"], "5", "5"), 0, Zone.Battlefield);
        baloth.IsTapped = true;
        var landToSac = state.CreateCardInstance(Def("f1", "Forest", ["Land"], subtypes: ["Forest"]), 0, Zone.Battlefield);

        var handBefore = state.GetPlayer(0).Hand.Count;
        // Activar Baloth Prime ({4}, Sacrificar tierra): dispara trigger de Baloth Prime -> crea Beast 4/4 girado + endereza Baloth Prime.
        // Chatterfang crea además 1 Squirrel 1/1 (sin bucle infinito).
        // Garruk's Uprising dispara SOLO por el Beast 4/4 (power >= 4), NO por el Squirrel 1/1!
        state.GetPlayer(0).ManaPool.Add(ManaColor.Green, 4);
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, baloth.InstanceId, 0, CostCardIds: [landToSac.InstanceId])).IsSuccess);
        PassRound(engine); // resuelve trigger Baloth Prime (crea Beast 4/4 girado + Squirrel 1/1, endereza Baloth Prime)
        Assert.False(baloth.IsTapped);
        var beast = state.Battlefield.Select(state.GetCard).Single(c => c.Definition.Name == "Beast");
        var squirrel = state.Battlefield.Select(state.GetCard).Single(c => c.Definition.Name == "Squirrel");
        Assert.True(beast.IsTapped);
        Assert.Equal(1, CardCharacteristicEvaluator.GetEffectivePower(state, squirrel));

        // Resolver trigger de Garruk's Uprising (1 solo robo por Beast 4/4) + habilidad de Baloth (+2 vida)
        PassRound(engine);
        PassRound(engine);
        Assert.Equal(handBefore + 1, state.GetPlayer(0).Hand.Count);
        Assert.Equal(42, state.GetPlayer(0).Life);

        // Trance Kuja duplica daño de cualquier Wizard en DamageReplacementCalculator (no solo tokens)
        var wizardDmg = DamageReplacementCalculator.ComputeModifiedDamage(state, kuja, 1, 3, isCombatDamage: true);
        Assert.Equal(6, wizardDmg);
    }

    [Fact]
    public void Vega_Baral_FaerieMastermind_And_PlanetaryAnnihilation_ShouldWorkEndToEnd()
    {
        var (engine, state) = CreateMain1();
        state.CreateCardInstance(Def("vg", "Vega, the Watcher", ["Creature"], "2", "2"), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("br", "Baral, Chief of Compliance", ["Creature"], "1", "3"), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("fm", "Faerie Mastermind", ["Creature"], "2", "1"), 1, Zone.Battlefield);

        // 1) Lanzar hechizo desde mano NO dispara Vega; lanzarlo desde Command Zone SÍ dispara Vega
        var handSpell = state.CreateCardInstance(Def("hs", "Sol Ring", ["Artifact"], manaCost: "{1}", mv: 1), 0, Zone.Hand).InstanceId;
        var cmdr = state.CreateCardInstance(Def("cm", "Isamaru", ["Creature"], "2", "2", manaCost: "{W}", mv: 1, supertypes: ["Legendary"]), 0, Zone.Command, isCommander: true);
        state.GetPlayer(0).CommanderIds.Add(cmdr.InstanceId);

        var p0HandBefore = state.GetPlayer(0).Hand.Count;
        var p1HandBefore = state.GetPlayer(1).Hand.Count;
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, handSpell)).IsSuccess);
        PassRound(engine); // Sol Ring desde mano -> Vega no dispara
        Assert.Equal(p0HandBefore - 1, state.GetPlayer(0).Hand.Count);

        state.GetPlayer(0).ManaPool.Add(ManaColor.White, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, cmdr.InstanceId)).IsSuccess);
        PassRound(engine); // resuelve trigger de Vega -> J0 roba su 2ª carta del turno (ya robó en Draw Step) -> dispara Faerie Mastermind de J1!
        PassRound(engine); // resuelve Faerie Mastermind -> J1 roba 1
        PassRound(engine); // resuelve Isamaru
        Assert.Equal(p0HandBefore, state.GetPlayer(0).Hand.Count);
        Assert.Equal(p1HandBefore + 1, state.GetPlayer(1).Hand.Count);

        // 2) Baral dispara cuando J0 contrarresta un hechizo -> roba 1 y abre elección de descarte de 1
        var oppSpell = state.CreateCardInstance(Def("os", "Opt", ["Instant"], manaCost: "{U}", mv: 1), 1, Zone.Hand).InstanceId;
        var counter = state.CreateCardInstance(Def("cs", "Counterspell", ["Instant"], manaCost: "{U}{U}", mv: 2), 0, Zone.Hand).InstanceId;
        state.GetPlayer(1).ManaPool.Add(ManaColor.Blue, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Blue, 2);
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess); // pasar prioridad a J1
        Assert.True(engine.ExecuteAction(new CastSpellAction(1, oppSpell)).IsSuccess);
        var optStackId = state.Stack[^1].StackItemId;
        Assert.True(engine.ExecuteAction(new PassPriorityAction(1)).IsSuccess);
        Assert.True(engine.ExecuteAction(new PassPriorityAction(2)).IsSuccess);
        Assert.True(engine.ExecuteAction(new PassPriorityAction(3)).IsSuccess);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, counter, [optStackId])).IsSuccess);
        PassRound(engine); // Counterspell contrarresta Opt -> dispara Baral
        PassRound(engine); // resuelve Baral -> roba 1 y abre PendingCardChoice de descarte 1
        var baralDiscard = Assert.Single(state.PendingCardChoices);
        var toDiscard = baralDiscard.EligibleCardInstanceIds[0];
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, baralDiscard.ChoiceId, [toDiscard])).IsSuccess);
        Assert.Equal(Zone.Graveyard, state.GetCard(toDiscard).CurrentZone);

        // 3) Planetary Annihilation: J1 tiene 8 tierras -> debe elegir 6 para conservar y sacrificar las 2 restantes, y todas las criaturas reciben 6 de daño
        var p1Lands = Enumerable.Range(0, 8)
            .Select(i => state.CreateCardInstance(Def($"l{i}", "Island", ["Land"], subtypes: ["Island"]), 1, Zone.Battlefield).InstanceId)
            .ToArray();
        var paId = state.CreateCardInstance(Def("pa", "Planetary Annihilation", ["Sorcery"], manaCost: "{3}{R}{R}", mv: 5), 0, Zone.Hand).InstanceId;
        state.GetPlayer(0).ManaPool.Add(ManaColor.Red, 5);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, paId)).IsSuccess);
        PassRound(engine);

        // Isamaru (comandante 2/2) muere por los 6 de daño -> J0 resuelve reemplazo de Command Zone antes de la elección de tierras
        var cmdrChoice = Assert.Single(state.PendingCommanderReplacements);
        Assert.True(engine.ExecuteAction(new ChooseCommanderZoneReplacementAction(0, cmdrChoice.CardInstanceId, MoveToCommandZone: false)).IsSuccess);

        var paChoice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(1, paChoice.PlayerId);
        Assert.Equal(6, paChoice.MinSelect);
        Assert.Equal(6, paChoice.MaxSelect);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(1, paChoice.ChoiceId, p1Lands.Take(6).ToArray())).IsSuccess);
        Assert.Equal(6, state.Battlefield.Count(id => state.GetCard(id).ControllerId == 1 && CardFaceHelper.IsLand(state.GetCard(id))));
        Assert.Equal(Zone.Graveyard, state.GetCard(p1Lands[6]).CurrentZone);
        Assert.Equal(Zone.Graveyard, state.GetCard(p1Lands[7]).CurrentZone);
        Assert.Equal(Zone.Graveyard, cmdr.CurrentZone);
    }
}
