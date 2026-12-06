using System;
using System.Linq;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

/// <summary>
/// Coordina el estado local pendiente de prompts en mesa (maná, shocklands, habilidades y lanzamiento de hechizos).
/// </summary>
public sealed class TableActionPromptState
{
    public TableSpellCastFlow SpellCast { get; } = new();
    public TableAbilityPromptFlow Abilities { get; } = new();
    public CardView? PendingManaSource { get; private set; }
    public CardView? PendingShockland { get; private set; }
    public CardView? PendingPermanentMenu { get; private set; }
    public CardView? PendingHandMenu { get; private set; }

    public bool IsWaitingForCardTarget => SpellCast.NeedsTarget || Abilities.Target is not null;

    public bool HasPendingPrompt =>
        SpellCast.Current is not null || Abilities.HasPending
        || PendingManaSource is not null || PendingShockland is not null
        || PendingPermanentMenu is not null || PendingHandMenu is not null;

    public void Sync(PlayerViewState state)
    {
        if (state.IsInMulliganPhase || state.PriorityPlayerId != state.ViewerPlayerId) { Clear(); return; }
        SpellCast.Sync(state);
        Abilities.Sync(state);
        if (PendingManaSource is not null && !state.Battlefield.Any(c => c.InstanceId == PendingManaSource.InstanceId && !c.IsTapped)) PendingManaSource = null;
        if (PendingPermanentMenu is not null && !state.Battlefield.Any(c => c.InstanceId == PendingPermanentMenu.InstanceId)) PendingPermanentMenu = null;
        if (PendingHandMenu is not null && !state.ViewerHand.Any(c => c.InstanceId == PendingHandMenu.InstanceId)) PendingHandMenu = null;
        if (PendingShockland is not null
            && !state.ViewerHand.Any(c => c.InstanceId == PendingShockland.InstanceId)
            && !state.ViewerPlayableExile.Any(c => c.InstanceId == PendingShockland.InstanceId)) PendingShockland = null;
    }

    public void Clear()
    {
        SpellCast.Clear();
        Abilities.Clear();
        PendingManaSource = null; PendingShockland = null;
        PendingPermanentMenu = null; PendingHandMenu = null;
    }

    public bool TryResolveCardClick(PlayerViewState state, CardView card, out PlayerAction? immediateAction)
    {
        immediateAction = TablePromptHelpers.ResolveTargetClick(this, state, card);
        if (immediateAction is not null || IsWaitingForCardTarget || Abilities.Discard?.ChosenCardIds.Count > 0) return true;

        if (card.CurrentZone == Zone.Hand && card.OwnerId == state.ViewerPlayerId)
        {
            if (card.AvailableHandAbilities.Count > 0 || card.CanPlayBackFaceAsLand) { Clear(); PendingHandMenu = card; return true; }
            return TryStartHandCardPlay(state, card);
        }

        if (card.CurrentZone == Zone.Battlefield && card.ControllerId == state.ViewerPlayerId)
        {
            if (state.PriorityPlayerId != state.ViewerPlayerId) return true;
            if (card.AvailableAbilities.Count > 0) { Clear(); PendingPermanentMenu = card; return true; }
            if (!card.IsTapped && TryHandleManaClick(state.ViewerPlayerId, card, out immediateAction)) return true;
            Clear();
            return true;
        }
        if (TableTargetFilter.IsPlayableExileCard(state, card))
        {
            if (state.PriorityPlayerId != state.ViewerPlayerId) return true;
            if (card.TypeLine.Contains("Land", StringComparison.OrdinalIgnoreCase))
            {
                if (card.HasOptionalPayLifeOnEnter && TablePromptHelpers.CanAttemptLandPlay(state))
                {
                    Clear();
                    PendingShockland = card;
                    return true;
                }

                Clear();
                immediateAction = new PlayLandAction(state.ViewerPlayerId, card.InstanceId);
                return true;
            }

            if (TableSpellCastFlow.RequiresPrompt(card))
            {
                Clear();
                return SpellCast.TryStart(card);
            }

            Clear();
            immediateAction = new CastSpellAction(state.ViewerPlayerId, card.InstanceId);
            return true;
        }

        if (TableTargetFilter.IsSpellCastSource(state.ViewerPlayerId, card) && TableSpellCastFlow.RequiresPrompt(card))
        {
            Clear();
            return SpellCast.TryStart(card);
        }

        return false;
    }

    public PlayerAction? SelectManaColor(int viewerId, ManaColor color)
    {
        if (Abilities.Mana is not null) { SpellCast.Clear(); return Abilities.SelectManaColor(viewerId, color); }
        var source = PendingManaSource ?? PendingPermanentMenu;
        if (source is null) return null;
        Clear();
        return new TapPermanentForManaAction(viewerId, source.InstanceId, color);
    }

    public PlayerAction? SelectShocklandPayment(int viewerId, bool payLife)
    {
        if (PendingShockland is null) return null;
        var cardId = PendingShockland.InstanceId; Clear();
        return new PlayLandAction(viewerId, cardId, payLife);
    }

    public PlayerAction? SelectAbility(int viewerId, int abilityIndex)
    {
        if (PendingHandMenu is CardView hc) { Clear(); return Abilities.SelectHandAbility(viewerId, hc, abilityIndex); }
        if (PendingPermanentMenu is not CardView pc) return null;
        Clear();
        return Abilities.SelectPermanentAbility(viewerId, pc, abilityIndex);
    }

    public PlayerAction? SelectPlayHandCard(PlayerViewState state, bool playBackFace = false)
    {
        if (PendingHandMenu is not CardView card) return null;
        Clear();
        if (playBackFace && card.CanPlayBackFaceAsLand) return new PlayLandAction(state.ViewerPlayerId, card.InstanceId, PlayBackFace: true);
        return TryStartHandCardPlay(state, card) ? null : TableCardActionResolver.ResolveCardClick(state, card);
    }

    public PlayerAction? SelectCostCard(int viewerId, int costCardId) =>
        SpellCast.NeedsCostCard ? SpellCast.SelectCostCard(viewerId, costCardId) : Abilities.SelectCostCard(viewerId, costCardId);

    public PlayerAction? SelectExplicitTarget(int viewerId, int targetId) =>
        SpellCast.NeedsTarget ? SpellCast.SelectTarget(viewerId, targetId) : Abilities.SelectTarget(viewerId, targetId);

    private bool TryStartHandCardPlay(PlayerViewState state, CardView card)
    {
        if (card.HasOptionalPayLifeOnEnter && TablePromptHelpers.CanAttemptLandPlay(state)) { Clear(); PendingShockland = card; return true; }
        if (!TableSpellCastFlow.RequiresPrompt(card)) return false;
        Clear();
        return SpellCast.TryStart(card);
    }

    private bool TryHandleManaClick(int viewerId, CardView card, out PlayerAction? immediateAction)
    {
        immediateAction = null;
        if (card.AvailableTapManaColors.Count == 0) return false;
        if (card.AvailableTapManaColors.Count == 1) { immediateAction = new TapPermanentForManaAction(viewerId, card.InstanceId, card.AvailableTapManaColors[0]); Clear(); return true; }
        Clear(); PendingManaSource = card; return true;
    }
}
