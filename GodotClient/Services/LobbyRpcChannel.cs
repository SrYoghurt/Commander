using System;
using System.Collections.Generic;
using Godot;
using MtgEngine.Core.Lobby;

namespace GodotClient.Services;

/// <summary>
/// Canal RPC dedicado del Lobby para enviar selecciones al Host y recibir snapshots de sala.
/// </summary>
public partial class LobbyRpcChannel : Node
{
    private readonly LobbyHostSession _hostSession = new();

    public event Action<IReadOnlyList<LobbyPlayerInfo>>? SnapshotReceived;

    public IReadOnlyList<LobbyPlayerInfo> CurrentPlayers => _hostSession.OrderedPlayers;

    public void InitializeHost(string playerName, LobbyDeckSelection selection)
    {
        _hostSession.InitializeHost(playerName, selection);
        BroadcastSnapshot();
    }

    public bool TryAcceptPeer(long peerId) => _hostSession.TryAcceptPeer(peerId);
    public bool RemovePeer(long peerId) => _hostSession.RemovePeer(peerId);
    public void Clear() => _hostSession.Clear();

    public void BroadcastSnapshot()
    {
        SnapshotReceived?.Invoke(_hostSession.OrderedPlayers);
        Rpc(MethodName.ReceiveLobbySnapshotRpc, _hostSession.BuildSnapshotJson());
    }

    public void SendSelection(LobbyDeckSelection selection)
    {
        var json = LobbyJsonSerializer.SerializeSelection(selection);
        if (Multiplayer.IsServer())
        {
            _hostSession.UpdateSelection(1, json);
            BroadcastSnapshot();
            return;
        }

        RpcId(1, MethodName.SubmitSelectionRpc, json);
    }

    public void SendReady(bool isReady)
    {
        if (Multiplayer.IsServer())
        {
            _hostSession.SetReady(1, isReady);
            BroadcastSnapshot();
            return;
        }

        RpcId(1, MethodName.SetReadyRpc, isReady);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = false, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void SubmitSelectionRpc(string selectionJson)
    {
        if (Multiplayer.IsServer() && _hostSession.UpdateSelection(Multiplayer.GetRemoteSenderId(), selectionJson))
        {
            BroadcastSnapshot();
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = false, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void SetReadyRpc(bool isReady)
    {
        if (Multiplayer.IsServer() && _hostSession.SetReady(Multiplayer.GetRemoteSenderId(), isReady))
        {
            BroadcastSnapshot();
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = false, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ReceiveLobbySnapshotRpc(string playersJson)
    {
        SnapshotReceived?.Invoke(LobbyJsonSerializer.DeserializePlayers(playersJson));
    }
}
