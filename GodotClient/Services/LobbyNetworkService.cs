using System;
using System.Collections.Generic;
using Godot;
using MtgEngine.Core.Lobby;

namespace GodotClient.Services;

/// <summary>
/// Gestiona la conexión ENetMultiplayerPeer (Host y Cliente) del Lobby multijugador.
/// </summary>
public partial class LobbyNetworkService : Node
{
    private readonly LobbyRpcChannel _rpcChannel = new() { Name = "LobbyRpcChannel" };
    private LobbyDeckSelection _pendingSelection = new("Jugador", string.Empty, [], [], 0, false);
    private bool _pendingReady;

    public event Action<IReadOnlyList<LobbyPlayerInfo>>? LobbyPlayersChanged;
    public event Action<string>? StatusMessageLogged;
    public event Action<bool>? ConnectionStateChanged;

    public bool IsSessionActive => Multiplayer.MultiplayerPeer is not null and not OfflineMultiplayerPeer;
    public bool IsHost => Multiplayer.IsServer() && IsSessionActive;
    public IReadOnlyList<LobbyPlayerInfo> CurrentPlayers => _rpcChannel.CurrentPlayers;

    public override void _Ready()
    {
        AddChild(_rpcChannel);
        _rpcChannel.SnapshotReceived += OnSnapshotReceived;
        Multiplayer.PeerConnected += OnPeerConnected;
        Multiplayer.PeerDisconnected += OnPeerDisconnected;
        Multiplayer.ConnectedToServer += OnConnectedToServer;
        Multiplayer.ConnectionFailed += OnConnectionFailed;
        Multiplayer.ServerDisconnected += OnServerDisconnected;
    }

    public override void _ExitTree()
    {
        _rpcChannel.SnapshotReceived -= OnSnapshotReceived;
        Multiplayer.PeerConnected -= OnPeerConnected;
        Multiplayer.PeerDisconnected -= OnPeerDisconnected;
        Multiplayer.ConnectedToServer -= OnConnectedToServer;
        Multiplayer.ConnectionFailed -= OnConnectionFailed;
        Multiplayer.ServerDisconnected -= OnServerDisconnected;
        Disconnect();
    }

    public Error HostRoom(string playerName, int port, LobbyDeckSelection initialSelection)
    {
        Disconnect();
        _pendingSelection = initialSelection with { PlayerName = playerName };
        var peer = new ENetMultiplayerPeer();
        var error = peer.CreateServer(port, LobbyRoomState.MaxPlayers - 1);
        if (error != Error.Ok)
        {
            return FailWith($"No se pudo abrir puerto {port}: {error}", error);
        }

        Multiplayer.MultiplayerPeer = peer;
        _rpcChannel.InitializeHost(playerName, _pendingSelection);
        EmitStatus($"Sala creada en puerto {port}. Esperando jugadores...");
        ConnectionStateChanged?.Invoke(true);
        return Error.Ok;
    }

    public Error JoinRoom(string playerName, string ip, int port, LobbyDeckSelection initialSelection)
    {
        Disconnect();
        _pendingSelection = initialSelection with { PlayerName = playerName };
        var peer = new ENetMultiplayerPeer();
        var error = peer.CreateClient(ip, port);
        if (error != Error.Ok)
        {
            return FailWith($"No se pudo conectar a {ip}:{port}: {error}", error);
        }

        Multiplayer.MultiplayerPeer = peer;
        EmitStatus($"Conectando a {ip}:{port}...");
        return Error.Ok;
    }

    public void Disconnect()
    {
        if (Multiplayer.MultiplayerPeer is not null)
        {
            Multiplayer.MultiplayerPeer.Close();
            Multiplayer.MultiplayerPeer = null;
        }

        _rpcChannel.Clear();
        _pendingReady = false;
        LobbyPlayersChanged?.Invoke([]);
        ConnectionStateChanged?.Invoke(false);
    }

    public void SendDeckSelection(LobbyDeckSelection selection)
    {
        _pendingSelection = selection;
        if (IsSessionActive)
        {
            _rpcChannel.SendSelection(selection);
        }
    }

    public void SetReady(bool isReady)
    {
        _pendingReady = isReady;
        if (IsSessionActive)
        {
            _rpcChannel.SendReady(isReady);
        }
    }

    private void OnPeerConnected(long peerId)
    {
        if (!Multiplayer.IsServer()) return;
        if (!_rpcChannel.TryAcceptPeer(peerId))
        {
            EmitStatus($"Sala llena: peer {peerId} rechazado.");
            Multiplayer.MultiplayerPeer?.DisconnectPeer((int)peerId);
            return;
        }
        EmitStatus($"Jugador conectado (Peer {peerId}).");
        _rpcChannel.BroadcastSnapshot();
    }

    private void OnPeerDisconnected(long peerId)
    {
        if (Multiplayer.IsServer() && _rpcChannel.RemovePeer(peerId))
        {
            EmitStatus($"Jugador desconectado (Peer {peerId}).");
            _rpcChannel.BroadcastSnapshot();
        }
    }

    private void OnConnectedToServer()
    {
        EmitStatus("Conectado al Host. Sincronizando mazo...");
        ConnectionStateChanged?.Invoke(true);
        SendDeckSelection(_pendingSelection);
        if (_pendingReady) SetReady(true);
    }

    private void OnConnectionFailed() { EmitStatus("Error: no se pudo alcanzar al Host."); Disconnect(); }
    private void OnServerDisconnected() { EmitStatus("El Host cerró la sala."); Disconnect(); }
    private void OnSnapshotReceived(IReadOnlyList<LobbyPlayerInfo> players) => LobbyPlayersChanged?.Invoke(players);
    private Error FailWith(string message, Error error) { EmitStatus(message); return error; }
    private void EmitStatus(string message) { GD.Print($"[LobbyNet] {message}"); StatusMessageLogged?.Invoke(message); }
}
