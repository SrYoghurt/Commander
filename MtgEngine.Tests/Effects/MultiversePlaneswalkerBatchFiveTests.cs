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
/// P-21: quinto lote de planeswalkers de Multiverse Reforged.
/// </summary>
public sealed class MultiversePlaneswalkerBatchFiveTests
{
    [Fact]
    public void P21_KarnPlusOneMakesTargetArtifactACreatureWithStatsEqualToManaValue()
    {
        var (engine, state) = CreateMain1();
        var karn = CreatePlaneswalker(state, "Karn, the Great Creator", "Karn", 5);
        var artifact = state.CreateCardInstance(Def("artifact", "Test Artifact", ["Artifact"], manaCost: "{3}", mv: 3), 0, Zone.Battlefield);

        Run(engine, new ActivateAbilityAction(0, karn.InstanceId, 0, [artifact.InstanceId]));
        ResolveTopOfStack(engine);

        Assert.Equal(6, karn.Counters[CounterType.Loyalty]);
        Assert.True(CardCharacteristicEvaluator.IsCreature(state, artifact));
        Assert.Equal(3, CardCharacteristicEvaluator.GetEffectivePower(state, artifact));
    }

    [Fact]
    public void P21_KarnMinusTwoReturnsOwnedArtifactFromExileToHand()
    {
        var (engine, state) = CreateMain1();
        var karn = CreatePlaneswalker(state, "Karn, the Great Creator", "Karn", 5);
        var artifact = state.CreateCardInstance(Def("artifact", "Exiled Artifact", ["Artifact"], manaCost: "{2}", mv: 2), 0, Zone.Exile);

        Run(engine, new ActivateAbilityAction(0, karn.InstanceId, 1));
        ResolveTopOfStack(engine);

        Assert.Equal(3, karn.Counters[CounterType.Loyalty]);
        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(CardChoiceOperation.ReturnToHand, choice.Operation);
        Run(engine, new ResolveCardChoiceAction(0, choice.ChoiceId, [artifact.InstanceId]));

        Assert.Equal(Zone.Hand, artifact.CurrentZone);
    }

    [Fact]
    public void P21_NicolBolasPlaneswalkerPlusThreeDestroysTargetNoncreaturePermanent()
    {
        var (engine, state) = CreateMain1();
        var bolas = CreatePlaneswalker(state, "Nicol Bolas, Planeswalker", "Bolas", 5);
        var target = state.CreateCardInstance(Def("enchantment", "Opponent Enchantment", ["Enchantment"]), 1, Zone.Battlefield);

        Run(engine, new ActivateAbilityAction(0, bolas.InstanceId, 0, [target.InstanceId]));
        ResolveTopOfStack(engine);

        Assert.Equal(8, bolas.Counters[CounterType.Loyalty]);
        Assert.Equal(Zone.Graveyard, target.CurrentZone);
    }

    [Fact]
    public void P21_NicolBolasPlaneswalkerMinusTwoGainsControlOfTargetCreature()
    {
        var (engine, state) = CreateMain1();
        var bolas = CreatePlaneswalker(state, "Nicol Bolas, Planeswalker", "Bolas", 5);
        var target = state.CreateCardInstance(Def("creature", "Opponent Creature", ["Creature"], "3", "3"), 1, Zone.Battlefield);

        Run(engine, new ActivateAbilityAction(0, bolas.InstanceId, 1, [target.InstanceId]));
        ResolveTopOfStack(engine);

        Assert.Equal(3, bolas.Counters[CounterType.Loyalty]);
        Assert.Equal(0, target.ControllerId);
        Assert.Equal(1, target.OwnerId);
    }

    [Fact]
    public void P21_TheoristJaceBelerenPlusOneCreatesIllusionToken()
    {
        var (engine, state) = CreateMain1();
        var jace = CreatePlaneswalker(state, "The Theorist, Jace Beleren", "Jace", 3);

        Run(engine, new ActivateAbilityAction(0, jace.InstanceId, 0));
        ResolveTopOfStack(engine);

        Assert.Equal(4, jace.Counters[CounterType.Loyalty]);
        var illusion = Assert.Single(state.Battlefield.Select(state.GetCard), card => card.Definition.Name == "Illusion");
        Assert.Equal(0, illusion.ControllerId);
        Assert.True(illusion.IsToken);
    }

