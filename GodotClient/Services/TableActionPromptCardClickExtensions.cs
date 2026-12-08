using System;
using MtgEngine.Core.Actions;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

public static class TableActionPromptCardClickExtensions
{
    public static bool TryResolveCardClick(
        this TableActionPromptState prompt,
        PlayerViewState state,
        CardView card,
        out PlayerAction? immediateAction)
    {
        immediateAction = TablePromptHelpers.ResolveTargetClick(prompt, state, card);
        if (immediateAction is not null || prompt.IsWaitingForCardTarget || prompt.SpellCast.NeedsCostCard
            || prompt.Abilities.Discard?.ChosenCardIds.Count > 0) return true;

        if (card.CurrentZone == Zone.Hand && card.OwnerId == state.ViewerPlayerId)
        {
            if (card.AvailableHandAbilities.Count > 0 || card.CanPlayBackFaceAsLand)
            {
                prompt.Clear();
                prompt.PendingHandMenu = card;
                return true;
            }
            return TryStartHandCardPlay(prompt, state, card);
        }

        if (card.CurrentZone == Zone.Battlefield && card.ControllerId == state.ViewerPlayerId)
        {
            if (state.PriorityPlayerId != state.ViewerPlayerId) return true;
            if (card.AvailableAbilities.Count > 0)
            {
                prompt.Clear();
                prompt.PendingPermanentMenu = card;
                return true;
            }
            if (!card.IsTapped && TryHandleManaClick(prompt, state.ViewerPlayerId, card, out immediateAction)) return true;
            prompt.Clear();
            return true;
        }

        if (card.CurrentZone == Zone.Graveyard && card.OwnerId == state.ViewerPlayerId)
        {
            if (state.PriorityPlayerId != state.ViewerPlayerId) return true;
            if (card.GraveyardLandPlayPermissionSources.Count > 0 || card.GraveyardCastPermissions.Count > 0)
            {
                prompt.Clear();
                prompt.PendingGraveyardMenu = card;
                return true;
            }
        }

        if (TableTargetFilter.IsPlayableExileCard(state, card))
        {
            if (state.PriorityPlayerId != state.ViewerPlayerId) return true;
            if (card.TypeLine.Contains("Land", StringComparison.OrdinalIgnoreCase))
            {
                if (card.HasOptionalPayLifeOnEnter && TablePromptHelpers.CanAttemptLandPlay(state))
                {
                    prompt.Clear();
                    prompt.PendingShockland = card;
                    return true;
                }

                prompt.Clear();
                immediateAction = new PlayLandAction(state.ViewerPlayerId, card.InstanceId);
                return true;
            }

            if (TableSpellCastFlow.RequiresPrompt(card))
            {
                prompt.Clear();
                return prompt.SpellCast.TryStart(card);
            }

            prompt.Clear();
            immediateAction = new CastSpellAction(state.ViewerPlayerId, card.InstanceId);
            return true;
        }

        if (TableTargetFilter.IsSpellCastSource(state.ViewerPlayerId, card) && TableSpellCastFlow.RequiresPrompt(card))
        {
            prompt.Clear();
            return prompt.SpellCast.TryStart(card);
        }

        return false;
    }

    internal static bool TryStartHandCardPlay(TableActionPromptState prompt, PlayerViewState state, CardView card)
    {
        if (card.HasOptionalPayLifeOnEnter && TablePromptHelpers.CanAttemptLandPlay(state))
        {
            prompt.Clear();
            prompt.PendingShockland = card;
            return true;
        }
        if (!TableSpellCastFlow.RequiresPrompt(card)) return false;
        prompt.Clear();
        return prompt.SpellCast.TryStart(card);
    }

    private static bool TryHandleManaClick(
        TableActionPromptState prompt,
        int viewerId,
        CardView card,
        out PlayerAction? immediateAction)
    {
        immediateAction = null;
        if (card.AvailableTapManaColors.Count == 0) return false;
        if (card.AvailableTapManaColors.Count == 1)
        {
            immediateAction = new TapPermanentForManaAction(viewerId, card.InstanceId, card.AvailableTapManaColors[0]);
            prompt.Clear();
            return true;
        }

        prompt.Clear();
        prompt.PendingManaSource = card;
        return true;
    }
}