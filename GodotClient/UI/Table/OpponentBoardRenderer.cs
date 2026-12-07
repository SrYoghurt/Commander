using System.Linq;
using GodotClient.Services;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

internal static class OpponentBoardRenderer
{
    public static void Render(OpponentBoardPanel[] panels, PlayerViewState state, DeckCatalogService catalog)
    {
        var rivals = state.Players.Where(player => player.PlayerId != state.ViewerPlayerId).ToArray();
        var highlightedIds = state.AttackerToDefender.Keys.ToHashSet();
        for (var index = 0; index < panels.Length; index++)
        {
            panels[index].Visible = index < rivals.Length;
            if (index < rivals.Length) panels[index].Bind(rivals[index], state, catalog, highlightedIds);
        }
    }
}