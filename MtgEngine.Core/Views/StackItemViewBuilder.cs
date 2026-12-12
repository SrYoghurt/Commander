using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Views;

/// <summary>
/// Proyecta un <see cref="StackItem"/> a <see cref="StackItemView"/> separando carta,
/// texto de habilidad/modo y resumen legible de objetivos (CQS puro).
/// </summary>
internal static class StackItemViewBuilder
{
    public static StackItemView Build(GameState state, StackItem item)
    {
        var card = state.GetCard(item.SourceInstanceId);
        var cardName = CardFaceHelper.GetName(card);
        var manaCost = ResolveStackManaCost(item, card);
        var abilityText = ResolveAbilityText(item, card, cardName);
        var targetKind = ResolveTargetKind(item, card);
        var targetSummary = FormatTargets(state, item.TargetIds, targetKind);

        return new StackItemView(
            item.StackItemId,
            item.SourceInstanceId,
            cardName,
            CardFaceHelper.GetImagePath(card),
            item.ControllerId,
            item.IsSpell,
            [.. item.TargetIds],
            abilityText,
            item.TriggerKey is not null,
            targetSummary,
            manaCost,
            CardFaceHelper.GetTypeLine(card),
            CardFaceHelper.GetOracleText(card));
    }

    private static string? ResolveAbilityText(StackItem item, CardInstance card, string cardName)
    {
        if (!item.IsSpell)
        {
            return StripCardPrefix(item.DisplayLabel, cardName, card.Definition.Name);
        }

        var parts = new List<string>();
        if (item.CastOption == Actions.CastOptionKind.Prototype
            && BelloCastOptionRules.TryGetPrototypeInfo(card.Definition, out _, out var pPow, out var pTgh, out var pCost))
            parts.Add($"Prototype {pCost} ({pPow}/{pTgh})");
        else if (item.CastOption == Actions.CastOptionKind.Impending
            && BelloCastOptionRules.TryGetImpendingInfo(card.Definition, out var impN, out _, out var impCost))
            parts.Add($"Impending {impN} — {impCost}");
        else if (item.CastOption == Actions.CastOptionKind.Offspring
            && BelloCastOptionRules.TryGetOffspringInfo(card.Definition, out _, out var offCost))
            parts.Add($"Offspring {offCost}");
        if (item.XValue > 0) parts.Add($"X = {item.XValue}");

        var modes = SpellEffectRegistry.GetDefinition(card.Definition.Name)?.Modes;
        if (modes is { Count: > 0 } && item.SelectedModes.Count > 0)
        {
            foreach (var idx in item.SelectedModes)
            {
                if (idx >= 0 && idx < modes.Count) parts.Add(modes[idx].Label);
            }
        }

        return parts.Count > 0 ? string.Join(" • ", parts) : null;
    }

    private static string ResolveStackManaCost(StackItem item, CardInstance card)
    {
        if (item.IsSpell && item.CastOption == Actions.CastOptionKind.Prototype
            && BelloCastOptionRules.TryGetPrototypeInfo(card.Definition, out _, out _, out _, out var protoCost))
            return protoCost;
        if (item.IsSpell && item.CastOption == Actions.CastOptionKind.Impending
            && BelloCastOptionRules.TryGetImpendingInfo(card.Definition, out _, out _, out var impCost))
            return impCost;
        return card.IsTransformed && card.Definition.BackFace is { } bf ? bf.ManaCost : card.Definition.ManaCost;
    }

    private static string? StripCardPrefix(string? displayLabel, string faceName, string fullName)
    {
        if (string.IsNullOrWhiteSpace(displayLabel)) return null;

        foreach (var prefix in new[] { $"{faceName}: ", $"{fullName}: " })
        {
            if (displayLabel.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return displayLabel[prefix.Length..].Trim();
            }
        }

        return displayLabel.Trim();
    }

    private static TargetKind ResolveTargetKind(StackItem item, CardInstance card)
    {
        if (item.IsSpell)
        {
            var spellDef = SpellEffectRegistry.GetDefinition(card.Definition.Name);
            if (spellDef?.Modes is { Count: > 0 } modes && item.SelectedModes.Count > 0)
            {
                var modeIdx = item.SelectedModes[0];
                if (modeIdx >= 0 && modeIdx < modes.Count) return modes[modeIdx].TargetKind;
            }

            return spellDef?.TargetKind ?? TargetKind.None;
        }

        if (item.IsHandAbility && item.AbilityIndex is int handIdx)
            return HandAbilityRegistry.GetAbility(card.Definition, handIdx)?.TargetKind ?? TargetKind.None;

        if (item.AbilityIndex is int abilityIdx)
            return ActivatedAbilityRegistry.GetAbility(card, abilityIdx)?.TargetKind ?? TargetKind.None;

        return TargetKind.None;
    }

    private static string? FormatTargets(GameState state, IReadOnlyList<int> targetIds, TargetKind kind)
    {
        if (targetIds.Count == 0) return null;
        return string.Join(", ", targetIds.Select(id => FormatSingleTarget(state, id, kind)));
    }

    private static string FormatSingleTarget(GameState state, int targetId, TargetKind kind)
    {
        if (kind == TargetKind.SpellOnStack)
        {
            var stackTarget = state.Stack.FirstOrDefault(s => s.StackItemId == targetId);
            return stackTarget is not null
                ? $"{CardFaceHelper.GetName(state.GetCard(stackTarget.SourceInstanceId))} (Pila)"
                : $"Pila #{targetId}";
        }

        if (kind is TargetKind.Player or TargetKind.CreatureOrPlayer)
        {
            var player = state.Players.FirstOrDefault(p => p.PlayerId == targetId);
            if (player is not null) return player.Name;
        }

        if (state.Cards.TryGetValue(targetId, out var card))
        {
            return CardFaceHelper.GetName(card);
        }

        var fallbackPlayer = state.Players.FirstOrDefault(p => p.PlayerId == targetId);
        return fallbackPlayer?.Name ?? $"#{targetId}";
    }
}
