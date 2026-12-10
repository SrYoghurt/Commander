using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Tests.Support;
using static MtgEngine.Tests.Support.EngineTestDriver;
using static MtgEngine.Tests.Support.FourPlayerMatchHelper;

namespace MtgEngine.Tests.Effects;

/// <summary>
/// P-21: cuarto lote de planeswalkers de Multiverse Reforged.
/// </summary>
public sealed class MultiversePlaneswalkerBatchFourTests
{
    [Fact]
    public void P21_DackFaydenPlusOneDrawsTwoThenDiscardsTwoChosenCards()
    {
        var (engine, state) = CreateMain1();
        var dack = CreatePlaneswalker(state, "Dack Fayden", "Dack", 3);
        var kept = state.CreateCardInstance(Def("kept", "Kept Card", ["Instant"]), 0, Zone.Hand);
        var library = Enumerable.Range(0, 4)
            .Select(index => state.CreateCardInstance(Def($"lib-{index}", $"Library {index}", ["Sorcery"]), 0, Zone.Library))
            .ToArray();

        Run(engine, new ActivateAbilityAction(0, dack.InstanceId, 0, [0]));
        ResolveTopOfStack(engine);

        Assert.Equal(4, dack.Counters[CounterType.Loyalty]);
        var drawn = library.Where(card => card.CurrentZone == Zone.Hand).ToArray();
        Assert.Equal(2, drawn.Length);
        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(CardChoiceOperation.Discard, choice.Operation);
        Assert.Equal(2, choice.MinSelect);
        Run(engine, new ResolveCardChoiceAction(0, choice.ChoiceId, drawn.Select(card => card.InstanceId).ToArray()));

        Assert.All(drawn, card => Assert.Equal(Zone.Graveyard, card.CurrentZone));
        Assert.Equal(Zone.Hand, kept.CurrentZone);
    }

    [Fact]
    public void P21_DackFaydenMinusTwoGainsControlOfTargetArtifact()
    {
        var (engine, state) = CreateMain1();
        var dack = CreatePlaneswalker(state, "Dack Fayden", "Dack", 3);
        var artifact = state.CreateCardInstance(Def("artifact", "Opponent Artifact", ["Artifact"]), 1, Zone.Battlefield);

        Run(engine, new ActivateAbilityAction(0, dack.InstanceId, 1, [artifact.InstanceId]));
        ResolveTopOfStack(engine);

        Assert.Equal(1, dack.Counters[CounterType.Loyalty]);
        Assert.Equal(0, artifact.ControllerId);
        Assert.Equal(1, artifact.OwnerId);
    }

    [Fact]
    public void P21_TeferiTemporalArchmagePlusOneKeepsOneOfTheTopTwoCardsAndBottomsTheOther()
    {
        var (engine, state) = CreateMain1();
        var teferi = CreatePlaneswalker(state, "Teferi, Temporal Archmage", "Teferi", 5);
        var library = Enumerable.Range(0, 3)
            .Select(index => state.CreateCardInstance(Def($"lib-{index}", $"Library {index}", ["Sorcery"]), 0, Zone.Library))
            .ToArray();

        Run(engine, new ActivateAbilityAction(0, teferi.InstanceId, 0));
        ResolveTopOfStack(engine);

        Assert.Equal(6, teferi.Counters[CounterType.Loyalty]);
        var lookedAt = library.Where(card => card.CurrentZone == Zone.Hand).ToArray();
        Assert.Equal(2, lookedAt.Length);
        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(CardChoiceOperation.PutOnBottomOfLibrary, choice.Operation);
        Run(engine, new ResolveCardChoiceAction(0, choice.ChoiceId, [lookedAt[0].InstanceId]));

        Assert.Equal(Zone.Library, lookedAt[0].CurrentZone);
        Assert.Equal(Zone.Hand, lookedAt[1].CurrentZone);
        Assert.Equal(lookedAt[0].InstanceId, state.GetPlayer(0).Library[0]);
    }

