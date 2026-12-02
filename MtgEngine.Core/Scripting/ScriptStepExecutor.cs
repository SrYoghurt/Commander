using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Scripting;

/// <summary>
/// Ejecuta <see cref="ScriptStep"/> declarativos usando los primitivos nativos de <see cref="MtgEngine.Core"/>.
/// </summary>
public static class ScriptStepExecutor
{
    public static void ExecuteSteps(
        GameState state,
        StackItem item,
        string sourceName,
        IReadOnlyList<ScriptStep> steps,
        List<GameEvent> events)
    {
        foreach (var step in steps)
        {
            ExecuteSingle(state, item, sourceName, step, events);
            if (step.SubSteps.Count > 0)
            {
                ExecuteSteps(state, item, sourceName, step.SubSteps, events);
            }
        }
    }

    private static void ExecuteSingle(
        GameState state, StackItem item, string sourceName, ScriptStep step, List<GameEvent> events)
    {
        switch (step.Verb)
        {
            case ScriptVerb.DealDamage:
                ExecuteDealDamage(state, item, step, events);
                break;
            case ScriptVerb.DamageAllCreatures:
                InteractionEffectHandlers.DamageAllCreatures(state, item.SourceInstanceId, step.Amount, events);
                break;
            case ScriptVerb.DestroyTarget:
                InteractionEffectHandlers.DestroyTarget(state, item, false, false, 0, events);
                break;
            case ScriptVerb.DestroyAllCreatures:
                InteractionEffectHandlers.DestroyAllMatching(state, CardFaceHelper.IsCreature, events);
                break;
            case ScriptVerb.ExileTarget:
                InteractionEffectHandlers.ExileTarget(state, item, false, false, events);
                break;
            case ScriptVerb.BounceTarget:
                DeckSpellHandlers.BounceTarget(state, item, 0, events);
                break;
            case ScriptVerb.CounterSpell:
                InteractionEffectHandlers.CounterTargetSpell(state, item, 0, events);
                break;
            case ScriptVerb.DrawCards:
                var drawTarget = ResolvePlayerTarget(item, step.TargetKind);
                ResourceEffectHandlers.DrawCards(state, drawTarget, step.Amount, 0, events);
                break;
            case ScriptVerb.GainLife:
                ResourceEffectHandlers.AdjustLife(state.GetPlayer(item.ControllerId), step.Amount, events);
                break;
            case ScriptVerb.LoseLife:
                ExecuteLoseLife(state, item, step, events);
                break;
            case ScriptVerb.AddMana:
                ResourceEffectHandlers.AddMana(state, item.ControllerId, step.ManaColor, step.Amount, events);
                break;
            case ScriptVerb.MillCards:
                PermanentLifecycleHelper.MillCards(state, ResolvePlayerTarget(item, step.TargetKind), step.Amount, events);
                break;
            case ScriptVerb.PumpTarget:
                ExecutePump(state, item, step);
                break;
            case ScriptVerb.PutPlusOneCounter:
                ExecutePutCounter(state, item, step.Amount);
                break;
            case ScriptVerb.CreateToken:
                ExecuteCreateTokens(state, item, step, events);
                break;
            case ScriptVerb.SearchLibrary:
                LibrarySearchManager.QueueSearch(
                    state, item.ControllerId, sourceName, step.TargetPrompt,
                    step.SearchFilterKind, step.SearchDestination, step.SearchMaxSelect, events,
                    allowedSubtypes: step.SearchSubtypes.Count > 0 ? step.SearchSubtypes : null,
                    maxNumericValue: step.SearchMaxNumericValue,
                    requireDifferentNames: step.SearchRequireDifferentNames);
                break;
            case ScriptVerb.UntapLands:
                DeckSpellHandlers.UntapControlledLands(state, item.ControllerId, step.Amount, events);
                break;
            case ScriptVerb.DiscardCards:
                ExecuteDiscard(state, item.ControllerId, step.Amount, events);
                break;
            case ScriptVerb.ReanimateTarget:
                DeckSpellHandlers.ReanimateCreature(state, item, loseLifeEqualToMv: false, events);
                break;
            case ScriptVerb.RegrowthTarget:
                ExecuteRegrowth(state, item, events);
                break;
            case ScriptVerb.FightTarget:
                ExecuteFight(state, item, events);
                break;
            case ScriptVerb.DigTopToHand:
                ResourceEffectHandlers.DrawCards(state, item.ControllerId, Math.Max(1, step.SearchMaxSelect), 0, events);
                break;
        }
    }

