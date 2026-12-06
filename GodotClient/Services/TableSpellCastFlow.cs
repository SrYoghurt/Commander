using System;
using System.Linq;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

/// <summary>
/// Administra el flujo multi-paso de lanzamiento de un hechizo (modo, {X}, coste adicional y objetivo).
/// </summary>
public sealed class TableSpellCastFlow
{
    public PendingSpellCastPrompt? Current { get; private set; }

    public bool NeedsMode => Current is { } p && p.Card.AvailableModes.Count > 0 && p.ChosenModeIndex is null;
    public bool NeedsX => Current is { } p && !NeedsMode && p.Card.XCount > 0 && p.ChosenXValue is null;
    public bool NeedsCostCard => Current is { } p && !NeedsMode && !NeedsX && p.Card.RequiredAdditionalCost != SpellAdditionalCostKind.None && p.ChosenCostCardId is null;
    public bool NeedsTarget => Current is { } p && !NeedsMode && !NeedsX && !NeedsCostCard && p.EffectiveTargetKind != TargetKind.None;

    public static bool RequiresPrompt(CardView card) =>
        card.AvailableModes.Count > 0
        || card.XCount > 0
        || card.RequiredAdditionalCost != SpellAdditionalCostKind.None
        || card.RequiredTargetKind != TargetKind.None;

    public bool TryStart(CardView card)
    {
        if (!RequiresPrompt(card)) return false;
        Current = new PendingSpellCastPrompt(card);
        return true;
    }

    public void Clear() => Current = null;

    public void Sync(PlayerViewState state)
    {
        if (Current is null) return;
        var updated = FindCastableCard(state, Current.Card.InstanceId);
        if (updated is null) { Current = null; return; }
        var clampedDraft = Math.Clamp(Current.DraftXValue, 0, Math.Max(0, updated.MaxAffordableX));
        Current = Current with { Card = updated, DraftXValue = clampedDraft };
    }

    public PlayerAction? SelectMode(int viewerId, int modeIndex)
    {
        if (Current is null || modeIndex < 0 || modeIndex >= Current.Card.AvailableModes.Count) return null;
        Current = Current with { ChosenModeIndex = modeIndex };
        return TryBuildImmediateCast(viewerId);
    }

    public PlayerAction? AdjustDraftX(int delta)
    {
        if (Current is null) return null;
        var max = Math.Max(0, Current.Card.MaxAffordableX);
        Current = Current with { DraftXValue = Math.Clamp(Current.DraftXValue + delta, 0, max) };
        return null;
    }

    public PlayerAction? SelectX(int viewerId, int xValue)
    {
        if (Current is null || xValue < 0) return null;
        Current = Current with { ChosenXValue = xValue };
        return TryBuildImmediateCast(viewerId);
    }

    public PlayerAction? SelectCostCard(int viewerId, int costCardId)
    {
        if (Current is null) return null;
        Current = Current with { ChosenCostCardId = costCardId };
        return TryBuildImmediateCast(viewerId);
    }

    public PlayerAction? SelectTarget(int viewerId, int targetId)
    {
        if (Current is not { } p) return null;
        Current = null;
        return BuildAction(viewerId, p, [targetId]);
    }

    private PlayerAction? TryBuildImmediateCast(int viewerId)
    {
        if (NeedsMode || NeedsX || NeedsCostCard || NeedsTarget || Current is not { } p) return null;
        Current = null;
        return BuildAction(viewerId, p, null);
    }

    private static CastSpellAction BuildAction(int viewerId, PendingSpellCastPrompt p, int[]? targetIds) =>
        new(
            viewerId,
            p.Card.InstanceId,
            TargetIds: targetIds,
            SelectedModes: p.ChosenModeIndex is int m ? [m] : null,
            XValue: p.ChosenXValue ?? 0,
            AdditionalCostCardId: p.ChosenCostCardId);

    private static CardView? FindCastableCard(PlayerViewState state, int instanceId) =>
        state.ViewerHand.FirstOrDefault(c => c.InstanceId == instanceId)
        ?? state.Players.Where(p => p.PlayerId == state.ViewerPlayerId).SelectMany(p => p.CommandZone).FirstOrDefault(c => c.InstanceId == instanceId)
        ?? state.ViewerPlayableExile.FirstOrDefault(c => c.InstanceId == instanceId);
}
