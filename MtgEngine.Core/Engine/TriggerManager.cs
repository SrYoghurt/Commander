using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Recolecta disparadores automáticos (Nivel 4) a partir de eventos recientes y los apila en orden APNAP.
/// </summary>
public sealed class TriggerManager
{
    public void QueueTriggers(GameState state, List<GameEvent> events, int startIndex)
    {
        if (startIndex >= events.Count || state.IsInMulliganPhase)
        {
            return;
        }

        var endIndex = events.Count;
        var pending = new List<(TriggerDefinition Def, CardInstance Source, int TriggerValue, int? TriggeredPlayerId, int? TriggeredPermanentId, IReadOnlyList<int> TargetIds)>();
        var queuedFoodSacrificeTriggers = new HashSet<(int SourceId, int BatchId)>();
        for (var i = startIndex; i < endIndex; i++)
        {
            CollectTriggersForEvent(state, events[i], pending, queuedFoodSacrificeTriggers);
            DelayedEffectRules.ConsumeAtEndStep(state, events[i]);
            EmblemRules.QueueTriggersForEvent(state, events[i], events);
            YgraCompletionPermanentRules.HandleDynamicTriggers(state, events[i], events);
            MultiverseCompletionPermanentRules.HandleDynamicLifeGainAndEndStep(state, events[i], events);
            AminatouChoiceHandlers.HandleDynamicPhaseEvents(state, events[i], events);
            KujaCompletionPermanentRules.HandleDynamicEvents(state, events[i], events);
            KorvoldCompletionPermanentRules.HandleDynamicEvents(state, events[i], events);
            RoothaPermanentRulesB.HandleDynamicEvents(state, events[i], events);
        }

        if (pending.Count == 0)
        {
            return;
        }

        PushInApnapOrder(state, pending, events);
    }

    private static void CollectTriggersForEvent(
        GameState state,
        GameEvent ev,
        List<(TriggerDefinition Def, CardInstance Source, int TriggerValue, int? TriggeredPlayerId, int? TriggeredPermanentId, IReadOnlyList<int> TargetIds)> pending,
        HashSet<(int SourceId, int BatchId)> queuedFoodSacrificeTriggers)
    {
        var context = TriggerEventClassifier.Classify(state, ev);
        if (context.Kinds.Count == 0)
        {
            return;
        }

        foreach (var source in EnumerateCandidateSources(state, ev))
        {
            CollectTriggersForSource(state, ev, source, context, pending, queuedFoodSacrificeTriggers);
        }

        if (ev is LifeChangedEvent lc && lc.NewLife < lc.OldLife)
        {
            state.GetPlayer(lc.PlayerId).LostLifeThisTurn = true;
        }
    }

    private static void CollectTriggersForSource(
        GameState state,
        GameEvent gameEvent,
        CardInstance source,
        TriggerEventContext context,
        List<(TriggerDefinition Def, CardInstance Source, int TriggerValue, int? TriggeredPlayerId, int? TriggeredPermanentId, IReadOnlyList<int> TargetIds)> pending,
        HashSet<(int SourceId, int BatchId)> queuedFoodSacrificeTriggers)
    {
        if (NekoWaifuPermanentRules.HasLostAllAbilities(state, source)) return;
        if (gameEvent is DamageDealtEvent { IsCombatDamage: true, Amount: > 0 } damage
            && context.LayerContext is not null
            && source.InstanceId == damage.SourceId
            && LayerEvaluator.IsBelloAnimated(context.LayerContext, source))
            pending.Add((CombatDamageTriggerRegistry.BelloAnimatedCombatDraw, source, context.TriggerValue,
                context.TriggeredPlayerId, null, context.TargetIds));

        foreach (var definition in TriggerRegistry.GetTriggers(source.Definition).Concat(KeywordTriggerRegistry.GetTriggersFor(state, source)))
        {
            if (!context.Kinds.Contains(definition.Kind) || !definition.Matches(state, source, gameEvent)
                || ShouldSkipDuplicateTrigger(definition, source, gameEvent, pending, queuedFoodSacrificeTriggers)) continue;

            var triggeredPlayerId = definition.GetTriggeredPlayerId?.Invoke(state, source, gameEvent)
                ?? context.TriggeredPlayerId;
            var triggeredPermanentId = definition.GetTriggeredPermanentId?.Invoke(state, source, gameEvent);
            var triggerValue = definition.GetTriggerValue?.Invoke(state, source, gameEvent) ?? context.TriggerValue;
            var targetIds = definition.GetTargetIds?.Invoke(state, source, gameEvent) ?? context.TargetIds;
            var copies = TriggerMultiplierCalculator.GetMultiplier(state, source, definition.Kind, gameEvent);
            for (var copy = 0; copy < copies; copy++)
                pending.Add((definition, source, triggerValue, triggeredPlayerId, triggeredPermanentId, targetIds));
        }
    }

