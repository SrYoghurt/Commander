using System;
using System.Collections.Generic;
using Godot;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.Networking;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

/// <summary>
/// Canal RPC autoritativo de partida: envía PlayerAction al Host y entrega PlayerViewState + GameEvent filtrados.
/// </summary>
public partial class MatchRpcChannel : Node
{
    private readonly MatchHostCoordinator _hostCoordinator = new();

    public event Action<PlayerViewState, IReadOnlyList<GameEvent>>? MatchStateReceived;
    public event Action<string>? ActionRejected;

    public bool HasBotSeats => _hostCoordinator.HasBotSeats;

    public void StartHostedMatch(
        IReadOnlyList<(long PeerId, string PlayerName, DeckList Deck)> seatSetups,
        CardCatalog catalog)
    {
        var result = _hostCoordinator.StartMatch(seatSetups, catalog, enableMulligan: true);
        DispatchHostResult(senderPeerId: 1, result);
    }

    public void StartHostedRigMatch(
        string rigId,
        IReadOnlyList<(long PeerId, string PlayerName)> seats,
        CardCatalog catalog)
    {
        var result = _hostCoordinator.StartRigMatch(rigId, seats, catalog);
        DispatchHostResult(senderPeerId: 1, result);
    }

    public void SendPlayerAction(PlayerAction action)
    {
        ArgumentNullException.ThrowIfNull(action);
        var json = MatchJsonSerializer.SerializeAction(action);

        if (Multiplayer.MultiplayerPeer is null || Multiplayer.IsServer())
        {
            var result = _hostCoordinator.ProcessPeerAction(1, json);
            DispatchHostResult(senderPeerId: 1, result);
            return;
        }

        RpcId(1, MethodName.SubmitPlayerActionRpc, json);
    }

    public void RequestUndo()
    {
        if (Multiplayer.MultiplayerPeer is null || Multiplayer.IsServer())
        {
            var result = _hostCoordinator.UndoLastAction(1);
            DispatchHostResult(senderPeerId: 1, result);
        }
    }

    public void PassBotPriorities()
    {
        if (Multiplayer.MultiplayerPeer is null || Multiplayer.IsServer())
        {
            var result = _hostCoordinator.AdvanceBotPriority(1);
            DispatchHostResult(senderPeerId: 1, result);
        }
    }

    public void RequestRestartMatch()
    {
        if (Multiplayer.MultiplayerPeer is null || Multiplayer.IsServer())
        {
            var result = _hostCoordinator.RestartMatch(1);
            DispatchHostResult(senderPeerId: 1, result);
        }
    }

    public void LeaveMatch() => _hostCoordinator.EndSession();

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = false, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void SubmitPlayerActionRpc(string actionJson)
    {
        if (!Multiplayer.IsServer())
        {
            return;
        }

        var senderId = Multiplayer.GetRemoteSenderId();
        var result = _hostCoordinator.ProcessPeerAction(senderId, actionJson);
        DispatchHostResult(senderId, result);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = false, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ReceiveMatchStateRpc(string viewJson, string eventsJson)
    {
        var view = MatchJsonSerializer.DeserializeViewState(viewJson);
        if (view is null)
        {
            return;
        }

        var events = MatchJsonSerializer.DeserializeEvents(eventsJson);
        MatchStateReceived?.Invoke(view, events);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = false, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ReceiveActionRejectedRpc(string reason)
    {
        ActionRejected?.Invoke(reason);
    }

    private void DispatchHostResult(long senderPeerId, HostDispatchResult result)
    {
        if (!result.IsSuccess)
        {
            var reason = result.ErrorReason ?? "Acción rechazada.";
            if (senderPeerId == 1 || Multiplayer.MultiplayerPeer is null)
            {
                ActionRejected?.Invoke(reason);
                return;
            }

            RpcId(senderPeerId, MethodName.ReceiveActionRejectedRpc, reason);
            return;
        }

        foreach (var (peerId, (viewJson, eventsJson)) in result.PeerPayloads)
        {
            if (peerId == 1)
            {
                ReceiveMatchStateRpc(viewJson, eventsJson);
                continue;
            }

            if (peerId > 0)
            {
                RpcId(peerId, MethodName.ReceiveMatchStateRpc, viewJson, eventsJson);
            }
        }
    }
}
