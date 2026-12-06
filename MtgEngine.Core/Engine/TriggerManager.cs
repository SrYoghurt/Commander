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
        var pending = new List<(TriggerDefinition Def, CardInstance Source, int TriggerValue, int? TriggeredPlayerId, IReadOnlyList<int> TargetIds)>();
        for (var i = startIndex; i < endIndex; i++)
        {
            CollectTriggersForEvent(state, events[i], pending);
            EmblemRules.QueueTriggersForEvent(state, events[i], events);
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
        List<(TriggerDefinition Def, CardInstance Source, int TriggerValue, int? TriggeredPlayerId, IReadOnlyList<int> TargetIds)> pending)
    {
        var kinds = GetKindsForEvent(state, ev);
        if (kinds.Count == 0)
        {
            return;
        }

        var triggerValue = ev switch
        {
            SpellPutOnStackEvent sp => (int)state.GetCard(sp.CardInstanceId).Definition.ManaValue,
            DamageDealtEvent dd => dd.Amount,
            LifeChangedEvent lifeEv => lifeEv.OldLife - lifeEv.NewLife,
            CountersAddedEvent ca => ca.Amount,
            _ => 0
        };
        int? triggeredPlayerId = ev switch
        {
            CardDrawnEvent cd => cd.PlayerId,
            PermanentEnteredBattlefieldEvent pe => pe.ControllerId,
            SpellPutOnStackEvent sp => sp.ControllerId,
            AbilityActivatedEvent ab => ab.ControllerId,
            SpellCounteredEvent sc => sc.CounteredByControllerId,
            CountersAddedEvent ca => ca.ControllerId,
            LifeChangedEvent lifeEv => lifeEv.PlayerId,
            PermanentTappedEvent pt => state.GetCard(pt.PermanentId).ControllerId,
            ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } zc => state.GetCard(zc.CardInstanceId).ControllerId,
            DamageDealtEvent dd when state.Players.Any(p => p.PlayerId == dd.TargetId) => dd.TargetId,
            _ => null
        };
        IReadOnlyList<int> targetIds = ev switch
        {
            DamageDealtEvent dmg => [dmg.TargetId],
            PermanentEnteredBattlefieldEvent pe => [pe.PermanentId],
            SpellPutOnStackEvent sp => [sp.StackItemId],
            AbilityActivatedEvent ab => [ab.StackItemId],
            CountersAddedEvent ca => [ca.TargetPermanentId],
            AttackersDeclaredEvent { AttackerToDefenderMap.Count: 1 } ad => [ad.AttackerToDefenderMap.Keys.First()],
            PermanentTappedEvent pt => [pt.PermanentId],
            _ => []
        };
        var layerCtx = kinds.Contains(TriggerKind.CombatDamageToPlayer) ? BattlefieldLayerContext.Create(state) : null;

        foreach (var source in EnumerateCandidateSources(state, ev))
        {
            if (ev is DamageDealtEvent { IsCombatDamage: true, Amount: > 0 } dd
                && layerCtx is not null
                && source.InstanceId == dd.SourceId
                && LayerEvaluator.IsBelloAnimated(layerCtx, source))
            {
                pending.Add((CombatDamageTriggerRegistry.BelloAnimatedCombatDraw, source, triggerValue, triggeredPlayerId, targetIds));
            }

            foreach (var def in TriggerRegistry.GetTriggers(source.Definition).Concat(KeywordTriggerRegistry.GetTriggersFor(state, source)))
            {
                if (!kinds.Contains(def.Kind) || !def.Matches(state, source, ev))
                {
                    continue;
                }

                if (def.TriggerKey == "gitrog_land_gy" && pending.Any(p => p.Def.TriggerKey == "gitrog_land_gy" && p.Source.InstanceId == source.InstanceId))
                {
                    continue;
                }

                var copies = GetTriggerMultiplier(state, source, def.Kind);
                for (var c = 0; c < copies; c++)
                {
                    pending.Add((def, source, triggerValue, triggeredPlayerId, targetIds));
                }
            }
        }

        if (ev is LifeChangedEvent lc && lc.NewLife < lc.OldLife)
        {
            state.GetPlayer(lc.PlayerId).LostLifeThisTurn = true;
        }
    }

    private static IReadOnlyList<TriggerKind> GetKindsForEvent(GameState state, GameEvent ev) => ev switch
    {
        PermanentEnteredBattlefieldEvent pe => CardFaceHelper.IsLand(state.GetCard(pe.PermanentId))
            ? [TriggerKind.EntersBattlefield, TriggerKind.Landfall]
            : [TriggerKind.EntersBattlefield],
        ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } zc =>
            CardTypeHelper.IsLand(state.GetCard(zc.CardInstanceId).Definition)
                ? [TriggerKind.Dies, TriggerKind.LandToGraveyard]
                : [TriggerKind.Dies],
        ZoneChangedEvent { FromZone: Zone.Graveyard } => [TriggerKind.CardLeftGraveyard],
        ZoneChangedEvent { ToZone: Zone.Graveyard } zc => GetNonBattlefieldGraveyardKinds(state.GetCard(zc.CardInstanceId).Definition),
        PermanentSacrificedEvent => [TriggerKind.Sacrificed],
        AttackersDeclaredEvent => [TriggerKind.Attacks],
        SpellPutOnStackEvent => [TriggerKind.SpellCast, TriggerKind.Targeted],
        AbilityActivatedEvent => [TriggerKind.Targeted],
        SpellCounteredEvent => [TriggerKind.SpellCountered],
        CountersAddedEvent => [TriggerKind.CountersAdded],
        PhaseChangedEvent { Step: TurnStep.Upkeep } => [TriggerKind.Upkeep],
        PhaseChangedEvent { Step: TurnStep.Main1 } => [TriggerKind.PrecombatMain],
        PhaseChangedEvent { Step: TurnStep.BeginningOfCombat } => [TriggerKind.BeginningOfCombat],
        PhaseChangedEvent { Step: TurnStep.EndStep } => [TriggerKind.EndStep],
        CardDrawnEvent => [TriggerKind.CardDrawn],
        PermanentTappedEvent { IsTapped: true } pt when CardFaceHelper.IsLand(state.GetCard(pt.PermanentId)) => [TriggerKind.LandTappedForMana],
        LifeChangedEvent lc when lc.NewLife < lc.OldLife => [TriggerKind.OpponentLostLife],
        DamageDealtEvent { IsCombatDamage: true, Amount: > 0 } dd when state.Players.Any(p => p.PlayerId == dd.TargetId)
            => [TriggerKind.CombatDamageToPlayer, TriggerKind.DamageDealt],
        DamageDealtEvent { Amount: > 0 } => [TriggerKind.DamageDealt],
        _ => []
    };

    private static IReadOnlyList<TriggerKind> GetNonBattlefieldGraveyardKinds(CardDefinition def)
    {
        var isLand = CardTypeHelper.IsLand(def);
        var isCreature = CardTypeHelper.IsCreature(def);
        if (isLand && isCreature) return [TriggerKind.LandToGraveyard, TriggerKind.CreatureToGraveyard];
        if (isLand) return [TriggerKind.LandToGraveyard];
        if (isCreature) return [TriggerKind.CreatureToGraveyard];
        return [];
    }

    private static IEnumerable<CardInstance> EnumerateCandidateSources(GameState state, GameEvent ev)
    {
        foreach (var id in state.Battlefield)
        {
            yield return state.GetCard(id);
        }

        if (ev is ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } zc
            && !state.Battlefield.Contains(zc.CardInstanceId))
        {
            yield return state.GetCard(zc.CardInstanceId);
        }

        if (ev is DamageDealtEvent { IsCombatDamage: true } dd
            && !state.Battlefield.Contains(dd.SourceId)
            && state.Cards.TryGetValue(dd.SourceId, out var deadDealer))
        {
            yield return deadDealer;
        }
    }

    private sealed record TriggerDoublerRule(string DoublerCardName, Func<CardInstance, TriggerKind, bool> AppliesTo);

    private static readonly TriggerDoublerRule[] TriggerDoublers =
    [
        new("Ancient Greenwarden", (_, kind) => kind == TriggerKind.Landfall),
        new("Harmonic Prodigy", (source, _) =>
            !source.Definition.Name.Equals("Harmonic Prodigy", StringComparison.OrdinalIgnoreCase)
            && source.Definition.Subtypes.Any(st =>
                st.Equals("Wizard", StringComparison.OrdinalIgnoreCase)
                || st.Equals("Shaman", StringComparison.OrdinalIgnoreCase)))
    ];

    private static int GetTriggerMultiplier(GameState state, CardInstance source, TriggerKind kind) =>
        TriggerDoublers.Any(rule => rule.AppliesTo(source, kind) && ControlsCard(state, source.ControllerId, rule.DoublerCardName))
            ? 2
            : 1;

    private static bool ControlsCard(GameState state, int controllerId, string name) =>
        state.Battlefield.Any(id =>
        {
            var c = state.GetCard(id);
            return c.ControllerId == controllerId && c.Definition.Name.Equals(name, StringComparison.OrdinalIgnoreCase);
        });

    private static void PushInApnapOrder(
        GameState state,
        List<(TriggerDefinition Def, CardInstance Source, int TriggerValue, int? TriggeredPlayerId, IReadOnlyList<int> TargetIds)> pending,
        List<GameEvent> events)
    {
        for (var offset = 0; offset < state.Players.Count; offset++)
        {
            var playerIdx = (state.ActivePlayerIndex + offset) % state.Players.Count;
            var playerId = state.Players[playerIdx].PlayerId;
            foreach (var (def, source, triggerValue, triggeredPlayerId, targetIds) in pending.Where(p => p.Source.ControllerId == playerId))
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
                    TargetIds = [.. targetIds],
                    DisplayLabel = $"{source.Definition.Name}: {def.Label}"
                };
                state.Stack.Add(stackItem);
                events.Add(new TriggerPutOnStackEvent(stackItem.StackItemId, source.InstanceId, source.ControllerId, def.Label));
            }
        }
    }
}
