using System.Linq;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

public static class TableSpellCastChoiceExtensions
{
    public static PlayerAction? SelectCastOption(this TableSpellCastFlow flow, int viewerId, CastOptionKind castOption)
    {
        if (flow.Current is not { } prompt || !flow.NeedsCastOption || !IsSupportedCastOption(prompt.Card, castOption)) return null;
        flow.Current = prompt with { CastOption = castOption, CastOptionChosen = true, GiftRecipientPlayerId = null };
        return flow.TryBuildImmediateCast(viewerId);
    }

    public static PlayerAction? SelectGiftRecipient(this TableSpellCastFlow flow, PlayerViewState state, int recipientId)
    {
        if (flow.Current is not { } prompt || !flow.NeedsGiftRecipient || recipientId == state.ViewerPlayerId
            || !state.Players.Any(player => player.PlayerId == recipientId && !player.HasLost)) return null;
        flow.Current = prompt with { GiftRecipientPlayerId = recipientId };
        return flow.TryBuildImmediateCast(state.ViewerPlayerId);
    }

    public static PlayerAction? ToggleConvokeCreature(this TableSpellCastFlow flow, PlayerViewState state, int creatureId)
    {
        if (flow.Current is not { } prompt || !flow.NeedsConvoke || !SpellCastPromptRules.HasConvoke(prompt.Card)) return null;
        var creature = state.Battlefield.FirstOrDefault(card => card.InstanceId == creatureId
            && card.ControllerId == state.ViewerPlayerId && !card.IsTapped && SpellCastPromptRules.IsConvokeCreature(card));
        if (creature is null) return null;

        var selected = (prompt.ChosenConvokeCreatureIds ?? []).ToList();
        if (selected.Contains(creatureId)) selected.Remove(creatureId);
        else selected.Add(creatureId);
        flow.Current = prompt with { ChosenConvokeCreatureIds = selected };
        return null;
    }

    public static PlayerAction? ConfirmConvoke(this TableSpellCastFlow flow, int viewerId)
    {
        if (flow.Current is not { } prompt || !flow.NeedsConvoke) return null;
        flow.Current = prompt with { ConvokeSelectionComplete = true };
        return flow.TryBuildImmediateCast(viewerId);
    }

    public static PlayerAction? SelectMode(this TableSpellCastFlow flow, int viewerId, int modeIndex)
    {
        if (flow.Current is null || modeIndex < 0 || modeIndex >= flow.Current.Card.AvailableModes.Count) return null;
        flow.Current = flow.Current with { ChosenModeIndex = modeIndex };
        return flow.TryBuildImmediateCast(viewerId);
    }

    internal static PlayerAction? TryBuildImmediateCast(this TableSpellCastFlow flow, int viewerId)
    {
        if (flow.NeedsCastOption || flow.NeedsGiftRecipient || flow.NeedsMode || flow.NeedsKicker || flow.NeedsX
            || flow.NeedsCostCard || flow.NeedsConvoke || flow.NeedsTarget || flow.Current is not { } prompt) return null;
        flow.Current = null;
        return BuildAction(viewerId, prompt, null);
    }

    internal static CastSpellAction BuildAction(int viewerId, PendingSpellCastPrompt prompt, int[]? targetIds)
    {
        var kickerCount = prompt.ChosenKickerCount ?? 0;
        var castOption = kickerCount > 0 && prompt.CastOption == CastOptionKind.Normal
            ? CastOptionKind.Kicker
            : prompt.CastOption;
        return new(
            viewerId,
            prompt.Card.InstanceId,
            TargetIds: targetIds,
            SelectedModes: prompt.ChosenModeIndex is int mode ? [mode] : null,
            XValue: prompt.ChosenXValue ?? 0,
            AdditionalCostCardId: castOption == CastOptionKind.Alternative ? null : prompt.ChosenCostCardId,
            CastOption: castOption,
            KickerCount: kickerCount,
            ConvokeCreatureIds: prompt.ChosenConvokeCreatureIds is { Count: > 0 } convokeIds ? convokeIds : null,
            GiftRecipientPlayerId: prompt.GiftRecipientPlayerId,
            AdditionalCostCardIds: prompt.ChosenExileCostCardIds,
            AlternativeCostCardId: castOption == CastOptionKind.Alternative ? prompt.ChosenCostCardId : null,
            AlternativeCostCardIds: castOption == CastOptionKind.Alternative ? prompt.ChosenAlternativeCostCardIds : null,
            AutoTap: GameSettingsService.Current.AutoTapEnabled);
    }

    private static bool IsSupportedCastOption(CardView card, CastOptionKind castOption) => castOption switch
    {
        CastOptionKind.Normal => true,
        CastOptionKind.Gift => SpellCastPromptRules.HasGift(card),
        CastOptionKind.Alternative => card.AlternativeCost is not null,
        CastOptionKind.Adventure => SpellCastPromptRules.HasAdventure(card),
        CastOptionKind.RoomBackHalf => SpellCastPromptRules.IsRoom(card),
        CastOptionKind.Prototype => SpellCastPromptRules.HasPrototype(card),
        CastOptionKind.Impending => SpellCastPromptRules.HasImpending(card),
        CastOptionKind.Offspring => SpellCastPromptRules.HasOffspring(card),
        _ => false
    };
}