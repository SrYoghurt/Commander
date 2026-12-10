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
/// P-21: segundo lote de planeswalkers de Multiverse Reforged.
/// </summary>
public sealed class MultiversePlaneswalkerBatchTwoTests
{
    [Fact]
    public void P21_JaceMindSculptorZeroDrawsThreeThenPutsTwoCardsOnLibraryTop()
    {
        var (engine, state) = CreateMain1();
        var jace = CreatePlaneswalker(state, "Jace, the Mind Sculptor", "Jace", 3);
        var library = Enumerable.Range(0, 5)
            .Select(index => state.CreateCardInstance(Def($"lib-{index}", $"Library {index}", ["Sorcery"]), 0, Zone.Library))
            .ToArray();

        Run(engine, new ActivateAbilityAction(0, jace.InstanceId, 0));
        ResolveTopOfStack(engine);

        Assert.Equal(3, jace.Counters[CounterType.Loyalty]);
        var drawn = library.Where(card => card.CurrentZone == Zone.Hand).ToArray();
        Assert.Equal(3, drawn.Length);
        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(CardChoiceOperation.PutOnTopOfLibrary, choice.Operation);
        Assert.Equal(2, choice.MinSelect);
        Assert.Equal(2, choice.MaxSelect);
        Run(engine, new ResolveCardChoiceAction(0, choice.ChoiceId, [drawn[0].InstanceId, drawn[1].InstanceId]));

        Assert.Equal(Zone.Library, drawn[0].CurrentZone);
        Assert.Equal(Zone.Library, drawn[1].CurrentZone);
        Assert.Equal(Zone.Hand, drawn[2].CurrentZone);
    }

    [Fact]
    public void P21_JaceMindSculptorMinusOneReturnsTargetCreatureToItsOwnersHand()
    {
        var (engine, state) = CreateMain1();
        var jace = CreatePlaneswalker(state, "Jace, the Mind Sculptor", "Jace", 3);
        var target = state.CreateCardInstance(Def("target", "Target Creature", ["Creature"], "3", "3"), 1, Zone.Battlefield);

        Run(engine, new ActivateAbilityAction(0, jace.InstanceId, 1, [target.InstanceId]));
        ResolveTopOfStack(engine);

        Assert.Equal(2, jace.Counters[CounterType.Loyalty]);
        Assert.Equal(Zone.Hand, target.CurrentZone);
        Assert.Contains(target.InstanceId, state.GetPlayer(1).Hand);
    }

    [Fact]
    public void P21_JaceMindSculptorMinusTwelveExilesLibraryAndShufflesHandIntoIt()
    {
        var (engine, state) = CreateMain1();
        var jace = CreatePlaneswalker(state, "Jace, the Mind Sculptor", "Jace", 12);
        var libraryCards = Enumerable.Range(0, 3)
            .Select(index => state.CreateCardInstance(Def($"opp-lib-{index}", $"Opponent Library {index}", ["Sorcery"]), 1, Zone.Library))
            .ToArray();
        var handCards = Enumerable.Range(0, 2)
            .Select(index => state.CreateCardInstance(Def($"opp-hand-{index}", $"Opponent Hand {index}", ["Instant"]), 1, Zone.Hand))
            .ToArray();

        Run(engine, new ActivateAbilityAction(0, jace.InstanceId, 2, [1]));
        ResolveTopOfStack(engine);

        Assert.All(libraryCards, card => Assert.Equal(Zone.Exile, card.CurrentZone));
        Assert.All(handCards, card => Assert.Equal(Zone.Library, card.CurrentZone));
    }

    [Fact]
    public void P21_NicolBolasDragonGodMinusThreeDestroysTargetCreature()
    {
        var (engine, state) = CreateMain1();
        var bolas = CreatePlaneswalker(state, "Nicol Bolas, Dragon-God", "Bolas", 4);
        var target = state.CreateCardInstance(Def("target", "Target Creature", ["Creature"], "3", "3"), 1, Zone.Battlefield);

        Run(engine, new ActivateAbilityAction(0, bolas.InstanceId, 0, [target.InstanceId]));
        ResolveTopOfStack(engine);

        Assert.Equal(1, bolas.Counters[CounterType.Loyalty]);
        Assert.Equal(Zone.Graveyard, target.CurrentZone);
    }

    private static CardInstance CreatePlaneswalker(GameState state, string name, string subtype, int loyalty)
    {
        var card = state.CreateCardInstance(new CardDefinition
        {
            OracleId = name,
            ScryfallId = name,
            Name = name,
            ManaValue = 4,
            TypeLine = $"Legendary Planeswalker — {subtype}",
            Types = ["Planeswalker"],
            Supertypes = ["Legendary"],
            Subtypes = [subtype],
            BaseLoyalty = loyalty.ToString()
        }, 0, Zone.Battlefield);
        card.Counters[CounterType.Loyalty] = loyalty;
        return card;
    }
}
