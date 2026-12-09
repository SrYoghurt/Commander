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
    public void P21_VictimizeRequiresSacrificeAndReturnsTwoOwnGraveyardCreaturesTapped()
    {
        var (engine, state) = CreateMain1();
        var victimize = state.CreateCardInstance(Def("victimize", "Victimize", ["Sorcery"], manaCost: "{2}{B}", mv: 3), 0, Zone.Hand);
        var sacrifice = state.CreateCardInstance(Def("sacrifice", "Sacrifice Creature", ["Creature"], "2", "2"), 0, Zone.Battlefield);
        var first = state.CreateCardInstance(Def("first", "First Creature", ["Creature"], "3", "3"), 0, Zone.Graveyard);
        var second = state.CreateCardInstance(Def("second", "Second Creature", ["Creature"], "4", "4"), 0, Zone.Graveyard);
        var opponent = state.CreateCardInstance(Def("opponent", "Opponent Creature", ["Creature"], "5", "5"), 1, Zone.Graveyard);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 2);

        AssertRejected(engine, new CastSpellAction(0, victimize.InstanceId, [first.InstanceId, second.InstanceId]), ActionErrorCode.InvalidAdditionalCost);
        AssertRejected(engine, new CastSpellAction(0, victimize.InstanceId, [first.InstanceId, first.InstanceId], AdditionalCostCardId: sacrifice.InstanceId), ActionErrorCode.InvalidTarget);
        AssertRejected(engine, new CastSpellAction(0, victimize.InstanceId, [first.InstanceId, opponent.InstanceId], AdditionalCostCardId: sacrifice.InstanceId), ActionErrorCode.InvalidTarget);
        Assert.Equal(Zone.Battlefield, sacrifice.CurrentZone);

        var castEvents = Run(engine, new CastSpellAction(
            0, victimize.InstanceId, [first.InstanceId, second.InstanceId], AdditionalCostCardId: sacrifice.InstanceId));
        Assert.Equal(Zone.Graveyard, sacrifice.CurrentZone);
        Assert.Contains(castEvents.OfType<PermanentSacrificedEvent>(), e => e.PermanentId == sacrifice.InstanceId);
        ResolveTopOfStack(engine);

        Assert.Equal(Zone.Battlefield, first.CurrentZone);
        Assert.Equal(Zone.Battlefield, second.CurrentZone);
        Assert.True(first.IsTapped);
        Assert.True(second.IsTapped);
        Assert.Equal(0, first.ControllerId);
        Assert.Equal(0, second.ControllerId);
    }

    [Fact]
    public void P21_VictimizeReturnsStillLegalTargetWhenOtherLeavesGraveyard()
    {
        var (engine, state) = CreateMain1();
        var victimize = state.CreateCardInstance(Def("victimize", "Victimize", ["Sorcery"], manaCost: "{2}{B}", mv: 3), 0, Zone.Hand);
        var sacrifice = state.CreateCardInstance(Def("sacrifice", "Sacrifice Creature", ["Creature"], "2", "2"), 0, Zone.Battlefield);
        var moved = state.CreateCardInstance(Def("moved", "Moved Creature", ["Creature"], "3", "3"), 0, Zone.Graveyard);
        var remaining = state.CreateCardInstance(Def("remaining", "Remaining Creature", ["Creature"], "4", "4"), 0, Zone.Graveyard);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 2);

        Run(engine, new CastSpellAction(
            0, victimize.InstanceId, [moved.InstanceId, remaining.InstanceId], AdditionalCostCardId: sacrifice.InstanceId));
        state.MoveCardZone(moved.InstanceId, Zone.Exile);
        ResolveTopOfStack(engine);

        Assert.Equal(Zone.Exile, moved.CurrentZone);
        Assert.Equal(Zone.Battlefield, remaining.CurrentZone);
        Assert.True(remaining.IsTapped);
    }

    [Fact]
    public void P21_DanceOfTheDeadReturnsCreatureTappedWithBonusAndSacrificesItWhenAuraLeaves()
    {
        var (engine, state, dance, creature) = CastDanceOfTheDead();

        Assert.Equal(Zone.Battlefield, creature.CurrentZone);
        Assert.Equal(0, creature.ControllerId);
        Assert.True(creature.IsTapped);
        Assert.Equal(dance.InstanceId, creature.Attachments.Single());
        Assert.Equal(4, CardCharacteristicEvaluator.GetEffectivePower(state, creature));
        Assert.Equal(4, CardCharacteristicEvaluator.GetEffectiveToughness(state, creature));

        var disenchant = state.CreateCardInstance(
            Def("disenchant", "Disenchant", ["Instant"], manaCost: "{1}{W}", mv: 2), 0, Zone.Hand);
        state.GetPlayer(0).ManaPool.Add(ManaColor.White, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 1);
        Run(engine, new CastSpellAction(0, disenchant.InstanceId, [dance.InstanceId]));
        ResolveTopOfStack(engine);

        Assert.Equal(Zone.Graveyard, dance.CurrentZone);
        Assert.Equal(Zone.Graveyard, creature.CurrentZone);
    }

    [Fact]
    public void P21_DanceOfTheDeadUpkeepLetsEnchantedCreatureControllerPayOrDecline()
    {
        var (engine, state, _, creature) = CastDanceOfTheDead();
        creature.ControllerId = 1;

        PassUntil(engine,
            s => s.CurrentStep == TurnStep.Upkeep && s.Players[s.ActivePlayerIndex].PlayerId == 1,
            "mantenimiento del controlador de la criatura");
        Assert.True(creature.IsTapped);
        Assert.Single(state.Stack);
        state.GetPlayer(1).ManaPool.Add(ManaColor.Black, 1);
        state.GetPlayer(1).ManaPool.Add(ManaColor.Colorless, 1);
        ResolveTopOfStack(engine);

        var payChoice = Assert.Single(state.PendingOptionChoices);
        Assert.Equal(1, payChoice.PlayerId);
        Assert.Equal(2, payChoice.Options.Count);
        Run(engine, new ResolveOptionChoiceAction(1, payChoice.ChoiceId, 0));
        Assert.False(creature.IsTapped);
        Assert.Equal(0, state.GetPlayer(1).ManaPool.Total);

        creature.IsTapped = true;
        var firstControllerTurn = state.TurnNumber;
        PassUntil(engine,
            s => s.TurnNumber > firstControllerTurn
                && s.CurrentStep == TurnStep.Upkeep
                && s.Players[s.ActivePlayerIndex].PlayerId == 1,
            "siguiente mantenimiento del controlador de la criatura");
        Assert.True(creature.IsTapped);
        Assert.Single(state.Stack);
        state.GetPlayer(1).ManaPool.Add(ManaColor.Black, 1);
        state.GetPlayer(1).ManaPool.Add(ManaColor.Colorless, 1);
        ResolveTopOfStack(engine);

        var declineChoice = Assert.Single(state.PendingOptionChoices);
        Run(engine, new ResolveOptionChoiceAction(1, declineChoice.ChoiceId, 1));
        Assert.True(creature.IsTapped);
        Assert.Equal(2, state.GetPlayer(1).ManaPool.Total);
    }

    [Fact]
    public void P21_DanceOfTheDeadDoesNotOfferPaymentWithoutRequiredBlackMana()
    {
        var (engine, state, _, creature) = CastDanceOfTheDead();
        creature.ControllerId = 1;

        PassUntil(engine,
            s => s.CurrentStep == TurnStep.Upkeep && s.Players[s.ActivePlayerIndex].PlayerId == 1,
            "mantenimiento del controlador de la criatura");
        state.GetPlayer(1).ManaPool.Add(ManaColor.Colorless, 2);
        ResolveTopOfStack(engine);

        Assert.Empty(state.PendingOptionChoices);
        Assert.True(creature.IsTapped);
        Assert.Equal(2, state.GetPlayer(1).ManaPool.Total);
    }

    [Fact]
    public void P21_NecromancyReanimatesFromAnyGraveyardAndSacrificesCreatureWhenItLeaves()
    {
        var (engine, state) = CreateMain1();
        var creature = state.CreateCardInstance(Def("necromancy-target", "Target Creature", ["Creature"], "3", "3"), 1, Zone.Graveyard);
        var otherCreature = state.CreateCardInstance(Def("other-target", "Other Creature", ["Creature"], "2", "2"), 2, Zone.Graveyard);
        var necromancy = state.CreateCardInstance(NecromancyDefinition(), 0, Zone.Hand);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 2);

        Run(engine, new CastSpellAction(0, necromancy.InstanceId));
        Assert.Empty(Assert.Single(state.Stack).TargetIds);
        PassUntil(engine, s => s.PendingTargetChoices.Count > 0, "objetivo del disparador de entrada de Necromancy");
        var targetChoice = Assert.Single(state.PendingTargetChoices);
        Assert.Equal(0, targetChoice.PlayerId);
        Assert.Equal(new[] { creature.InstanceId, otherCreature.InstanceId }.Order(), targetChoice.EligibleCardIds.Order());
        Run(engine, new ResolveTargetChoiceAction(0, targetChoice.ChoiceId, creature.InstanceId, TargetIsPlayer: false));
        Assert.Equal([creature.InstanceId], Assert.Single(state.Stack).TargetIds);
        ResolveTopOfStack(engine);

        Assert.Equal(Zone.Battlefield, creature.CurrentZone);
        Assert.Equal(0, creature.ControllerId);
        Assert.Equal(necromancy.InstanceId, creature.Attachments.Single());

        var disenchant = state.CreateCardInstance(Def("disenchant", "Disenchant", ["Instant"], manaCost: "{1}{W}", mv: 2), 0, Zone.Hand);
        state.GetPlayer(0).ManaPool.Add(ManaColor.White, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 1);
        Run(engine, new CastSpellAction(0, disenchant.InstanceId, [necromancy.InstanceId]));
        ResolveTopOfStack(engine);

        Assert.Equal(Zone.Graveyard, necromancy.CurrentZone);
        Assert.Equal(Zone.Graveyard, creature.CurrentZone);
    }

    [Fact]
    public void P21_NecromancyCanBeCastAtInstantSpeedAndSacrificesItselfAtCleanup()
    {
        var (engine, state) = CreateMain1();
        var turnNumber = state.TurnNumber;
        var creature = state.CreateCardInstance(Def("necromancy-target", "Target Creature", ["Creature"], "3", "3"), 1, Zone.Graveyard);
        var necromancy = state.CreateCardInstance(NecromancyDefinition(), 0, Zone.Hand);

        AdvanceToStep(engine, TurnStep.EndStep);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 2);
        Run(engine, new CastSpellAction(0, necromancy.InstanceId));
        ResolveTopOfStack(engine);

        Assert.Equal(Zone.Battlefield, necromancy.CurrentZone);
        Assert.Equal(Zone.Battlefield, creature.CurrentZone);
        var cleanupEvents = PassUntil(engine, s => s.TurnNumber > turnNumber, "limpieza después de lanzar Necromancy como si tuviera flash");

        Assert.Equal(Zone.Graveyard, necromancy.CurrentZone);
        Assert.Equal(Zone.Graveyard, creature.CurrentZone);
        Assert.Contains(cleanupEvents.OfType<PermanentSacrificedEvent>(), item => item.PermanentId == necromancy.InstanceId);
        Assert.Contains(cleanupEvents.OfType<PermanentSacrificedEvent>(), item => item.PermanentId == creature.InstanceId);
    }

    [Fact]
    public void P21_NecromancyCastAtSorceryTimingRemainsAfterCleanup()
    {
        var (engine, state) = CreateMain1();
        var turnNumber = state.TurnNumber;
        var creature = state.CreateCardInstance(Def("necromancy-target", "Target Creature", ["Creature"], "3", "3"), 1, Zone.Graveyard);
        var necromancy = state.CreateCardInstance(NecromancyDefinition(), 0, Zone.Hand);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 2);

        Run(engine, new CastSpellAction(0, necromancy.InstanceId));
        ResolveTopOfStack(engine);
        PassUntil(engine, s => s.TurnNumber > turnNumber, "limpieza tras lanzar Necromancy a velocidad de conjuro");

        Assert.Equal(Zone.Battlefield, necromancy.CurrentZone);
        Assert.Equal(Zone.Battlefield, creature.CurrentZone);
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

    private static (GameEngine Engine, GameState State, CardInstance Dance, CardInstance Creature) CastDanceOfTheDead()
    {
        var (engine, state) = CreateMain1();
        var definition = Def("dance", "Dance of the Dead", ["Enchantment"], manaCost: "{1}{B}", mv: 2, subtypes: ["Aura"]) with
        {
            OracleText = "Enchant creature card in a graveyard\nWhen this Aura enters, if it's on the battlefield, it loses \"enchant creature card in a graveyard\" and gains \"enchant creature put onto the battlefield with this Aura.\" Put enchanted creature card onto the battlefield tapped under your control and attach this Aura to it. When this Aura leaves the battlefield, that creature's controller sacrifices it.\nEnchanted creature gets +1/+1 and doesn't untap during its controller's untap step.\nAt the beginning of the upkeep of enchanted creature's controller, that player may pay {1}{B}. If the player does, untap that creature."
        };
        var dance = state.CreateCardInstance(definition, 0, Zone.Hand);
        var creature = state.CreateCardInstance(Def("grave-creature", "Grizzly Bears", ["Creature"], "3", "3"), 2, Zone.Graveyard);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 1);

        Run(engine, new CastSpellAction(0, dance.InstanceId, [creature.InstanceId]));
        ResolveTopOfStack(engine);
        return (engine, state, dance, creature);
    }

    private static CardDefinition NecromancyDefinition() => Def(
        "necromancy", "Necromancy", ["Enchantment"], manaCost: "{2}{B}", mv: 3) with
    {
        OracleText = "You may cast this spell as though it had flash. If you cast it any time a sorcery couldn't have been cast, the controller of the permanent it becomes sacrifices it at the beginning of the next cleanup step.\nWhen this enchantment enters, if it's on the battlefield, it becomes an Aura with \"enchant creature put onto the battlefield with Necromancy.\" Put target creature card from a graveyard onto the battlefield under your control and attach this enchantment to it. When this enchantment leaves the battlefield, that creature's controller sacrifices it."
    };
}