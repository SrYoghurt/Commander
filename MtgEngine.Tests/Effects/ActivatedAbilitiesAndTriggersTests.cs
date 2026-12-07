using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.Networking;
using MtgEngine.Core.State;

namespace MtgEngine.Tests.Effects;

public sealed class ActivatedAbilitiesAndTriggersTests
{
    [Fact]
    public void Fetchland_ShouldPayLifeSacrificeAndPutDualLandIntoPlay()
    {
        var mire = Def("bm", "Bloodstained Mire", "", ["Land"], [], "{T}, Pay 1 life, Sacrifice this land: Search your library for a Swamp or Mountain card, put it onto the battlefield, then shuffle.");
        var crypt = Def("bc", "Blood Crypt", "", ["Land"], ["Swamp", "Mountain"], "As this land enters, you may pay 2 life. If you don't, it enters tapped.");

        var state = CreateBaseState();
        var mireId = state.CreateCardInstance(mire, 0, Zone.Battlefield).InstanceId;
        var cryptId = state.CreateCardInstance(crypt, 0, Zone.Library).InstanceId;
        state.CreateCardInstance(Def("fill2", "Island", "", ["Land"], ["Island"], "", supertypes: ["Basic"]), 0, Zone.Library);

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        var result = engine.ExecuteAction(new ActivateAbilityAction(0, mireId, 0));
        Assert.True(result.IsSuccess, result.ErrorReason);
        Assert.Equal(39, state.Players[0].Life);
        Assert.Equal(Zone.Graveyard, state.GetCard(mireId).CurrentZone);
        Assert.Single(state.Stack);

        PassRound(engine);
        var mireSearch = Assert.Single(state.PendingLibrarySearches);
        Assert.Equal([cryptId], mireSearch.EligibleCardInstanceIds);
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, mireSearch.SearchId, [cryptId], PayLifeForShocklands: true)).IsSuccess);
        Assert.Equal(Zone.Battlefield, state.GetCard(cryptId).CurrentZone);
        Assert.False(state.GetCard(cryptId).IsTapped);
        Assert.Equal(37, state.Players[0].Life);
    }

    [Fact]
    public void EquipSwiftfootBoots_ShouldGrantHexproofAndHasteToControlledCreature()
    {
        var boots = Def("sb", "Swiftfoot Boots", "{2}", ["Artifact"], ["Equipment"], "Equipped creature has hexproof and haste.\nEquip {1}");
        var bear = Def("br", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2");
        var bolt = Def("lb", "Lightning Bolt", "{R}", ["Instant"], [], "Lightning Bolt deals 3 damage to any target.");

        var state = CreateBaseState();
        var bootsId = state.CreateCardInstance(boots, 0, Zone.Battlefield).InstanceId;
        var bearCard = state.CreateCardInstance(bear, 0, Zone.Battlefield);
        bearCard.HasSummoningSickness = true;
        var p1BoltId = state.CreateCardInstance(bolt, 1, Zone.Hand).InstanceId;

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, bootsId, 0, [bearCard.InstanceId])).IsSuccess);
        PassRound(engine);

        Assert.Equal(bearCard.InstanceId, state.GetCard(bootsId).AttachedToId);
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, bearCard, "Haste"));
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, bearCard, "Hexproof"));

        // Criatura equipada con Haste puede atacar inmediatamente
        PassRound(engine); // BeginningOfCombat
        PassRound(engine); // DeclareAttackers
        Assert.True(engine.CanExecuteAction(new DeclareAttackersAction(0, new Dictionary<int, int> { [bearCard.InstanceId] = 1 })));

        // Oponente no puede hacerle objetivo por Hexproof
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        state.Players[1].ManaPool.Add(ManaColor.Red, 1);
        Assert.False(engine.ExecuteAction(new CastSpellAction(1, p1BoltId, [bearCard.InstanceId])).IsSuccess);
    }

    [Fact]
    public void PlaneswalkerLordWindgrace_ShouldTrackLoyaltyAndEnforceOncePerTurn()
    {
        var windgrace = Def("lw", "Lord Windgrace", "{2}{B}{R}{G}", ["Planeswalker"], ["Windgrace"], "", supertypes: ["Legendary"], loyalty: "5");
        var forest = Def("fo", "Forest", "", ["Land"], ["Forest"], "", supertypes: ["Basic"]);

        var state = CreateBaseState();
        var pwId = state.CreateCardInstance(windgrace, 0, Zone.Hand, isCommander: true).InstanceId;
        state.Players[0].CommanderIds.Add(pwId);
        var gyForest1 = state.CreateCardInstance(forest, 0, Zone.Graveyard).InstanceId;
        var gyForest2 = state.CreateCardInstance(forest, 0, Zone.Graveyard).InstanceId;
        state.CreateCardInstance(forest, 0, Zone.Hand);

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        state.Players[0].ManaPool.Add(ManaColor.Red, 1);
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, pwId)).IsSuccess);
        PassRound(engine);

        var pw = state.GetCard(pwId);
        Assert.Equal(5, pw.Counters[CounterType.Loyalty]);

        // Activar -3 devuelve las 2 tierras del cementerio y deja 2 de lealtad
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, pwId, 1)).IsSuccess);
        Assert.Equal(2, pw.Counters[CounterType.Loyalty]);

        // No puede activar otra habilidad de lealtad en el mismo turno
        Assert.False(engine.ExecuteAction(new ActivateAbilityAction(0, pwId, 0)).IsSuccess);

        PassRound(engine);
        var windgraceChoice = Assert.Single(state.PendingCardChoices);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, windgraceChoice.ChoiceId, [gyForest1, gyForest2])).IsSuccess);
        Assert.Equal(Zone.Battlefield, state.GetCard(gyForest1).CurrentZone);
        Assert.Equal(Zone.Battlefield, state.GetCard(gyForest2).CurrentZone);
    }

    [Fact]
    public void KorvoldAndTreasure_ShouldTriggerSacrificeCounterAndDraw()
    {
        var korvold = Def("kv", "Korvold, Fae-Cursed King", "{2}{B}{R}{G}", ["Creature"], ["Dragon", "Noble"], "", "4", "4", ["Legendary"], ["Flying"]);
        var treasure = Def("tr", "Treasure", "", ["Artifact"], ["Treasure"], "{T}, Sacrifice this artifact: Add one mana of any color.");

        var state = CreateBaseState();
        var korvoldId = state.CreateCardInstance(korvold, 0, Zone.Hand, isCommander: true).InstanceId;
        var treasureId = state.CreateCardInstance(treasure, 0, Zone.Battlefield, isToken: true).InstanceId;

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        state.Players[0].ManaPool.Add(ManaColor.Red, 1);
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, korvoldId)).IsSuccess);
        PassRound(engine); // Resuelve Korvold -> encola trigger ETB de sacrificar otro

        Assert.Single(state.Stack);
        PassRound(engine); // Resuelve ETB -> sacrifica Treasure -> encola trigger de +1/+1 y robar

        Assert.Single(state.Stack);
        var handBefore = state.Players[0].Hand.Count;
        PassRound(engine); // Resuelve trigger de sacrificio

        var korvoldCard = state.GetCard(korvoldId);
        Assert.Equal(1, korvoldCard.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne, 0));
        Assert.Equal(5, CardCharacteristicEvaluator.GetEffectivePower(korvoldCard));
        Assert.Equal(handBefore + 1, state.Players[0].Hand.Count);
        Assert.NotEqual(Zone.Battlefield, state.GetCard(treasureId).CurrentZone);
    }

    [Fact]
    public void KujaAndWizardTriggers_ShouldCreateWizardsAndDamageOpponentsOnNoncreatureCast()
    {
        var kuja = Def("kj", "Kuja, Genome Sorcerer // Trance Kuja, Fate Defied", "{2}{B}{R}", ["Creature"], ["Human", "Mutant", "Wizard"], "", "3", "4", ["Legendary"]);
        var opt = Def("op", "Opt", "{U}", ["Instant"], [], "Scry 1. Draw a card.");

        var state = CreateBaseState();
        state.CreateCardInstance(kuja, 0, Zone.Battlefield);
        var optId = state.CreateCardInstance(opt, 0, Zone.Hand).InstanceId;

        var engine = new GameEngine(state);
        engine.StartMatch();

        // Avanzar hasta EndStep de J0
        while (state.CurrentStep != TurnStep.EndStep)
        {
            PassRound(engine);
        }

        // EndStep trigger de Kuja en pila
        Assert.Single(state.Stack);
        PassRound(engine);
        Assert.Contains(state.Battlefield, id => state.GetCard(id).Definition.Name == "Wizard" && state.GetCard(id).IsTapped);

        // En turno de J0 (avanzando a Main1 del siguiente turno de J0 o lanzando Opt ahora en EndStep)
        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, optId)).IsSuccess);
        // En pila: Opt abajo, Wizard ping arriba
        Assert.Equal(2, state.Stack.Count);
        PassRound(engine); // Resuelve ping de Wizard -> 1 daño a J1, J2, J3
        Assert.Equal(39, state.Players[1].Life);
        Assert.Equal(39, state.Players[2].Life);
        Assert.Equal(39, state.Players[3].Life);
    }

    [Fact]
    public void BlasphemousActAndApnapTriggers_ShouldApplyCostReductionAndApnapStackOrder()
    {
        var blasphemous = Def("ba", "Blasphemous Act", "{8}{R}", ["Sorcery"], [], "This spell costs {1} less to cast for each creature on the battlefield.\nBlasphemous Act deals 13 damage to each creature.");
        var bear = Def("br", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2");
        var mayhem = Def("md", "Mayhem Devil", "{1}{B}{R}", ["Creature"], ["Devil"], "", "3", "3");
        var solemn = Def("ss", "Solemn Simulacrum", "{4}", ["Artifact", "Creature"], ["Golem"], "", "2", "2");

        var state = CreateBaseState();
        var actId = state.CreateCardInstance(blasphemous, 0, Zone.Hand).InstanceId;
        for (var i = 0; i < 6; i++)
        {
            state.CreateCardInstance(bear, i % 4, Zone.Battlefield);
        }

        // Con 6 criaturas + Solemn P0 + Solemn P2 = 8 criaturas => Blasphemous Act cuesta solo {R}
        state.CreateCardInstance(solemn, 0, Zone.Battlefield);
        state.CreateCardInstance(solemn, 2, Zone.Battlefield);
        _ = mayhem;

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        state.Players[0].ManaPool.Add(ManaColor.Red, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, actId)).IsSuccess);
        PassRound(engine); // Resuelve Blasphemous Act -> mueren ambos Solemn Simulacrum -> APNAP: P0 abajo, P2 arriba

        Assert.Equal(2, state.Stack.Count);
        Assert.Equal(0, state.Stack[0].ControllerId); // Active Player abajo
        Assert.Equal(2, state.Stack[1].ControllerId); // Non-Active Player arriba (resuelve primero)
    }

    [Theory]
    [InlineData(0, "Food")]
    [InlineData(1, "Treasure")]
    public void ValgavothAndLandfall_ShouldTriggerOncePerOpponentTurnAndCreateTokens(int tokenOption, string expectedToken)
    {
        var valgavoth = Def("vg", "Valgavoth, Harrower of Souls", "{2}{B}{R}", ["Creature"], ["Elder", "Demon"], "", "4", "4", ["Legendary"], ["Flying"]);
        var provisioner = Def("tp", "Tireless Provisioner", "{2}{G}", ["Creature"], ["Elf", "Scout"], "", "3", "2");
        var bolt = Def("lb", "Lightning Bolt", "{R}", ["Instant"], [], "Lightning Bolt deals 3 damage to any target.");
        var forest = Def("fo", "Forest", "", ["Land"], ["Forest"], "", supertypes: ["Basic"]);

        var state = CreateBaseState();
        var valgavothId = state.CreateCardInstance(valgavoth, 0, Zone.Battlefield).InstanceId;
        state.CreateCardInstance(provisioner, 0, Zone.Battlefield);
        var forestId = state.CreateCardInstance(forest, 0, Zone.Hand).InstanceId;
        var p0Bolt1 = state.CreateCardInstance(bolt, 0, Zone.Hand).InstanceId;
        var p0Bolt2 = state.CreateCardInstance(bolt, 0, Zone.Hand).InstanceId;

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        // Landfall de Tireless Provisioner crea Treasure
        Assert.True(engine.ExecuteAction(new PlayLandAction(0, forestId)).IsSuccess);
        Assert.Single(state.Stack);
        PassRound(engine);
        var provisionerChoice = Assert.Single(state.PendingOptionChoices);
        Assert.Equal(new[] { "Food", "Treasure" }, provisionerChoice.Options);
        var invalidChoice = engine.ExecuteAction(new ResolveOptionChoiceAction(0, provisionerChoice.ChoiceId, 2));
        Assert.False(invalidChoice.IsSuccess);
        Assert.Equal(ActionErrorCode.InvalidOptionChoice, invalidChoice.ErrorCode);
        Assert.Single(state.PendingOptionChoices);
        Assert.True(engine.ExecuteAction(new ResolveOptionChoiceAction(0, provisionerChoice.ChoiceId, tokenOption)).IsSuccess);
        Assert.Contains(state.Battlefield, id => state.GetCard(id).Definition.Name == expectedToken);
        Assert.Equal(40, state.Players[0].Life);
        Assert.All(state.Players.Skip(1), player => Assert.Equal(40, player.Life));

        // Avanzar al turno de J1 (Main1)
        while (state.Players[state.ActivePlayerIndex].PlayerId != 1 || state.CurrentStep != TurnStep.Main1)
        {
            PassRound(engine);
        }

        Assert.True(engine.ExecuteAction(new PassPriorityAction(1)).IsSuccess); // Prioridad a J2
        Assert.True(engine.ExecuteAction(new PassPriorityAction(2)).IsSuccess); // Prioridad a J3
        Assert.True(engine.ExecuteAction(new PassPriorityAction(3)).IsSuccess); // Prioridad a J0

        // J0 lanza dos Bolts a J1 durante el turno de J1 -> Valgavoth solo dispara la primera vez
        state.Players[0].ManaPool.Add(ManaColor.Red, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, p0Bolt1, [1])).IsSuccess);
        PassRound(engine); // Resuelve Bolt 1 -> Valgavoth dispara
        Assert.Single(state.Stack);
        var handBefore = state.Players[0].Hand.Count;
        PassRound(engine); // Resuelve Valgavoth (+1/+1 y roba)

        Assert.Equal(1, state.GetCard(valgavothId).Counters.GetValueOrDefault(CounterType.PlusOnePlusOne, 0));
        Assert.Equal(handBefore + 1, state.Players[0].Hand.Count);

        // Segundo Bolt en el mismo turno de J1 NO dispara Valgavoth otra vez
        Assert.True(engine.ExecuteAction(new PassPriorityAction(1)).IsSuccess);
        Assert.True(engine.ExecuteAction(new PassPriorityAction(2)).IsSuccess);
        Assert.True(engine.ExecuteAction(new PassPriorityAction(3)).IsSuccess);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, p0Bolt2, [1])).IsSuccess);
        PassRound(engine); // Resuelve Bolt 2
        Assert.Empty(state.Stack);
    }

    [Fact]
    public void DeckSpells_ShouldResolveHarrowExsanguinateAndReanimate()
    {
        var harrow = Def("ha", "Harrow", "{2}{G}", ["Instant"], [], "");
        var exsanguinate = Def("ex", "Exsanguinate", "{X}{B}{B}", ["Sorcery"], [], "");
        var reanimate = Def("re", "Reanimate", "{B}", ["Sorcery"], [], "");
        var bear = Def("br", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2");
        var forest = Def("fo", "Forest", "", ["Land"], ["Forest"], "", supertypes: ["Basic"]);

        var state = CreateBaseState();
        var harrowId = state.CreateCardInstance(harrow, 0, Zone.Hand).InstanceId;
        var exId = state.CreateCardInstance(exsanguinate, 0, Zone.Hand).InstanceId;
        var reanimateId = state.CreateCardInstance(reanimate, 0, Zone.Hand).InstanceId;
        var gyBearId = state.CreateCardInstance(bear, 1, Zone.Graveyard).InstanceId;
        var forestId = state.CreateCardInstance(forest, 0, Zone.Battlefield).InstanceId;
        state.CreateCardInstance(forest, 0, Zone.Library);
        state.CreateCardInstance(forest, 0, Zone.Library);

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        state.Players[0].ManaPool.Add(ManaColor.Green, 3);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, harrowId, AdditionalCostCardId: forestId)).IsSuccess);
        Assert.Equal(Zone.Graveyard, state.GetCard(forestId).CurrentZone);
        PassRound(engine);
        var harrowSearch = Assert.Single(state.PendingLibrarySearches);
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, harrowSearch.SearchId, harrowSearch.EligibleCardInstanceIds.Take(2).ToArray())).IsSuccess);
        Assert.Equal(2, state.Battlefield.Count(id => CardTypeHelper.IsLand(state.GetCard(id).Definition) && !state.GetCard(id).IsTapped));

        state.Players[0].ManaPool.Add(ManaColor.Black, 5);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, exId, XValue: 3)).IsSuccess);
        PassRound(engine);
        Assert.Equal(37, state.Players[1].Life);
        Assert.Equal(49, state.Players[0].Life);

        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, reanimateId, [gyBearId])).IsSuccess);
        PassRound(engine);
        Assert.Equal(Zone.Battlefield, state.GetCard(gyBearId).CurrentZone);
        Assert.Equal(0, state.GetCard(gyBearId).ControllerId);
    }

    [Fact]
    public void NonTapCreatureAbilities_ShouldActivateEvenWhenTappedOrSummoningSick()
    {
        var beledros = Def("bw", "Beledros Witherbloom", "{5}{B}{G}", ["Creature"], ["Dragon"], "", "4", "4", ["Legendary"]);
        var cavalier = Def("cf", "Cavalier of Flame", "{2}{R}{R}{R}", ["Creature"], ["Elemental"], "", "6", "5");
        var esg = Def("esg", "Elvish Spirit Guide", "{2}{G}", ["Creature"], ["Elf", "Spirit"], "", "2", "2");
        var forest = Def("fo", "Forest", "", ["Land"], ["Forest"], "", supertypes: ["Basic"]);

        var state = CreateBaseState();
        var beledrosCard = state.CreateCardInstance(beledros, 0, Zone.Battlefield);
        beledrosCard.IsTapped = true;
        beledrosCard.HasSummoningSickness = true;

        var cavalierCard = state.CreateCardInstance(cavalier, 0, Zone.Battlefield);
        cavalierCard.IsTapped = true;
        cavalierCard.HasSummoningSickness = true;

        var landCard = state.CreateCardInstance(forest, 0, Zone.Battlefield);
        landCard.IsTapped = true;

        var esgId = state.CreateCardInstance(esg, 0, Zone.Hand).InstanceId;

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        // Beledros gira no requerida: activa estando girada y con mareo de invocación (1 vez/turno)
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, beledrosCard.InstanceId, 0)).IsSuccess);
        Assert.False(engine.CanExecuteAction(new ActivateAbilityAction(0, beledrosCard.InstanceId, 0)));
        PassRound(engine);
        Assert.Equal(30, state.Players[0].Life);
        Assert.False(landCard.IsTapped);

        // Cavalier of Flame activa +1/+0 y Haste sin requerir giro
        state.Players[0].ManaPool.Add(ManaColor.Red, 2);
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, cavalierCard.InstanceId, 0)).IsSuccess);
        PassRound(engine);
        Assert.Equal(7, CardCharacteristicEvaluator.GetEffectivePower(cavalierCard));
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, cavalierCard, "Haste"));

        // Elvish Spirit Guide exilia de la mano para dar {G}
        Assert.True(engine.ExecuteAction(new ActivateHandAbilityAction(0, esgId, 0)).IsSuccess);
        Assert.Equal(Zone.Exile, state.GetCard(esgId).CurrentZone);
        Assert.Equal(1, state.Players[0].ManaPool.Green);
    }

    [Fact]
    public void MatchJsonSerializer_ShouldRoundTripActivateAbilityAndTriggerEvents()
    {
        var action = new ActivateAbilityAction(1, 42, 0, [99], ManaColor.Blue);
        var jsonAction = MatchJsonSerializer.SerializeAction(action);
        var backAction = Assert.IsType<ActivateAbilityAction>(MatchJsonSerializer.DeserializeAction(jsonAction));
        Assert.Equal(42, backAction.PermanentId);
        Assert.Equal(ManaColor.Blue, backAction.ManaChoice);

        var optionAction = new ResolveOptionChoiceAction(1, 23, 1);
        var optionRoundTrip = Assert.IsType<ResolveOptionChoiceAction>(
            MatchJsonSerializer.DeserializeAction(MatchJsonSerializer.SerializeAction(optionAction)));
        Assert.Equal(optionAction, optionRoundTrip);

        GameEvent[] events =
        [
            new AbilityActivatedEvent(1, 42, 1, "Equip {1}", [99]),
            new TriggerPutOnStackEvent(2, 10, 0, "ETB: Sacrificar"),
            new PermanentSacrificedEvent(5, 0, "Treasure", false)
        ];
        var jsonEvents = MatchJsonSerializer.SerializeEvents(events);
        var backEvents = MatchJsonSerializer.DeserializeEvents(jsonEvents);
        Assert.Equal(3, backEvents.Count);
        Assert.IsType<AbilityActivatedEvent>(backEvents[0]);
        Assert.IsType<TriggerPutOnStackEvent>(backEvents[1]);
        Assert.IsType<PermanentSacrificedEvent>(backEvents[2]);
    }

    private static GameState CreateBaseState()
    {
        var players = Enumerable.Range(0, 4).Select(i => new PlayerState(i, $"J{i + 1}")).ToList();
        var state = new GameState(players);
        var filler = Def("filler", "Island", "", ["Land"], ["Island"], "", supertypes: ["Basic"]);
        foreach (var p in players)
        {
            for (var i = 0; i < 12; i++)
            {
                state.CreateCardInstance(filler, p.PlayerId, Zone.Library);
            }
        }

        return state;
    }

    private static void AdvanceToMain1(GameEngine engine)
    {
        PassRound(engine);
        PassRound(engine);
    }

    private static void PassRound(GameEngine engine)
    {
        for (var i = 0; i < 4; i++)
        {
            var holderId = engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId;
            var res = engine.ExecuteAction(new PassPriorityAction(holderId));
            Assert.True(res.IsSuccess, res.ErrorReason);
        }
    }

    private static CardDefinition Def(
        string id,
        string name,
        string manaCost,
        string[] types,
        string[] subtypes,
        string oracleText,
        string? power = null,
        string? toughness = null,
        string[]? supertypes = null,
        string[]? keywords = null,
        string? loyalty = null) => new()
    {
        OracleId = id,
        ScryfallId = id,
        Name = name,
        ManaCost = manaCost,
        TypeLine = string.Join(" ", types),
        Types = types,
        Subtypes = subtypes,
        Supertypes = supertypes ?? [],
        Keywords = keywords ?? [],
        OracleText = oracleText,
        BasePower = power,
        BaseToughness = toughness,
        BaseLoyalty = loyalty
    };
}
