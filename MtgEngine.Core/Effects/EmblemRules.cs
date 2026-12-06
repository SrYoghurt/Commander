using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Gestiona la creación, consulta estática, disparo APNAP y resolución de emblemas (CR 114).
/// </summary>
public static class EmblemRules
{
    public const string TriggerKeyPrefix = "emblem:";

    public static EmblemState GrantEmblem(
        GameState state,
        int controllerId,
        EmblemKind kind,
        string sourceName,
        string text,
        List<GameEvent> events)
    {
        var emblem = new EmblemState(state.AllocateEmblemId(), controllerId, kind, sourceName, text);
        state.Emblems.Add(emblem);
        events.Add(new EmblemCreatedEvent(emblem.EmblemId, controllerId, sourceName, text));
        return emblem;
    }

    public static bool HasEmblem(GameState state, int playerId, EmblemKind kind) =>
        state.Emblems.Any(e => e.ControllerId == playerId && e.Kind == kind);

    public static void QueueTriggersForEvent(GameState state, GameEvent ev, List<GameEvent> events)
    {
        if (state.Emblems.Count == 0) return;

        for (var offset = 0; offset < state.Players.Count; offset++)
        {
            var playerId = state.Players[(state.ActivePlayerIndex + offset) % state.Players.Count].PlayerId;
            foreach (var emblem in state.Emblems)
            {
                if (emblem.ControllerId != playerId || !MatchesEvent(state, emblem, ev)) continue;
                PushEmblemTrigger(state, emblem, events);
            }
        }
    }

    public static bool TryResolveTrigger(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TriggerKey is null || !item.TriggerKey.StartsWith(TriggerKeyPrefix, StringComparison.Ordinal))
            return false;

        if (!int.TryParse(item.TriggerKey.AsSpan(TriggerKeyPrefix.Length), out var emblemId))
            return true;

        var emblem = state.Emblems.FirstOrDefault(e => e.EmblemId == emblemId);
        if (emblem is null) return true;

        var controller = state.GetPlayer(emblem.ControllerId);
        if (controller.HasLost) return true;

        switch (emblem.Kind)
        {
            case EmblemKind.ChandraUpkeepDamage:
                ResourceEffectHandlers.AdjustLife(controller, -1, events);
                events.Add(new DamageDealtEvent(item.SourceInstanceId, controller.PlayerId, 1, IsCombatDamage: false, IsCommanderDamage: false));
                break;
            case EmblemKind.NissaLandfallDraw:
                ResourceEffectHandlers.DrawCards(state, controller.PlayerId, 1, 0, events);
                break;
            case EmblemKind.ObNixilisDrawLoseLife:
                ResourceEffectHandlers.AdjustLife(controller, -2, events);
                break;
        }

        return true;
    }

    private static bool MatchesEvent(GameState state, EmblemState emblem, GameEvent ev) => emblem.Kind switch
    {
        EmblemKind.ChandraUpkeepDamage =>
            ev is PhaseChangedEvent { Step: TurnStep.Upkeep }
            && state.Players[state.ActivePlayerIndex].PlayerId == emblem.ControllerId,
        EmblemKind.NissaLandfallDraw =>
            ev is PermanentEnteredBattlefieldEvent pe
            && pe.ControllerId == emblem.ControllerId
            && CardFaceHelper.IsLand(state.GetCard(pe.PermanentId)),
        EmblemKind.ObNixilisDrawLoseLife =>
            ev is CardDrawnEvent,
        _ => false
    };

    private static void PushEmblemTrigger(GameState state, EmblemState emblem, List<GameEvent> events)
    {
        var label = $"{emblem.SourceName} (Emblema): {emblem.Text}";
        var stackItem = new StackItem
        {
            StackItemId = state.AllocateStackItemId(),
            SourceInstanceId = -emblem.EmblemId,
            ControllerId = emblem.ControllerId,
            IsSpell = false,
            TriggerKey = $"{TriggerKeyPrefix}{emblem.EmblemId}",
            DisplayLabel = label
        };
        state.Stack.Add(stackItem);
        events.Add(new TriggerPutOnStackEvent(stackItem.StackItemId, stackItem.SourceInstanceId, emblem.ControllerId, label));
    }
}
