using System;
using MtgEngine.Core.Actions;

namespace GodotClient.Services;

public static class TableSpellCastValueExtensions
{
    public static PlayerAction? AdjustDraftKicker(this TableSpellCastFlow flow, int delta)
    {
        if (flow.Current is null) return null;
        var max = Math.Max(0, flow.Current.Card.MaxAffordableKicker);
        flow.Current = flow.Current with { DraftKickerCount = Math.Clamp(flow.Current.DraftKickerCount + delta, 0, max) };
        return null;
    }

    public static PlayerAction? SelectKicker(this TableSpellCastFlow flow, int viewerId, int kickerCount)
    {
        if (flow.Current is null || kickerCount < 0 || (!flow.Current.Card.IsMultikicker && kickerCount > 1)) return null;
        flow.Current = flow.Current with { ChosenKickerCount = kickerCount };
        return flow.TryBuildImmediateCast(viewerId);
    }

    public static PlayerAction? AdjustDraftX(this TableSpellCastFlow flow, int delta)
    {
        if (flow.Current is null) return null;
        var max = Math.Max(0, flow.Current.Card.MaxAffordableX);
        flow.Current = flow.Current with { DraftXValue = Math.Clamp(flow.Current.DraftXValue + delta, 0, max) };
        return null;
    }

    public static PlayerAction? SelectX(this TableSpellCastFlow flow, int viewerId, int xValue)
    {
        if (flow.Current is null || xValue < 0) return null;
        flow.Current = flow.Current with { ChosenXValue = xValue };
        return flow.TryBuildImmediateCast(viewerId);
    }
}