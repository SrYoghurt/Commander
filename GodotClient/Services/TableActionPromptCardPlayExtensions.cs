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

    public static PlayerAction? SelectCastGraveyardCard(
        this TableActionPromptState prompt,
        int viewerId,
        CastOptionKind castOption)
    {
        if (prompt.PendingGraveyardMenu is not { } card
            || !card.GraveyardCastPermissions.Any(permission => permission.CastOption == castOption)) return null;
        prompt.Clear();
        if (prompt.SpellCast.TryStart(card, castOption)) return null;
        return new CastSpellAction(viewerId, card.InstanceId, CastOption: castOption);
    }
}