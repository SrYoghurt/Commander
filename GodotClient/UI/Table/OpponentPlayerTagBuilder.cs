using GodotClient.Services;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

internal static class OpponentPlayerTagBuilder
{
    public static string Build(PlayerPublicView player, PlayerViewState state)
    {
        if (state.IsInMulliganPhase)
        {
            return player.HasKeptOpeningHand
                ? $" [MANO OK{(player.MulligansTaken > 0 ? $" M{player.MulligansTaken}" : "")}]"
                : $" [MULLIGAN{(player.MulligansTaken > 0 ? $" #{player.MulligansTaken}" : "")}]";
        }

        var active = state.ActivePlayerId == player.PlayerId ? " [ACT]" : string.Empty;
        var prio = state.PriorityPlayerId == player.PlayerId ? " [PRIO]" : string.Empty;
        return $"{active}{prio}";
    }
}