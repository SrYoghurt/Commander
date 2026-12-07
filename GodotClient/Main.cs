using System.Collections.Generic;
using Godot;
using GodotClient.Services;
using GodotClient.UI.Lobby;
using GodotClient.UI.Table;
using MtgEngine.Core.Events;
using MtgEngine.Core.Lobby;
using MtgEngine.Core.Views;

namespace GodotClient;

/// <summary>
/// Nodo raíz de la aplicación cliente que coordina la transición entre Lobby y Mesa de juego.
/// </summary>
public partial class Main : Node
{
    private LobbyView _lobbyView = null!;
    private TableView _tableView = null!;
    private MatchRpcChannel _matchChannel = null!;

    public override void _Ready()
    {
        CallDeferred(MethodName.ApplyInitialWindowBounds);
        _lobbyView = GetNode<LobbyView>("LobbyView");
        _tableView = GetNode<TableView>("TableView");
        _matchChannel = GetNode<MatchRpcChannel>("MatchRpcChannel");
        _tableView.BindChannel(_matchChannel, _lobbyView.CatalogService);

        _lobbyView.StartMatchRequested += OnStartMatchRequested;
        _lobbyView.StartRigRequested += OnStartRigRequested;
        _tableView.ExitMatchRequested += OnExitMatchRequested;
        _matchChannel.MatchStateReceived += OnMatchStateReceived;
        _matchChannel.ActionRejected += OnActionRejected;
    }

    private void ApplyInitialWindowBounds() => WindowBoundsGuard.ApplyToWindow(GetWindow());

    public override void _ExitTree()
    {
        _lobbyView.StartMatchRequested -= OnStartMatchRequested;
        _lobbyView.StartRigRequested -= OnStartRigRequested;
        _tableView.ExitMatchRequested -= OnExitMatchRequested;
        _matchChannel.MatchStateReceived -= OnMatchStateReceived;
        _matchChannel.ActionRejected -= OnActionRejected;
    }

    private void OnStartMatchRequested(
        bool fillSoloSeats,
        int targetPlayerCount,
        IReadOnlyList<LobbyPlayerInfo> players,
        DeckCatalogService catalogService)
    {
        var setups = MatchLaunchBuilder.BuildSeatSetups(players, catalogService, fillSoloSeats, targetPlayerCount);
        _matchChannel.StartHostedMatch(setups, catalogService.Catalog);
    }

    private void OnStartRigRequested(
        string rigId,
        IReadOnlyList<LobbyPlayerInfo> players,
        DeckCatalogService catalogService)
    {
        var seats = new List<(long PeerId, string PlayerName)>();
        foreach (var player in players) seats.Add((player.PeerId, player.PlayerName));
        _matchChannel.StartHostedRigMatch(rigId, seats, catalogService.Catalog);
    }

    private void OnMatchStateReceived(PlayerViewState viewState, IReadOnlyList<GameEvent> events)
    {
        if (_lobbyView.Visible)
        {
            _lobbyView.Visible = false;
            _tableView.Visible = true;
        }

        _tableView.ApplyState(viewState, events);
    }

    private void OnActionRejected(string reason)
    {
        _tableView.AppendSystemMessage($"Acción rechazada: {reason}");
    }

    private void OnExitMatchRequested()
    {
        _matchChannel.LeaveMatch();
        _tableView.Visible = false;
        _lobbyView.Visible = true;
        _lobbyView.ReturnFromMatch();
    }
}
