using System;
using System.Collections.Generic;
using System.Linq;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Lobby;

namespace GodotClient.Services;

/// <summary>
/// Prepara las 4 entradas de asiento y mazo para iniciar una partida 4P o de prueba local.
/// </summary>
public static class MatchLaunchBuilder
{
    public static IReadOnlyList<(long PeerId, string PlayerName, DeckList Deck)> BuildSeatSetups(
        IReadOnlyList<LobbyPlayerInfo> lobbyPlayers,
        DeckCatalogService catalogService,
        bool fillEmptySeatsForSoloTest,
        int targetPlayerCount = LobbyRoomState.MaxPlayers)
    {
        ArgumentNullException.ThrowIfNull(lobbyPlayers);
        ArgumentNullException.ThrowIfNull(catalogService);

        var clampedTarget = Math.Clamp(targetPlayerCount, LobbyRoomState.MinPlayers, LobbyRoomState.MaxPlayers);
        var setups = new List<(long PeerId, string PlayerName, DeckList Deck)>(clampedTarget);
        foreach (var player in lobbyPlayers.OrderBy(p => p.SeatIndex))
        {
            setups.Add((player.PeerId, player.PlayerName, catalogService.ParseDeckFile(player.DeckName)));
        }

        if (!fillEmptySeatsForSoloTest)
        {
            return setups;
        }

        var availableDecks = catalogService.GetAvailableDeckFiles();
        for (var seat = setups.Count; seat < clampedTarget; seat++)
        {
            var deckFile = availableDecks[seat % availableDecks.Count];
            setups.Add((-seat - 1, $"Bot {seat + 1}", catalogService.ParseDeckFile(deckFile)));
        }

        return setups;
    }

    public static IReadOnlyList<LobbyPlayerInfo> EnsureHostPlayerList(
        bool isHost,
        IReadOnlyList<LobbyPlayerInfo> currentPlayers,
        LobbyDeckSelection localSelection)
    {
        if (isHost && currentPlayers.Count > 0)
        {
            return currentPlayers;
        }

        return
        [
            new LobbyPlayerInfo
            {
                PeerId = 1,
                SeatIndex = 0,
                PlayerName = localSelection.PlayerName,
                DeckName = localSelection.DeckName,
                IsHost = true,
                CardsReady = localSelection.CardsReady,
                IsReadyToPlay = true
            }
        ];
    }
}
