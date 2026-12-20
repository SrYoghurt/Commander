using System.Linq;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

public static class TableActionPromptCardPlayExtensions
{
    public static PlayerAction? SelectPlayHandCard(
        this TableActionPromptState prompt,
        PlayerViewState state,
        bool playBackFace = false)
    {
        if (prompt.PendingHandMenu is not CardView card) return null;
        prompt.Clear();
        if (playBackFace && card.CanPlayBackFaceAsLand)
            return new PlayLandAction(state.ViewerPlayerId, card.InstanceId, PlayBackFace: true);
        return TableActionPromptCardClickExtensions.TryStartHandCardPlay(prompt, state, card)
            ? null
            : TableCardActionResolver.ResolveCardClick(state, card);
    }

    public static PlayerAction? SelectPlayGraveyardLand(this TableActionPromptState prompt, int viewerId)
    {
        if (prompt.PendingGraveyardMenu is not { } card) return null;
        prompt.Clear();
        return new PlayLandAction(viewerId, card.InstanceId);
    }

    public static PlayerAction? SelectPlayExileCard(this TableActionPromptState prompt, int viewerId)
    {
        if (prompt.PendingExileMenu is not { } card) return null;
        prompt.Clear();
        if (card.HasOptionalPayLifeOnEnter)
        {
            prompt.CardPromptAnchor = card;
            prompt.PendingShockland = card;
            return null;
        }
        return new PlayLandAction(viewerId, card.InstanceId);
    }

    public static PlayerAction? SelectPlayExileBackFaceAsLand(this TableActionPromptState prompt, int viewerId)
    {
        if (prompt.PendingExileMenu is not { CanPlayBackFaceAsLand: true } card) return null;
        prompt.Clear();
        return new PlayLandAction(viewerId, card.InstanceId, PlayBackFace: true);
    }

    public static PlayerAction? SelectHandCastOption(
        this TableActionPromptState prompt,
        PlayerViewState state,
        CastOptionKind castOption)
    {
        if (prompt.PendingHandMenu is not { } card) return null;
        prompt.Clear();
        return StartCastOption(prompt, state.ViewerPlayerId, card, castOption);
    }

    public static PlayerAction? SelectExileCastCard(
        this TableActionPromptState prompt,
        int viewerId,
        CastOptionKind castOption)
    {
        if (prompt.PendingExileMenu is not { } card
            || castOption == CastOptionKind.Alternative && card.AlternativeCost is null) return null;
        prompt.Clear();
        return StartCastOption(prompt, viewerId, card, castOption);
    }

    public static PlayerAction? SelectCastGraveyardCard(
        this TableActionPromptState prompt,
        int viewerId,
        CastOptionKind castOption)
    {
        if (prompt.PendingGraveyardMenu is not { } card
            || !card.GraveyardCastPermissions.Any(permission => permission.CastOption == castOption)) return null;
        prompt.Clear();
        return StartCastOption(prompt, viewerId, card, castOption);
    }

    private static PlayerAction? StartCastOption(
        TableActionPromptState prompt,
        int viewerId,
        CardView card,
        CastOptionKind castOption)
    {
        if (!prompt.SpellCast.TryStart(card, castOption))
            return new CastSpellAction(viewerId, card.InstanceId, CastOption: castOption, AutoTap: GameSettingsService.Current.AutoTapEnabled);

        prompt.CardPromptAnchor = card;
        return castOption == CastOptionKind.Normal && prompt.SpellCast.NeedsCastOption
            ? prompt.SpellCast.SelectCastOption(viewerId, CastOptionKind.Normal)
            : null;
    }
}