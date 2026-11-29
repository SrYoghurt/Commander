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

        var pending = new List<(TriggerDefinition Def, CardInstance Source, int TriggerValue)>();
        for (var i = startIndex; i < events.Count; i++)
        {
            CollectTriggersForEvent(state, events[i], pending);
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
        List<(TriggerDefinition Def, CardInstance Source, int TriggerValue)> pending)
    {
        var kinds = GetKindsForEvent(state, ev);
        if (kinds.Count == 0)
        {
            return;
        }

        var triggerValue = ev is SpellPutOnStackEvent sp
            ? (int)state.GetCard(sp.CardInstanceId).Definition.ManaValue
            : 0;

        foreach (var source in EnumerateCandidateSources(state, ev))
        {
            foreach (var def in TriggerRegistry.GetTriggers(source.Definition))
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
                    pending.Add((def, source, triggerValue));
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
        PermanentEnteredBattlefieldEvent pe => CardTypeHelper.IsLand(state.GetCard(pe.PermanentId).Definition)
            ? [TriggerKind.EntersBattlefield, TriggerKind.Landfall]
            : [TriggerKind.EntersBattlefield],
        ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } zc =>
            CardTypeHelper.IsLand(state.GetCard(zc.CardInstanceId).Definition)
                ? [TriggerKind.Dies, TriggerKind.LandToGraveyard]
                : [TriggerKind.Dies],
        ZoneChangedEvent { ToZone: Zone.Graveyard } zc when CardTypeHelper.IsLand(state.GetCard(zc.CardInstanceId).Definition) =>
            [TriggerKind.LandToGraveyard],
        PermanentSacrificedEvent => [TriggerKind.Sacrificed],
        AttackersDeclaredEvent => [TriggerKind.Attacks],
        SpellPutOnStackEvent => [TriggerKind.SpellCast],
        PhaseChangedEvent { Step: TurnStep.Upkeep } => [TriggerKind.Upkeep],
        PhaseChangedEvent { Step: TurnStep.EndStep } => [TriggerKind.EndStep],
        LifeChangedEvent lc when lc.NewLife < lc.OldLife => [TriggerKind.OpponentLostLife],
        _ => []
    };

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
    }

    private static int GetTriggerMultiplier(GameState state, CardInstance source, TriggerKind kind)
    {
        if (kind == TriggerKind.Landfall && ControlsCard(state, source.ControllerId, "Ancient Greenwarden"))
        {
            return 2;
        }

        var isWizardOrShaman = source.Definition.Subtypes.Any(st =>
            st.Equals("Wizard", StringComparison.OrdinalIgnoreCase)
            || st.Equals("Shaman", StringComparison.OrdinalIgnoreCase));
        if (isWizardOrShaman
            && !source.Definition.Name.Equals("Harmonic Prodigy", StringComparison.OrdinalIgnoreCase)
            && ControlsCard(state, source.ControllerId, "Harmonic Prodigy"))
        {
            return 2;
        }

        return 1;
    }

    private static bool ControlsCard(GameState state, int controllerId, string name) =>
        state.Battlefield.Any(id =>
        {
            var c = state.GetCard(id);
            return c.ControllerId == controllerId && c.Definition.Name.Equals(name, StringComparison.OrdinalIgnoreCase);
        });

    private static void PushInApnapOrder(
        GameState state,
        List<(TriggerDefinition Def, CardInstance Source, int TriggerValue)> pending,
        List<GameEvent> events)
    {
        for (var offset = 0; offset < state.Players.Count; offset++)
        {
            var playerIdx = (state.ActivePlayerIndex + offset) % state.Players.Count;
            var playerId = state.Players[playerIdx].PlayerId;
            foreach (var (def, source, triggerValue) in pending.Where(p => p.Source.ControllerId == playerId))
            {
                var stackItem = new StackItem
                {
                    StackItemId = state.AllocateStackItemId(),
                    SourceInstanceId = source.InstanceId,
                    ControllerId = source.ControllerId,
                    IsSpell = false,
                    TriggerKey = def.TriggerKey,
                    TriggerValue = triggerValue,
                    DisplayLabel = $"{source.Definition.Name}: {def.Label}"
                };
                state.Stack.Add(stackItem);
                events.Add(new TriggerPutOnStackEvent(stackItem.StackItemId, source.InstanceId, source.ControllerId, def.Label));
            }
        }
    }
}
