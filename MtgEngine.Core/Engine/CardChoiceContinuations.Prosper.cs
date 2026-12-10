using MtgEngine.Core.Effects;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

public static partial class CardChoiceContinuations
{
    public const string PartyThrasherImpulse = "party_thrasher_impulse";

    public static CardChoiceContinuation PartyThrasherImpulseFor(int controllerId) =>
        new(PartyThrasherImpulse, controllerId, []);

    private static bool TryRunProsperContinuation(CardChoiceContinuationContext context)
    {
        if (context.Continuation.Key != PartyThrasherImpulse) return false;
        if (context.ChosenCardIds.Count == 0) return true;

        var exiledIds = PermanentLifecycleHelper.ExileTopPlayable(
            context.State, context.ControllerId, 2, ExilePlayExpiry.EndOfCurrentTurn, context.Events,
            permissionFilter: _ => false);
        if (exiledIds.Count == 0) return true;

        CardChoiceManager.Queue(
            context.State, context.ControllerId, "Party Thrasher",
            "Elige 1 carta exiliada para poder jugarla este turno",
            Zone.Exile, CardChoiceScope.Own,
            new CardChoiceFilter(IncludeCardIds: exiledIds, OnlyIncludedIds: true),
            CardChoiceOperation.GrantExilePlayPermission, 1, 1, context.Events,
            grantedExilePlayPermission: new PlayFromExilePermission(
                context.ControllerId, ExilePlayExpiry.EndOfCurrentTurn, context.State.TurnNumber));
        return true;
    }
}
