using System.Linq;
using MtgEngine.Core.Actions;

namespace GodotClient.Services;

public static class TableSpellCastTargetExtensions
{
    public static PlayerAction? SelectCostCard(this TableSpellCastFlow flow, int viewerId, int costCardId)
    {
        if (flow.Current is null) return null;
        if (flow.Current.CastOption == CastOptionKind.Escape)
        {
            var selected = flow.Current.ChosenExileCostCardIds ?? [];
            if (selected.Contains(costCardId) || selected.Count >= 3) return null;
            flow.Current = flow.Current with { ChosenExileCostCardIds = [.. selected, costCardId] };
            return flow.TryBuildImmediateCast(viewerId);
        }

        if (flow.Current.CastOption == CastOptionKind.Alternative
            && flow.Current.Card.AlternativeCost is { RequiredCardCount: > 1 })
        {
            var selected = flow.Current.ChosenAlternativeCostCardIds ?? [];
            if (selected.Contains(costCardId) || selected.Count >= flow.Current.Card.AlternativeCost.RequiredCardCount) return null;
            flow.Current = flow.Current with { ChosenAlternativeCostCardIds = [.. selected, costCardId] };
            return flow.TryBuildImmediateCast(viewerId);
        }

        flow.Current = flow.Current with { ChosenCostCardId = costCardId };
        return flow.TryBuildImmediateCast(viewerId);
    }

    public static PlayerAction? SelectTarget(this TableSpellCastFlow flow, int viewerId, int targetId)
    {
        if (flow.Current is not { } prompt) return null;
        flow.Current = null;
        return TableSpellCastChoiceExtensions.BuildAction(viewerId, prompt, [targetId]);
    }
}