    [Fact]
    public void P21_TheEternalWandererZeroCreatesSamuraiWithDoubleStrike()
    {
        var (engine, state) = CreateMain1();
        var wanderer = CreatePlaneswalker(state, "The Eternal Wanderer", "", 5);

        Run(engine, new ActivateAbilityAction(0, wanderer.InstanceId, 0));
        ResolveTopOfStack(engine);

        Assert.Equal(5, wanderer.Counters[CounterType.Loyalty]);
        var samurai = Assert.Single(state.Battlefield.Select(state.GetCard), card => card.Definition.Name == "Samurai");
        Assert.Equal(0, samurai.ControllerId);
        Assert.Equal(2, CardCharacteristicEvaluator.GetEffectivePower(state, samurai));
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, samurai, "Double strike"));
    }

    [Fact]
    public void P21_WillKenrithMinusTwoMakesTargetPlayerDrawTwo()
    {
        var (engine, state) = CreateMain1();
        var will = CreatePlaneswalker(state, "Will Kenrith", "Will", 4);
        var library = Enumerable.Range(0, 3)
            .Select(index => state.CreateCardInstance(Def($"opp-lib-{index}", $"Opponent Library {index}", ["Sorcery"]), 1, Zone.Library))
            .ToArray();

        Run(engine, new ActivateAbilityAction(0, will.InstanceId, 0, [1]));
        ResolveTopOfStack(engine);

        Assert.Equal(2, will.Counters[CounterType.Loyalty]);
        Assert.Equal(2, library.Count(card => card.CurrentZone == Zone.Hand));
    }

    [Fact]
    public void P21_UginTheSpiritDragonMinusXExilesOnlyColoredPermanentsWithManaValueAtMostX()
    {
        var (engine, state) = CreateMain1();
        var ugin = CreatePlaneswalker(state, "Ugin, the Spirit Dragon", "Ugin", 7);
        var cheapColored = CreatePermanent(state, "Cheap Colored", 1, ["R"], 2);
        var expensiveColored = CreatePermanent(state, "Expensive Colored", 1, ["U"], 3);
        var colorless = CreatePermanent(state, "Colorless Artifact", 1, [], 1);

        Run(engine, new ActivateAbilityAction(0, ugin.InstanceId, 1, XValue: 2));
        ResolveTopOfStack(engine);

        Assert.Equal(5, ugin.Counters[CounterType.Loyalty]);
        Assert.Equal(Zone.Exile, cheapColored.CurrentZone);
        Assert.Equal(Zone.Battlefield, expensiveColored.CurrentZone);
        Assert.Equal(Zone.Battlefield, colorless.CurrentZone);
    }

    [Fact]
    public void P21_UginTheSpiritDragonMinusTenGainsLifeDrawsSevenAndPutsChosenPermanentsOntoBattlefield()
    {
        var (engine, state) = CreateMain1();
        var ugin = CreatePlaneswalker(state, "Ugin, the Spirit Dragon", "Ugin", 10);
        var library = Enumerable.Range(0, 8)
            .Select(index => state.CreateCardInstance(Def($"lib-{index}", $"Library Creature {index}", ["Creature"], "1", "1"), 0, Zone.Library))
            .ToArray();
        var lifeBefore = state.GetPlayer(0).Life;

        Run(engine, new ActivateAbilityAction(0, ugin.InstanceId, 2));
        ResolveTopOfStack(engine);

        Assert.Equal(lifeBefore + 7, state.GetPlayer(0).Life);
        Assert.Equal(7, library.Count(card => card.CurrentZone == Zone.Hand));
        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(CardChoiceOperation.ReturnToBattlefield, choice.Operation);
        Assert.Equal(7, choice.MaxSelect);
        var chosen = library.Where(card => card.CurrentZone == Zone.Hand).Take(3).ToArray();
        Run(engine, new ResolveCardChoiceAction(0, choice.ChoiceId, chosen.Select(card => card.InstanceId).ToArray()));

        Assert.All(chosen, card => Assert.Equal(Zone.Battlefield, card.CurrentZone));
    }

    private static CardInstance CreatePermanent(GameState state, string name, int ownerId, string[] colors, int manaValue) =>
        state.CreateCardInstance(new CardDefinition
        {
            OracleId = name,
            ScryfallId = name,
            Name = name,
            ManaValue = manaValue,
            TypeLine = "Artifact",
            Types = ["Artifact"],
            Colors = colors
        }, ownerId, Zone.Battlefield);

    private static CardInstance CreatePlaneswalker(GameState state, string name, string subtype, int loyalty)
    {
        var card = state.CreateCardInstance(new CardDefinition
        {
            OracleId = name,
            ScryfallId = name,
            Name = name,
            ManaValue = 4,
            TypeLine = "Legendary Planeswalker",
            Types = ["Planeswalker"],
            Supertypes = ["Legendary"],
            Subtypes = subtype.Length == 0 ? [] : [subtype],
            BaseLoyalty = loyalty.ToString()
        }, 0, Zone.Battlefield);
        card.Counters[CounterType.Loyalty] = loyalty;
        return card;
    }
}
