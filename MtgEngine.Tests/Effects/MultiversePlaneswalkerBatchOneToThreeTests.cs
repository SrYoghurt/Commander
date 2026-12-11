using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using static MtgEngine.Tests.Support.EngineTestDriver;
using static MtgEngine.Tests.Support.FourPlayerMatchHelper;

namespace MtgEngine.Tests.Effects;

/// <summary>
/// P-21: lotes 1 a 3 de planeswalkers de Multiverse Reforged (incluyendo estáticas de Ugin Ineffable y Elspeth Storm Slayer).
/// </summary>
public sealed class MultiversePlaneswalkerBatchOneToThreeTests
{
    [Fact]
    public void P21_AjaniUnrelentingPlusOneCreatesCadetAndBuffsYourCreaturesOnly()
    {
        var (engine, state) = CreateMain1();
        var ajani = CreatePlaneswalker(state, "Ajani Unrelenting", "Ajani", 5);
        var bear = state.CreateCardInstance(Def("bear", "Grizzly Bears", ["Creature"], "2", "2"), 0, Zone.Battlefield);
        var opponentBear = state.CreateCardInstance(Def("opp-bear", "Opponent Bears", ["Creature"], "2", "2"), 1, Zone.Battlefield);

        Run(engine, new ActivateAbilityAction(0, ajani.InstanceId, 0));
        ResolveTopOfStack(engine);

        Assert.Equal(6, ajani.Counters[CounterType.Loyalty]);
        var cadet = Assert.Single(state.Battlefield.Select(state.GetCard), card => card.Definition.Name == "Cadet");
        Assert.Equal(3, CardCharacteristicEvaluator.GetEffectivePower(state, cadet));
        Assert.Equal(3, CardCharacteristicEvaluator.GetEffectivePower(state, bear));
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, cadet, "Haste"));
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, bear, "Haste"));
        Assert.Equal(2, CardCharacteristicEvaluator.GetEffectivePower(state, opponentBear));
        Assert.False(CardCharacteristicEvaluator.HasKeyword(state, opponentBear, "Haste"));
    }

    [Fact]
    public void P21_AjaniUnrelentingMinusTwoDiscardsHandAndDrawsPerCreature()
    {
        var (engine, state) = CreateMain1();
        var ajani = CreatePlaneswalker(state, "Ajani Unrelenting", "Ajani", 5);
        state.CreateCardInstance(Def("bear", "Grizzly Bears", ["Creature"], "2", "2"), 0, Zone.Battlefield);
        var handA = state.CreateCardInstance(Def("hand-a", "Hand A", ["Instant"]), 0, Zone.Hand);
        var handB = state.CreateCardInstance(Def("hand-b", "Hand B", ["Sorcery"]), 0, Zone.Hand);
        var library = Enumerable.Range(0, 3)
            .Select(i => state.CreateCardInstance(Def($"lib-{i}", $"Library {i}", ["Sorcery"]), 0, Zone.Library))
            .ToArray();

        Run(engine, new ActivateAbilityAction(0, ajani.InstanceId, 1));
        ResolveTopOfStack(engine);

        Assert.Equal(3, ajani.Counters[CounterType.Loyalty]);
        Assert.Equal(Zone.Graveyard, handA.CurrentZone);
        Assert.Equal(Zone.Graveyard, handB.CurrentZone);
        Assert.Equal(2, library.Count(card => card.CurrentZone == Zone.Hand));
        Assert.Equal(1, library.Count(card => card.CurrentZone == Zone.Library));
    }

    [Fact]
    public void P21_AjaniUnrelentingMinusThreeDamagesEveryCreatureExceptYourTokens()
    {
        var (engine, state) = CreateMain1();
        var ajani = CreatePlaneswalker(state, "Ajani Unrelenting", "Ajani", 5);
        var own = state.CreateCardInstance(Def("own", "Own Giant", ["Creature"], "4", "4"), 0, Zone.Battlefield);
        var ownToken = state.CreateCardInstance(Def("own-tok", "Own Token", ["Creature"], "4", "4"), 0, Zone.Battlefield, isToken: true);
        var opponent = state.CreateCardInstance(Def("opp", "Opponent Giant", ["Creature"], "4", "4"), 1, Zone.Battlefield);
        var opponentToken = state.CreateCardInstance(Def("opp-tok", "Opponent Token", ["Creature"], "4", "4"), 1, Zone.Battlefield, isToken: true);

        Run(engine, new ActivateAbilityAction(0, ajani.InstanceId, 2));
        ResolveTopOfStack(engine);

        Assert.Equal(2, ajani.Counters[CounterType.Loyalty]);
        Assert.Equal(Zone.Graveyard, own.CurrentZone);
        Assert.Equal(Zone.Graveyard, opponent.CurrentZone);
        Assert.Equal(Zone.Graveyard, opponentToken.CurrentZone);
        Assert.Equal(Zone.Battlefield, ownToken.CurrentZone);
        var cadet = Assert.Single(state.Battlefield.Select(state.GetCard), card => card.Definition.Name == "Cadet");
        Assert.Equal(0, cadet.DamageMarked);
    }

    [Fact]
    public void P21_ChandraTorchOfDefiancePlusOneAndMinusThreeResolveCorrectly()
    {
        var (engine, state) = CreateMain1();
        var chandra = CreatePlaneswalker(state, "Chandra, Torch of Defiance", "Chandra", 4);
        var target = state.CreateCardInstance(Def("wall", "Large Wall", ["Creature"], "0", "5"), 1, Zone.Battlefield);

        Run(engine, new ActivateAbilityAction(0, chandra.InstanceId, 0));
        ResolveTopOfStack(engine);
        Assert.Equal(5, chandra.Counters[CounterType.Loyalty]);
        Assert.Equal(2, state.GetPlayer(0).ManaPool.Red);

        chandra.HasActivatedLoyaltyAbilityThisTurn = false;
        Run(engine, new ActivateAbilityAction(0, chandra.InstanceId, 1, [target.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(2, chandra.Counters[CounterType.Loyalty]);
        Assert.Equal(4, target.DamageMarked);
    }

    [Fact]
    public void P21_KayaTheInexorableMinusThreeExilesNonlandPermanentAndRejectsLand()
    {
        var (engine, state) = CreateMain1();
        var kaya = CreatePlaneswalker(state, "Kaya the Inexorable", "Kaya", 5);
        var land = state.CreateCardInstance(Def("land", "Island", ["Land"]), 1, Zone.Battlefield);
        var artifact = state.CreateCardInstance(Def("artifact", "Opponent Artifact", ["Artifact"]), 1, Zone.Battlefield);

        AssertRejected(engine, new ActivateAbilityAction(0, kaya.InstanceId, 0, [land.InstanceId]), ActionErrorCode.InvalidAbilityActivation);
        Run(engine, new ActivateAbilityAction(0, kaya.InstanceId, 0, [artifact.InstanceId]));
        ResolveTopOfStack(engine);

        Assert.Equal(2, kaya.Counters[CounterType.Loyalty]);
        Assert.Equal(Zone.Exile, artifact.CurrentZone);
    }

    [Fact]
    public void P21_JaceMindSculptorZeroMinusOneAndMinusTwelveResolveCorrectly()
    {
        var (engine, state) = CreateMain1();
        var jace = CreatePlaneswalker(state, "Jace, the Mind Sculptor", "Jace", 3);
        var library = Enumerable.Range(0, 5)
            .Select(i => state.CreateCardInstance(Def($"lib-{i}", $"Library {i}", ["Sorcery"]), 0, Zone.Library))
            .ToArray();

        Run(engine, new ActivateAbilityAction(0, jace.InstanceId, 0));
        ResolveTopOfStack(engine);

        var drawn = library.Where(card => card.CurrentZone == Zone.Hand).ToArray();
        Assert.Equal(3, drawn.Length);
        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(CardChoiceOperation.PutOnTopOfLibrary, choice.Operation);
        Run(engine, new ResolveCardChoiceAction(0, choice.ChoiceId, [drawn[0].InstanceId, drawn[1].InstanceId]));
        Assert.Equal(Zone.Library, drawn[0].CurrentZone);
        Assert.Equal(Zone.Hand, drawn[2].CurrentZone);

        var target = state.CreateCardInstance(Def("target", "Target Creature", ["Creature"], "3", "3"), 1, Zone.Battlefield);
        jace.HasActivatedLoyaltyAbilityThisTurn = false;
        Run(engine, new ActivateAbilityAction(0, jace.InstanceId, 1, [target.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Hand, target.CurrentZone);

        jace.Counters[CounterType.Loyalty] = 12;
        jace.HasActivatedLoyaltyAbilityThisTurn = false;
        var oppLib = Enumerable.Range(0, 3)
            .Select(i => state.CreateCardInstance(Def($"opp-lib-{i}", $"Opp Library {i}", ["Sorcery"]), 1, Zone.Library))
            .ToArray();
        var oppHand = state.CreateCardInstance(Def("opp-hand", "Opp Hand", ["Instant"]), 1, Zone.Hand);
        Run(engine, new ActivateAbilityAction(0, jace.InstanceId, 2, [1]));
        ResolveTopOfStack(engine);
        Assert.All(oppLib, card => Assert.Equal(Zone.Exile, card.CurrentZone));
        Assert.Equal(Zone.Library, oppHand.CurrentZone);
    }

    [Fact]
    public void P21_NicolBolasDragonGodMinusThreeDestroysCreatureOrPlaneswalker()
    {
        var (engine, state) = CreateMain1();
        var bolas = CreatePlaneswalker(state, "Nicol Bolas, Dragon-God", "Bolas", 4);
        var target = state.CreateCardInstance(Def("target", "Target Creature", ["Creature"], "3", "3"), 1, Zone.Battlefield);

        Run(engine, new ActivateAbilityAction(0, bolas.InstanceId, 0, [target.InstanceId]));
        ResolveTopOfStack(engine);

        Assert.Equal(1, bolas.Counters[CounterType.Loyalty]);
        Assert.Equal(Zone.Graveyard, target.CurrentZone);
    }

    [Fact]
    public void P21_UginTheIneffableReducesColorlessSpellsByTwoAndMinusThreeDestroysOnlyColoredPermanent()
    {
        var (engine, state) = CreateMain1();
        var ugin = CreatePlaneswalker(state, "Ugin, the Ineffable", "Ugin", 4);
        var colorlessArtifact = state.CreateCardInstance(Def("sol", "Colorless Relic", ["Artifact"], manaCost: "{3}", mv: 3), 0, Zone.Hand);
        var coloredSpell = state.CreateCardInstance(Def("red", "Red Spell", ["Sorcery"], manaCost: "{2}{R}", mv: 3, colors: ["R"]), 0, Zone.Hand);

        var (_, colorlessDiscount) = SpellCostCalculator.GetModifiers(state, state.GetPlayer(0), colorlessArtifact, Zone.Hand);
        var (_, coloredDiscount) = SpellCostCalculator.GetModifiers(state, state.GetPlayer(0), coloredSpell, Zone.Hand);
        Assert.Equal(2, colorlessDiscount);
        Assert.Equal(0, coloredDiscount);

        var colorlessPerm = CreatePermanent(state, "Colorless Perm", 1, ["Artifact"], [], 2);
        var redCreature = CreatePermanent(state, "Red Creature", 1, ["Creature"], ["R"], 2, "2", "2");
        AssertRejected(engine, new ActivateAbilityAction(0, ugin.InstanceId, 0, [colorlessPerm.InstanceId]), ActionErrorCode.InvalidAbilityActivation);

        Run(engine, new ActivateAbilityAction(0, ugin.InstanceId, 0, [redCreature.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(1, ugin.Counters[CounterType.Loyalty]);
        Assert.Equal(Zone.Graveyard, redCreature.CurrentZone);
    }

    [Fact]
    public void P21_ElspethStormSlayerDoublesAllTokensAndResolvesZeroAndMinusThree()
    {
        var (engine, state) = CreateMain1();
        var elspeth = CreatePlaneswalker(state, "Elspeth, Storm Slayer", "Elspeth", 5);
        var own = CreatePermanent(state, "Own Creature", 0, ["Creature"], ["W"], 2, "2", "2");
        var cheapOpp = CreatePermanent(state, "Cheap Opponent", 1, ["Creature"], ["W"], 2, "2", "2");
        var expensiveOpp = CreatePermanent(state, "Expensive Opponent", 1, ["Creature"], ["U"], 4, "3", "3");

        Run(engine, new ActivateAbilityAction(0, elspeth.InstanceId, 0));
        ResolveTopOfStack(engine);
        Assert.Equal(6, elspeth.Counters[CounterType.Loyalty]);
        Assert.Equal(2, state.Battlefield.Select(state.GetCard).Count(c => c.Definition.Name == "Soldier" && c.ControllerId == 0));

        // Estática global: cualquier ficha creada bajo tu control se duplica.
        var tokenEvents = new List<GameEvent>();
        ResourceEffectHandlers.CreateToken(state, 0, "Treasure", 0, 0, tokenEvents, "Artifact Token — Treasure");
        Assert.Equal(2, state.Battlefield.Select(state.GetCard).Count(c => c.Definition.Name == "Treasure" && c.ControllerId == 0));

        elspeth.HasActivatedLoyaltyAbilityThisTurn = false;
        Run(engine, new ActivateAbilityAction(0, elspeth.InstanceId, 1));
        ResolveTopOfStack(engine);
        Assert.Equal(1, own.Counters[CounterType.PlusOnePlusOne]);
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, own, "Flying"));
        Assert.False(cheapOpp.Counters.ContainsKey(CounterType.PlusOnePlusOne));

        elspeth.HasActivatedLoyaltyAbilityThisTurn = false;
        AssertRejected(engine, new ActivateAbilityAction(0, elspeth.InstanceId, 2, [cheapOpp.InstanceId]), ActionErrorCode.InvalidAbilityActivation);
        Run(engine, new ActivateAbilityAction(0, elspeth.InstanceId, 2, [expensiveOpp.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(3, elspeth.Counters[CounterType.Loyalty]);
        Assert.Equal(Zone.Graveyard, expensiveOpp.CurrentZone);
    }

    [Fact]
    public void P21_UginSpiritDragonPlusTwoAndMinusXAndVraskaZeroAndMinusNineResolveCorrectly()
    {
        var (engine, state) = CreateMain1();
        var ugin = CreatePlaneswalker(state, "Ugin, the Spirit Dragon", "Ugin", 7);
        var wall = state.CreateCardInstance(Def("wall", "Large Wall", ["Creature"], "0", "5"), 1, Zone.Battlefield);
        var cheapColored = CreatePermanent(state, "Cheap Colored", 1, ["Artifact"], ["R"], 2);
        var expensiveColored = CreatePermanent(state, "Expensive Colored", 1, ["Artifact"], ["U"], 3);
        var colorless = CreatePermanent(state, "Colorless Artifact", 1, ["Artifact"], [], 1);

        Run(engine, new ActivateAbilityAction(0, ugin.InstanceId, 0, [wall.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(3, wall.DamageMarked);

        ugin.HasActivatedLoyaltyAbilityThisTurn = false;
        Run(engine, new ActivateAbilityAction(0, ugin.InstanceId, 1, XValue: 2));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Exile, cheapColored.CurrentZone);
        Assert.Equal(Zone.Battlefield, expensiveColored.CurrentZone);
        Assert.Equal(Zone.Battlefield, colorless.CurrentZone);

        var vraska = CreatePlaneswalker(state, "Vraska, Betrayal's Sting", "Vraska", 9);
        var drawn = state.CreateCardInstance(Def("drawn", "Drawn Card", ["Sorcery"]), 0, Zone.Library);
        var lifeBefore = state.GetPlayer(0).Life;
        Run(engine, new ActivateAbilityAction(0, vraska.InstanceId, 0));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Hand, drawn.CurrentZone);
        Assert.Equal(lifeBefore - 1, state.GetPlayer(0).Life);

        vraska.HasActivatedLoyaltyAbilityThisTurn = false;
        state.GetPlayer(1).PoisonCounters = 4;
        Run(engine, new ActivateAbilityAction(0, vraska.InstanceId, 1, [1]));
        ResolveTopOfStack(engine);
        Assert.Equal(9, state.GetPlayer(1).PoisonCounters);
    }

    internal static CardInstance CreatePlaneswalker(GameState state, string name, string subtype, int loyalty, int ownerId = 0, Zone zone = Zone.Battlefield)
    {
        var card = state.CreateCardInstance(new CardDefinition
        {
            OracleId = name,
            ScryfallId = name,
            Name = name,
            ManaValue = 4,
            TypeLine = subtype.Length == 0 ? "Legendary Planeswalker" : $"Legendary Planeswalker — {subtype}",
            Types = ["Planeswalker"],
            Supertypes = ["Legendary"],
            Subtypes = subtype.Length == 0 ? [] : [subtype],
            BaseLoyalty = loyalty.ToString()
        }, ownerId, zone);
        if (zone == Zone.Battlefield) card.Counters[CounterType.Loyalty] = loyalty;
        return card;
    }

    internal static CardInstance CreatePermanent(
        GameState state, string name, int ownerId, string[] types, string[] colors, int manaValue,
        string? power = null, string? toughness = null) =>
        state.CreateCardInstance(new CardDefinition
        {
            OracleId = name,
            ScryfallId = name,
            Name = name,
            ManaValue = manaValue,
            TypeLine = string.Join(" ", types),
            Types = types,
            Colors = colors,
            BasePower = power,
            BaseToughness = toughness
        }, ownerId, Zone.Battlefield);
}
