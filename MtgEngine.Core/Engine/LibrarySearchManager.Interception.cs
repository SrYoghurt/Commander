using MtgEngine.Core.Cards;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

public sealed partial class LibrarySearchManager
{
    private static int? FindOppositionAgentController(GameState state, int searchingPlayerId, LibrarySearchFilterKind filterKind)
    {
        if (LibrarySearchFilterEvaluator.IsTopNLookFilter(filterKind)) return null;
        foreach (var id in state.Battlefield)
        {
            var perm = state.GetCard(id);
            if (perm.ControllerId != searchingPlayerId
                && !state.GetPlayer(perm.ControllerId).HasLost
                && CardFaceHelper.GetName(perm).Equals("Opposition Agent", StringComparison.OrdinalIgnoreCase))
            {
                return perm.ControllerId;
            }
        }

        return null;
    }
}