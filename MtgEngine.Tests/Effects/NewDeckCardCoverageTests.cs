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

public sealed class NewDeckCardCoverageTests
{
    [Fact]
    public void P21_PersistReturnsNonlegendaryCreatureWithMinusOneCounter()
    {
        var (engine, state) = CreateMain1();
        var persist = state.CreateCardInstance(Def("persist", "Persist", ["Sorcery"], manaCost: "{1}{B}", mv: 2), 0, Zone.Hand);
        var creature = state.CreateCardInstance(Def("bear", "Grizzly Bears", ["Creature"], "2", "2"), 0, Zone.Graveyard);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 1);

        Run(engine, new CastSpellAction(0, persist.InstanceId, [creature.InstanceId]));
        var events = ResolveTopOfStack(engine);

        Assert.Equal(Zone.Battlefield, creature.CurrentZone);
        Assert.Equal(1, creature.Counters[CounterType.MinusOneMinusOne]);
        Assert.Contains(events.OfType<CountersAddedEvent>(), e =>
            e.TargetPermanentId == creature.InstanceId
            && e.CounterType == CounterType.MinusOneMinusOne
            && e.Amount == 1);
    }

    [Fact]
    public void P21_PersistRejectsLegendaryCreatureTarget()
    {
        var (engine, state) = CreateMain1();
        var persist = state.CreateCardInstance(Def("persist", "Persist", ["Sorcery"], manaCost: "{1}{B}", mv: 2), 0, Zone.Hand);
        var legendary = state.CreateCardInstance(
            Def("legend", "Legendary Bear", ["Creature"], "2", "2", supertypes: ["Legendary"]), 0, Zone.Graveyard);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 1);

        AssertRejected(engine, new CastSpellAction(0, persist.InstanceId, [legendary.InstanceId]), ActionErrorCode.InvalidTarget);
        Assert.Equal(Zone.Hand, persist.CurrentZone);
        Assert.Equal(Zone.Graveyard, legendary.CurrentZone);
    }

    [Fact]
    public void P21_StitchTogetherUsesThresholdToChooseBattlefieldOrHand()
    {
        AssertStitchTogetherDestination(otherGraveyardCards: 5, expectedZone: Zone.Hand);
        AssertStitchTogetherDestination(otherGraveyardCards: 6, expectedZone: Zone.Battlefield);
    }

    [Fact]
    public void P21_SevinnesReclamationReturnsOwnPermanentWithManaValueAtMostThree()
    {
        var (engine, state) = CreateMain1();
        var reclamation = state.CreateCardInstance(
            Def("reclamation", "Sevinne's Reclamation", ["Sorcery"], manaCost: "{2}{W}", mv: 3), 0, Zone.Hand);
        var permanent = state.CreateCardInstance(Def("artifact", "Small Artifact", ["Artifact"], manaCost: "{2}", mv: 2), 0, Zone.Graveyard);
        var expensive = state.CreateCardInstance(Def("expensive", "Large Artifact", ["Artifact"], mv: 4), 0, Zone.Graveyard);
        var opponentPermanent = state.CreateCardInstance(Def("opponent", "Opponent Artifact", ["Artifact"], mv: 1), 1, Zone.Graveyard);
        state.GetPlayer(0).ManaPool.Add(ManaColor.White, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 2);

        AssertRejected(engine, new CastSpellAction(0, reclamation.InstanceId, [expensive.InstanceId]), ActionErrorCode.InvalidTarget);
        AssertRejected(engine, new CastSpellAction(0, reclamation.InstanceId, [opponentPermanent.InstanceId]), ActionErrorCode.InvalidTarget);
        Run(engine, new CastSpellAction(0, reclamation.InstanceId, [permanent.InstanceId]));
        ResolveTopOfStack(engine);

        Assert.Equal(Zone.Battlefield, permanent.CurrentZone);
        Assert.Equal(0, permanent.ControllerId);
        Assert.Equal(Zone.Graveyard, expensive.CurrentZone);
        Assert.Equal(Zone.Graveyard, opponentPermanent.CurrentZone);
    }

    [Fact]
    public void P21_DesparkExilesTargetPermanentWithManaValueAtLeastFour()
    {
        var (engine, state) = CreateMain1();
        var despark = state.CreateCardInstance(Def("despark", "Despark", ["Instant"], manaCost: "{W}{B}", mv: 2), 0, Zone.Hand);
        var lowCost = state.CreateCardInstance(Def("low", "Low Cost Permanent", ["Artifact"], mv: 3), 1, Zone.Battlefield);
        var validTarget = state.CreateCardInstance(Def("high", "High Cost Permanent", ["Enchantment"], mv: 4), 1, Zone.Battlefield);
        state.GetPlayer(0).ManaPool.Add(ManaColor.White, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 1);

        AssertRejected(engine, new CastSpellAction(0, despark.InstanceId, [lowCost.InstanceId]), ActionErrorCode.InvalidTarget);
        Run(engine, new CastSpellAction(0, despark.InstanceId, [validTarget.InstanceId]));
        ResolveTopOfStack(engine);

        Assert.Equal(Zone.Exile, validTarget.CurrentZone);
        Assert.Equal(Zone.Battlefield, lowCost.CurrentZone);
    }

    [Fact]
    public void P21_FractureDestroysOnlyArtifactsEnchantmentsOrPlaneswalkers()
    {
        var (engine, state) = CreateMain1();
        var fracture = state.CreateCardInstance(Def("fracture", "Fracture", ["Instant"], manaCost: "{W}{B}", mv: 2), 0, Zone.Hand);
        var creature = state.CreateCardInstance(Def("creature", "Creature", ["Creature"], "2", "2"), 1, Zone.Battlefield);
        var enchantment = state.CreateCardInstance(Def("enchantment", "Enchantment", ["Enchantment"]), 1, Zone.Battlefield);
        state.GetPlayer(0).ManaPool.Add(ManaColor.White, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 1);

        AssertRejected(engine, new CastSpellAction(0, fracture.InstanceId, [creature.InstanceId]), ActionErrorCode.InvalidTarget);
        Run(engine, new CastSpellAction(0, fracture.InstanceId, [enchantment.InstanceId]));
        ResolveTopOfStack(engine);

        Assert.Equal(Zone.Graveyard, enchantment.CurrentZone);
        Assert.Equal(Zone.Battlefield, creature.CurrentZone);
    }

    [Fact]
    public void P21_VanquishTheHordeDestroysAllCreaturesAfterCreatureBasedCostReduction()
    {
        var (engine, state) = CreateMain1();
        var hordeDefinition = Def("horde", "Vanquish the Horde", ["Sorcery"], manaCost: "{5}{W}{W}{W}", mv: 8) with
        {
            OracleText = "This spell costs {1} less to cast for each creature on the battlefield. Destroy all creatures."
        };
        var horde = state.CreateCardInstance(hordeDefinition, 0, Zone.Hand);
        var creatures = Enumerable.Range(0, 5)
            .Select(i => state.CreateCardInstance(Def($"creature{i}", $"Creature {i}", ["Creature"], "2", "2"), i % 4, Zone.Battlefield))
            .ToArray();
        state.GetPlayer(0).ManaPool.Add(ManaColor.White, 3);

        Run(engine, new CastSpellAction(0, horde.InstanceId));
        ResolveTopOfStack(engine);

        Assert.All(creatures, creature => Assert.Equal(Zone.Graveyard, creature.CurrentZone));
        Assert.Equal(Zone.Graveyard, horde.CurrentZone);
    }

    private static void AssertStitchTogetherDestination(int otherGraveyardCards, Zone expectedZone)
    {
        var (engine, state) = CreateMain1();
        var stitch = state.CreateCardInstance(
            Def("stitch", "Stitch Together", ["Sorcery"], manaCost: "{B}{B}", mv: 2), 0, Zone.Hand);
        var creature = state.CreateCardInstance(Def("bear", "Grizzly Bears", ["Creature"], "2", "2"), 0, Zone.Graveyard);
        for (var i = 0; i < otherGraveyardCards; i++)
            state.CreateCardInstance(Def($"junk{i}", $"Junk {i}", ["Artifact"]), 0, Zone.Graveyard);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 2);

        Run(engine, new CastSpellAction(0, stitch.InstanceId, [creature.InstanceId]));
        ResolveTopOfStack(engine);

        Assert.Equal(expectedZone, creature.CurrentZone);
        Assert.Equal(0, creature.ControllerId);
    }
}