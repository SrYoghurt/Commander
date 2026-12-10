using System.Collections.Generic;
using System.Linq;
using MtgEngine.Core.Lobby;

namespace GodotClient.Services;

public static class LobbyStartRequirementBuilder
{
    public static string Build(bool sessionActive, bool isHost, IReadOnlyList<LobbyPlayerInfo> players)
    {
        if (!sessionActive) return "Crea o únete a una sala para iniciar.";
        if (!isHost) return "Solo el anfitrión puede iniciar la partida.";
        if (players.Count < LobbyRoomState.MinPlayers) return "Se necesitan al menos 2 jugadores.";

        var incompatible = players.FirstOrDefault(player => !player.IsVersionCompatible);
        if (incompatible is not null) return $"Versión incompatible: {incompatible.PlayerName}.";

        var invalidDeck = players.FirstOrDefault(player => !player.CardsReady);
        if (invalidDeck is not null) return $"Mazo no válido: {invalidDeck.PlayerName}.";

        var notReady = players.FirstOrDefault(player => !player.IsReadyToPlay);
        return notReady is null ? string.Empty : $"Esperando a {notReady.PlayerName}.";
    }
}