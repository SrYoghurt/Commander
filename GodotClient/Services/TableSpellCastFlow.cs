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
    public PendingSpellCastPrompt? Current { get; internal set; }

    public bool NeedsCastOption => Current is { } p && !p.CastOptionChosen && SpellCastPromptRules.HasOptionalCastOption(p.Card);
    public bool NeedsGiftRecipient => Current is { CastOptionChosen: true, CastOption: CastOptionKind.Gift, GiftRecipientPlayerId: null } p
        && !NeedsCastOption;
    public bool NeedsMode => Current is { } p && !NeedsCastOption && !NeedsGiftRecipient
        && p.Card.AvailableModes.Count > 0 && p.ChosenModeIndex is null;
    public bool NeedsKicker => Current is { } p && !NeedsCastOption && !NeedsGiftRecipient && !NeedsMode
        && p.CastOption == CastOptionKind.Normal && p.Card.HasKicker && p.ChosenKickerCount is null;
    public bool NeedsX => Current is { } p && !NeedsCastOption && !NeedsGiftRecipient && !NeedsMode && !NeedsKicker
        && p.Card.XCount > 0 && p.ChosenXValue is null;
    public bool NeedsCostCard => Current is { } p && !NeedsCastOption && !NeedsGiftRecipient && !NeedsMode && !NeedsKicker && !NeedsX
        && GetSelectedCostCardCount(p) < GetRequiredCostCardCount(p);
    public bool NeedsConvoke => Current is { } p && !NeedsCastOption && !NeedsGiftRecipient && !NeedsMode && !NeedsKicker && !NeedsX && !NeedsCostCard
        && SpellCastPromptRules.HasConvoke(p.Card) && !p.ConvokeSelectionComplete;
    public bool NeedsTarget => Current is { } p && !NeedsCastOption && !NeedsGiftRecipient && !NeedsMode && !NeedsKicker && !NeedsX && !NeedsCostCard
        && !NeedsConvoke && p.EffectiveTargetKind != TargetKind.None;

    public static bool RequiresPrompt(CardView card, CastOptionKind castOption = CastOptionKind.Normal) =>
        card.AvailableModes.Count > 0
        || (castOption == CastOptionKind.Normal && card.HasKicker)
        || (castOption == CastOptionKind.Alternative
            && card.AlternativeCost is { CardPaymentKind: not SpellAlternativeCostCardPaymentKind.None })
        || card.XCount > 0
        || card.RequiredAdditionalCost != SpellAdditionalCostKind.None
        || card.GraveyardCastPermissions.Any(permission => permission.CastOption == castOption
            && permission.AdditionalCost != SpellAdditionalCostKind.None)
        || card.RequiredTargetKind != TargetKind.None
        || (castOption == CastOptionKind.Normal && SpellCastPromptRules.HasOptionalCastOption(card))
        || SpellCastPromptRules.HasConvoke(card)
        || castOption is CastOptionKind.Escape or CastOptionKind.Retrace;

    public bool TryStart(CardView card, CastOptionKind castOption = CastOptionKind.Normal)
    {
        if (!RequiresPrompt(card, castOption)) return false;
        Current = new PendingSpellCastPrompt(
            card,
            CastOption: castOption,
            CastOptionChosen: castOption != CastOptionKind.Normal || !SpellCastPromptRules.HasOptionalCastOption(card));
        return true;
    }

    public void Clear() => Current = null;

    public void Sync(PlayerViewState state)
    {
        if (Current is null) return;
        var updated = FindCastableCard(state, Current.Card.InstanceId, Current.CastOption);
        if (updated is null) { Current = null; return; }
        var clampedDraftX = Math.Clamp(Current.DraftXValue, 0, Math.Max(0, updated.MaxAffordableX));
        var clampedDraftKicker = Math.Clamp(Current.DraftKickerCount, 0, Math.Max(0, updated.MaxAffordableKicker));
        var convokeIds = (Current.ChosenConvokeCreatureIds ?? [])
            .Where(id => state.Battlefield.Any(c => c.InstanceId == id && c.ControllerId == state.ViewerPlayerId
                && !c.IsTapped && SpellCastPromptRules.IsConvokeCreature(c)))
            .ToArray();
        int? giftRecipient = Current.GiftRecipientPlayerId is int recipientId
            && state.Players.Any(player => player.PlayerId == recipientId && !player.HasLost && recipientId != state.ViewerPlayerId)
                ? recipientId
                : null;
        Current = Current with
        {
            Card = updated,
            DraftXValue = clampedDraftX,
            DraftKickerCount = clampedDraftKicker,
            ChosenConvokeCreatureIds = convokeIds,
            GiftRecipientPlayerId = giftRecipient
        };
    }

    private static int GetRequiredCostCardCount(PendingSpellCastPrompt prompt) => prompt.CastOption switch
    {
        CastOptionKind.Escape => 3,
        CastOptionKind.Retrace => 1,
        CastOptionKind.Alternative => prompt.Card.AlternativeCost is { CardPaymentKind: not SpellAlternativeCostCardPaymentKind.None } cost
            ? cost.RequiredCardCount : 0,
        _ => GetRequiredAdditionalCost(prompt) == SpellAdditionalCostKind.None ? 0 : 1
    };

    private static SpellAdditionalCostKind GetRequiredAdditionalCost(PendingSpellCastPrompt prompt) =>
        prompt.Card.GraveyardCastPermissions.FirstOrDefault(permission => permission.CastOption == prompt.CastOption)?.AdditionalCost
        ?? prompt.Card.RequiredAdditionalCost;

    private static int GetSelectedCostCardCount(PendingSpellCastPrompt prompt) => prompt.CastOption == CastOptionKind.Escape
        ? prompt.ChosenExileCostCardIds?.Count ?? 0
        : prompt.CastOption == CastOptionKind.Alternative && prompt.Card.AlternativeCost?.RequiredCardCount > 1
            ? prompt.ChosenAlternativeCostCardIds?.Count ?? 0
        : prompt.ChosenCostCardId is null ? 0 : 1;

    private static CardView? FindCastableCard(PlayerViewState state, int instanceId, CastOptionKind castOption) =>
        state.ViewerHand.FirstOrDefault(c => c.InstanceId == instanceId)
        ?? state.Players.Where(p => p.PlayerId == state.ViewerPlayerId).SelectMany(p => p.CommandZone).FirstOrDefault(c => c.InstanceId == instanceId)
        ?? state.ViewerPlayableExile.FirstOrDefault(c => c.InstanceId == instanceId)
        ?? (castOption is CastOptionKind.Flashback or CastOptionKind.Escape or CastOptionKind.Retrace or CastOptionKind.ExplorationBroodship
            ? state.Players.Where(p => p.PlayerId == state.ViewerPlayerId).SelectMany(p => p.Graveyard).FirstOrDefault(c => c.InstanceId == instanceId)
            : null);
}
