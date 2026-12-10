using MtgEngine.Core.Actions;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;
using static MtgEngine.Tests.Support.EngineTestDriver;
using static MtgEngine.Tests.Support.FourPlayerMatchHelper;

namespace MtgEngine.Tests.Effects;

public sealed class BelloDeckCoverageTests
{
    [Fact]
    public void P21_WarstormSurgeTargetsPlayerAndUsesEnteredCreaturePowerWhenItResolves()
    {
        var (engine, state) = CreateMain1();
        state.CreateCardInstance(Def("surge", "Warstorm Surge", ["Enchantment"], manaCost: "{5}{R}", mv: 6), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("violence", "Gratuitous Violence", ["Enchantment"]), 0, Zone.Battlefield);
        var planeswalker = state.CreateCardInstance(Def("walker", "Test Walker", ["Planeswalker"]), 1, Zone.Battlefield);
        var creature = state.CreateCardInstance(
            Def("bear", "Grizzly Bear", ["Creature"], "3", "3", manaCost: "{1}{G}", mv: 2), 0, Zone.Battlefield);
        var enteredEvent = new PermanentEnteredBattlefieldEvent(
            creature.InstanceId, creature.Definition.Name, creature.ControllerId, false);

        new TriggerManager().QueueTriggers(state, [enteredEvent], 0);

        var item = Assert.Single(state.Stack, stackItem => stackItem.TriggerKey == "warstorm_surge_creature_etb");
        Assert.Equal(creature.InstanceId, item.TriggeredPermanentId);
        var choice = Assert.Single(state.PendingTargetChoices);
        Assert.Contains(1, choice.EligiblePlayerIds);
        Assert.Contains(creature.InstanceId, choice.EligibleCardIds);
        Assert.Contains(planeswalker.InstanceId, choice.EligibleCardIds);

        creature.UntilEndOfTurnPowerBonus = 1;
        Run(engine, new ResolveTargetChoiceAction(0, choice.ChoiceId, 1, TargetIsPlayer: true));
        var damageEvents = ResolveTopOfStack(engine).OfType<DamageDealtEvent>().ToArray();

        Assert.Equal(32, state.GetPlayer(1).Life);
        Assert.Contains(damageEvents, damage => damage.SourceId == creature.InstanceId
            && damage.TargetId == 1 && damage.Amount == 8 && !damage.IsCombatDamage);
    }

    [Fact]
    public void P21_WarstormSurgeOnlyTriggersForCreaturesThatEnterUnderItsController()
    {
        var (_, state) = CreateMain1();
        var surge = state.CreateCardInstance(Def("surge", "Warstorm Surge", ["Enchantment"]), 0, Zone.Battlefield);
        var ownCreature = state.CreateCardInstance(Def("own", "Own Bear", ["Creature"], "2", "2"), 0, Zone.Battlefield);
        var opposingCreature = state.CreateCardInstance(Def("opposing", "Opposing Bear", ["Creature"], "2", "2"), 1, Zone.Battlefield);
        var ownArtifact = state.CreateCardInstance(Def("artifact", "Artifact", ["Artifact"]), 0, Zone.Battlefield);
        var trigger = Assert.Single(TriggerRegistry.GetTriggers(surge.Definition));

        Assert.True(trigger.Matches(state, surge,
            new PermanentEnteredBattlefieldEvent(ownCreature.InstanceId, ownCreature.Definition.Name, 0, false)));
        Assert.False(trigger.Matches(state, surge,
            new PermanentEnteredBattlefieldEvent(opposingCreature.InstanceId, opposingCreature.Definition.Name, 1, false)));
        Assert.False(trigger.Matches(state, surge,
            new PermanentEnteredBattlefieldEvent(ownArtifact.InstanceId, ownArtifact.Definition.Name, 0, false)));
    }

    [Fact]
    public void P21_WarstormSurgeUsesLastKnownPowerIfTheCreatureLeavesBeforeResolution()
    {
        var (engine, state) = CreateMain1();
        var surge = state.CreateCardInstance(Def("surge", "Warstorm Surge", ["Enchantment"]), 0, Zone.Battlefield);
        var creature = state.CreateCardInstance(Def("bear", "Grizzly Bear", ["Creature"], "3", "3"), 0, Zone.Battlefield);
        var enteredEvent = new PermanentEnteredBattlefieldEvent(
            creature.InstanceId, creature.Definition.Name, creature.ControllerId, false);

        new TriggerManager().QueueTriggers(state, [enteredEvent], 0);
        var stackItem = Assert.Single(state.Stack, item => item.TriggerKey == "warstorm_surge_creature_etb");
        Assert.Equal(surge.InstanceId, stackItem.SourceInstanceId);
        var choice = Assert.Single(state.PendingTargetChoices);
        Run(engine, new ResolveTargetChoiceAction(0, choice.ChoiceId, 1, TargetIsPlayer: true));
        creature.UntilEndOfTurnPowerBonus = 2;
        state.MoveCardZone(creature.InstanceId, Zone.Graveyard);

        var damageEvents = ResolveTopOfStack(engine).OfType<DamageDealtEvent>().ToArray();

        Assert.Equal(35, state.GetPlayer(1).Life);
        Assert.Contains(damageEvents, damage => damage.SourceId == creature.InstanceId
            && damage.TargetId == 1 && damage.Amount == 5);
    }

    [Fact]
    public void P21_WarstormSurgeDoesNotDamageATargetThatLeavesBeforeResolution()
    {
        var (engine, state) = CreateMain1();
        state.CreateCardInstance(Def("surge", "Warstorm Surge", ["Enchantment"]), 0, Zone.Battlefield);
        var creature = state.CreateCardInstance(Def("bear", "Grizzly Bear", ["Creature"], "3", "3"), 0, Zone.Battlefield);
        var enteredEvent = new PermanentEnteredBattlefieldEvent(
            creature.InstanceId, creature.Definition.Name, creature.ControllerId, false);

        new TriggerManager().QueueTriggers(state, [enteredEvent], 0);
        var choice = Assert.Single(state.PendingTargetChoices);
        Run(engine, new ResolveTargetChoiceAction(0, choice.ChoiceId, creature.InstanceId, TargetIsPlayer: false));
        state.MoveCardZone(creature.InstanceId, Zone.Graveyard);

        var damageEvents = ResolveTopOfStack(engine).OfType<DamageDealtEvent>();

        Assert.Equal(40, state.GetPlayer(1).Life);
        Assert.Empty(damageEvents);
    }
}