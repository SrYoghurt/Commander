using System.Collections.Generic;
using MtgEngine.Core.Lobby;

namespace GodotClient.Services;

/// <summary>
/// Coordina las mutaciones autoritativas de la sala en el Host y genera snapshots JSON.
/// </summary>
public sealed class LobbyHostSession
{
    private readonly LobbyRoomState _roomState = new();

    public IReadOnlyList<LobbyPlayerInfo> OrderedPlayers => _roomState.GetOrderedPlayers();

    public void InitializeHost(string playerName, LobbyDeckSelection selection)
    {
        _roomState.Clear();
        _roomState.TryAddPlayer(1, playerName, isHost: true);
        _roomState.TryUpdateSelection(1, selection);
    }

    public bool TryAcceptPeer(long peerId)
    {
        return _roomState.TryAddPlayer(peerId, $"Jugador {peerId}", isHost: false);
    }

    public bool RemovePeer(long peerId)
    {
        return _roomState.RemovePlayer(peerId);
    }

    public bool UpdateSelection(long peerId, string selectionJson)
    {
        var selection = LobbyJsonSerializer.DeserializeSelection(selectionJson);
        return selection is not null && _roomState.TryUpdateSelection(peerId, selection);
    }

    public bool SetReady(long peerId, bool isReady)
    {
        return _roomState.TrySetReady(peerId, isReady);
    }

    public string BuildSnapshotJson()
    {
        return LobbyJsonSerializer.SerializePlayers(_roomState.GetOrderedPlayers());
    }

    public void Clear()
    {
        _roomState.Clear();
    }
}
