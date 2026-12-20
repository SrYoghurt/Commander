using System.Collections.Generic;
using System.Linq;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

internal sealed class MatchCommanderCache
{
    private readonly Dictionary<int, string> _commandersByPlayerId = new();

    public void Clear() => _commandersByPlayerId.Clear();

    public void Update(PlayerViewState viewState)
    {
        var visibleCards = IndexVisibleCards(viewState);
        foreach (var player in viewState.Players)
        {
            if (player.CommanderIds.Count == 0) continue;
            var names = player.CommanderIds
                .Select(id => visibleCards.TryGetValue(id, out var name) ? name : null)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .ToArray();

            if (names.Length > 0) _commandersByPlayerId[player.PlayerId] = string.Join(" // ", names!);
        }
    }

    public string GetName(int playerId) =>
        _commandersByPlayerId.TryGetValue(playerId, out var name) ? name : "Sin comandante";

    private static Dictionary<int, string> IndexVisibleCards(PlayerViewState viewState)
    {
        var map = new Dictionary<int, string>();
        AddCards(map, viewState.Battlefield);
        AddCards(map, viewState.ViewerHand);
        foreach (var player in viewState.Players)
        {
            AddCards(map, player.CommandZone);
            AddCards(map, player.Graveyard);
            AddCards(map, player.Exile);
        }
        return map;
    }

    private static void AddCards(Dictionary<int, string> map, IReadOnlyList<CardView> cards)
    {
        foreach (var card in cards) map[card.InstanceId] = card.Name;
    }
}