    private static bool ShouldSkipDuplicateTrigger(
        TriggerDefinition definition,
        CardInstance source,
        GameEvent gameEvent,
        IReadOnlyCollection<(TriggerDefinition Def, CardInstance Source, int TriggerValue, int? TriggeredPlayerId, int? TriggeredPermanentId, IReadOnlyList<int> TargetIds)> pending,
        ISet<(int SourceId, int BatchId)> queuedFoodSacrificeTriggers)
    {
        if (definition.TriggerKey == "gitrog_land_gy"
            && pending.Any(item => item.Def.TriggerKey == "gitrog_land_gy" && item.Source.InstanceId == source.InstanceId)) return true;
        return (definition.TriggerKey == "camellia_food_sacrificed"
                && gameEvent is PermanentSacrificedEvent { WasFood: true } sacrifice
                && !queuedFoodSacrificeTriggers.Add((source.InstanceId, sacrifice.BatchId)))
            || (definition.TriggerKey == "professional_face_breaker_combat"
                && gameEvent is DamageDealtEvent { IsCombatDamage: true } combat
                && !queuedFoodSacrificeTriggers.Add((source.InstanceId, combat.TargetId)));
    }

    private static IEnumerable<CardInstance> EnumerateCandidateSources(GameState state, GameEvent ev)
    {
        foreach (var id in state.Battlefield)
        {
            yield return state.GetCard(id);
        }

        if (ev is ZoneChangedEvent { FromZone: Zone.Battlefield } zc
            && !state.Battlefield.Contains(zc.CardInstanceId))
        {
            yield return state.GetCard(zc.CardInstanceId);
        }

        if (ev is PhaseChangedEvent { Step: TurnStep.Main1 })
        {
            var activePlayer = state.Players[state.ActivePlayerIndex];
            foreach (var paradigmId in activePlayer.ParadigmExiledCardIds)
            {
                if (state.Cards.TryGetValue(paradigmId, out var paradigmCard) && paradigmCard.CurrentZone == Zone.Exile)
                    yield return paradigmCard;
            }
        }

        if (ev is DamageDealtEvent { IsCombatDamage: true } dd
            && !state.Battlefield.Contains(dd.SourceId)
            && state.Cards.TryGetValue(dd.SourceId, out var deadDealer))
        {
            yield return deadDealer;
        }

        foreach (var delayedSourceId in DelayedEffectRules.GetEndStepSourceIds(state, ev))
        {
            if (state.Cards.TryGetValue(delayedSourceId, out var delayedSource))
                yield return delayedSource;
        }

        if (ev is SpellPutOnStackEvent spell
            && !state.Battlefield.Contains(spell.CardInstanceId)
            && state.Cards.TryGetValue(spell.CardInstanceId, out var castSource))
        {
            yield return castSource;
        }
    }


    private static void PushInApnapOrder(
        GameState state,
        List<(TriggerDefinition Def, CardInstance Source, int TriggerValue, int? TriggeredPlayerId, int? TriggeredPermanentId, IReadOnlyList<int> TargetIds)> pending,
        List<GameEvent> events)
    {
        for (var offset = 0; offset < state.Players.Count; offset++)
        {
            var playerIdx = (state.ActivePlayerIndex + offset) % state.Players.Count;
            var playerId = state.Players[playerIdx].PlayerId;
            foreach (var (def, source, triggerValue, triggeredPlayerId, triggeredPermanentId, targetIds) in pending.Where(p => p.Source.ControllerId == playerId))
            {
                var stackItem = new StackItem
                {
                    StackItemId = state.AllocateStackItemId(),
                    SourceInstanceId = source.InstanceId,
                    ControllerId = source.ControllerId,
                    IsSpell = false,
                    TriggerKey = def.TriggerKey,
                    TriggerValue = triggerValue,
                    TriggeredPlayerId = triggeredPlayerId,
                    TriggeredPermanentId = triggeredPermanentId,
                    TargetIds = [.. targetIds],
                    DisplayLabel = $"{source.Definition.Name}: {def.Label}"
                };
                state.Stack.Add(stackItem);
                events.Add(new TriggerPutOnStackEvent(stackItem.StackItemId, source.InstanceId, source.ControllerId, def.Label));
                if (def.TargetChoiceKind is TargetKind targetKind)
                    TargetChoiceManager.QueueStackTarget(state, stackItem, targetKind,
                        def.TargetChoicePrompt ?? "Elige un objetivo para la habilidad disparada", events);
            }
        }
    }
}