    private static void ExecuteDealDamage(GameState state, StackItem item, ScriptStep step, List<GameEvent> events)
    {
        if (step.AffectsEachOpponent)
        {
            TriggerHandlers.DamageEachOpponent(state, item.SourceInstanceId, item.ControllerId, step.Amount, events);
            return;
        }

        InteractionEffectHandlers.DamageTarget(state, item, step.Amount, events);
    }

    private static void ExecuteLoseLife(GameState state, StackItem item, ScriptStep step, List<GameEvent> events)
    {
        if (!step.AffectsEachOpponent)
        {
            ResourceEffectHandlers.AdjustLife(state.GetPlayer(item.ControllerId), -step.Amount, events);
            return;
        }

        foreach (var opp in state.Players.Where(p => p.PlayerId != item.ControllerId && !p.HasLost))
        {
            ResourceEffectHandlers.AdjustLife(opp, -step.Amount, events);
        }
    }

    private static void ExecutePump(GameState state, StackItem item, ScriptStep step)
    {
        if (item.TargetIds.Count == 0
            || !state.Cards.TryGetValue(item.TargetIds[0], out var target)
            || target.CurrentZone != Zone.Battlefield)
        {
            return;
        }

        target.UntilEndOfTurnPowerBonus += step.PowerDelta;
        target.UntilEndOfTurnToughnessBonus += step.ToughnessDelta;
        foreach (var kw in step.Keywords) target.UntilEndOfTurnKeywords.Add(kw);
    }

    private static void ExecutePutCounter(GameState state, StackItem item, int amount)
    {
        var targetId = item.TargetIds.Count > 0 ? item.TargetIds[0] : item.SourceInstanceId;
        if (!state.Cards.TryGetValue(targetId, out var target) || target.CurrentZone != Zone.Battlefield) return;
        target.Counters[CounterType.PlusOnePlusOne] = target.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne, 0) + amount;
    }

    private static void ExecuteCreateTokens(GameState state, StackItem item, ScriptStep step, List<GameEvent> events)
    {
        var name = string.IsNullOrWhiteSpace(step.TokenName) ? "Token" : step.TokenName;
        var kws = step.Keywords.Count > 0 ? step.Keywords.ToArray() : null;
        for (var i = 0; i < step.Amount; i++)
        {
            ResourceEffectHandlers.CreateToken(
                state, item.ControllerId, name, step.PowerDelta, step.ToughnessDelta, events, step.TokenTypeLine, kws);
        }
    }

    private static void ExecuteRegrowth(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var card) || card.CurrentZone != Zone.Graveyard) return;
        state.MoveCardZone(card.InstanceId, Zone.Hand);
        events.Add(new ZoneChangedEvent(card.InstanceId, Zone.Graveyard, Zone.Hand));
    }

    private static void ExecuteFight(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var defender) || defender.CurrentZone != Zone.Battlefield) return;
        var attacker = state.Cards.TryGetValue(item.SourceInstanceId, out var src) && src.CurrentZone == Zone.Battlefield && CardCharacteristicEvaluator.IsCreature(state, src)
            ? src
            : state.Battlefield.Select(state.GetCard).FirstOrDefault(c => c.ControllerId == item.ControllerId && c.InstanceId != defender.InstanceId && CardCharacteristicEvaluator.IsCreature(state, c));
        if (attacker is null) return;

        var atkPow = Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(state, attacker));
        var defPow = Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(state, defender));
        if (atkPow > 0) { defender.DamageMarked += atkPow; events.Add(new DamageDealtEvent(attacker.InstanceId, defender.InstanceId, atkPow, false, false)); }
        if (defPow > 0) { attacker.DamageMarked += defPow; events.Add(new DamageDealtEvent(defender.InstanceId, attacker.InstanceId, defPow, false, false)); }
    }

    private static void ExecuteDiscard(GameState state, int playerId, int count, List<GameEvent> events)
    {
        var player = state.GetPlayer(playerId);
        for (var i = 0; i < count && player.Hand.Count > 0; i++)
        {
            var cardId = player.Hand[^1];
            state.MoveCardZone(cardId, Zone.Graveyard);
            events.Add(new ZoneChangedEvent(cardId, Zone.Hand, Zone.Graveyard));
        }
    }

    private static int ResolvePlayerTarget(StackItem item, TargetKind targetKind) =>
        targetKind == TargetKind.Player && item.TargetIds.Count > 0 ? item.TargetIds[0] : item.ControllerId;
}