    [Fact]
    public void P21_TheoristJaceBelerenMinusSixDrawsThreeThenAddsCountersEqualToHandSize()
    {
        var (engine, state) = CreateMain1();
        var jace = CreatePlaneswalker(state, "The Theorist, Jace Beleren", "Jace", 6);
        var creature = state.CreateCardInstance(Def("bear", "Grizzly Bears", ["Creature"], "2", "2"), 0, Zone.Battlefield);
        for (var index = 0; index < 3; index++)
            state.CreateCardInstance(Def($"lib-{index}", $"Library {index}", ["Sorcery"]), 0, Zone.Library);

        Run(engine, new ActivateAbilityAction(0, jace.InstanceId, 1));
        ResolveTopOfStack(engine);

        var handSize = state.GetPlayer(0).Hand.Count;
        Assert.True(handSize >= 3);
        Assert.Equal(handSize, creature.Counters[CounterType.PlusOnePlusOne]);
    }

    [Fact]
    public void P21_JaceMultiverseArchitectPlusOneDrawsTwoThenPutsChosenCardOnLibraryBottom()
    {
        var (engine, state) = CreateMain1();
        var jace = CreatePlaneswalker(state, "Jace, Multiverse Architect", "Jace", 4);
        var library = Enumerable.Range(0, 3)
            .Select(index => state.CreateCardInstance(Def($"lib-{index}", $"Library {index}", ["Sorcery"]), 0, Zone.Library))
            .ToArray();

        Run(engine, new ActivateAbilityAction(0, jace.InstanceId, 0));
        ResolveTopOfStack(engine);

        Assert.Equal(5, jace.Counters[CounterType.Loyalty]);
        var drawn = library.Where(card => card.CurrentZone == Zone.Hand).ToArray();
        Assert.Equal(2, drawn.Length);
        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(CardChoiceOperation.PutOnBottomOfLibrary, choice.Operation);
        Run(engine, new ResolveCardChoiceAction(0, choice.ChoiceId, [drawn[0].InstanceId]));

        Assert.Equal(Zone.Library, drawn[0].CurrentZone);
        Assert.Equal(drawn[0].InstanceId, state.GetPlayer(0).Library[0]);
    }

    [Fact]
    public void P21_JaceMultiverseArchitectMinusThreeExilesOwnCreatureAndPutsFirstCreatureFromLibraryOntoBattlefield()
    {
        var (engine, state) = CreateMain1();
        var jace = CreatePlaneswalker(state, "Jace, Multiverse Architect", "Jace", 4);
        var target = state.CreateCardInstance(Def("target", "Exiled Creature", ["Creature"], "1", "1"), 0, Zone.Battlefield);
        var found = state.CreateCardInstance(Def("found", "Found Creature", ["Creature"], "2", "2"), 0, Zone.Library);
        var skipped = state.CreateCardInstance(Def("land", "Skipped Land", ["Land"]), 0, Zone.Library);

        Run(engine, new ActivateAbilityAction(0, jace.InstanceId, 1, [target.InstanceId]));
        ResolveTopOfStack(engine);

        Assert.Equal(1, jace.Counters[CounterType.Loyalty]);
        Assert.Equal(Zone.Exile, target.CurrentZone);
        Assert.Equal(Zone.Battlefield, found.CurrentZone);
        Assert.Equal(Zone.Library, skipped.CurrentZone);
        Assert.Equal(skipped.InstanceId, state.GetPlayer(0).Library[0]);
    }

    [Fact]
    public void P21_JaceRealitySculptorZeroExilesAllButBottomCardOfOpponentLibraries()
    {
        var (engine, state) = CreateMain1();
        var jace = CreatePlaneswalker(state, "Jace, Reality Sculptor", "Jace", 25);
        for (var index = 0; index < 4; index++)
            state.CreateCardInstance(Def($"opp-lib-{index}", $"Opponent Library {index}", ["Sorcery"]), 1, Zone.Library);

        Run(engine, new ActivateAbilityAction(0, jace.InstanceId, 0));
        ResolveTopOfStack(engine);

        Assert.Single(state.GetPlayer(1).Library);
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
