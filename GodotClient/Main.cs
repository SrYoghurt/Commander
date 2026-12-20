using System;
using System.Collections.Generic;
using Godot;
using GodotClient.Services;
using GodotClient.UI.Common;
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
    private readonly MatchSessionTracker _sessionTracker = new();
    private LobbyView _lobbyView = null!;
    private TableView _tableView = null!;
    private MatchRpcChannel _matchChannel = null!;
    private GameOptionsDialog _optionsDialog = null!;
    private MatchStatsDialog _statsDialog = null!;

    public override void _Ready()
    {
        CallDeferred(MethodName.ApplyInitialSettings);
        _lobbyView = GetNode<LobbyView>("LobbyView");
        _tableView = GetNode<TableView>("TableView");
        _matchChannel = GetNode<MatchRpcChannel>("MatchRpcChannel");
        _optionsDialog = GetNode<GameOptionsDialog>("GameOptionsDialog");
        _statsDialog = GetNode<MatchStatsDialog>("MatchStatsDialog");
        _tableView.BindChannel(_matchChannel, _lobbyView.CatalogService);

        _lobbyView.StartMatchRequested += OnStartMatchRequested;
        _lobbyView.StartRigRequested += OnStartRigRequested;
        _lobbyView.StatsRequested += OnStatsRequested;
        _lobbyView.OptionsRequested += OnOptionsRequested;
        _tableView.ExitMatchRequested += OnExitMatchRequested;
        _tableView.OptionsRequested += OnOptionsRequested;
        _matchChannel.MatchStateReceived += OnMatchStateReceived;
        _matchChannel.ActionRejected += OnActionRejected;
    }

    private void ApplyInitialSettings() => GameSettingsService.LoadAndApply(GetWindow());

    public override void _ExitTree()
    {
        _lobbyView.StartMatchRequested -= OnStartMatchRequested;
        _lobbyView.StartRigRequested -= OnStartRigRequested;
        _lobbyView.StatsRequested -= OnStatsRequested;
        _lobbyView.OptionsRequested -= OnOptionsRequested;
        _tableView.ExitMatchRequested -= OnExitMatchRequested;
        _tableView.OptionsRequested -= OnOptionsRequested;
        _matchChannel.MatchStateReceived -= OnMatchStateReceived;
        _matchChannel.ActionRejected -= OnActionRejected;
    }

    private void OnStatsRequested() => _statsDialog.Open();
    private void OnOptionsRequested() => _optionsDialog.Open();

    private void OnStartMatchRequested(
        bool fillSoloSeats,
        int targetPlayerCount,
        IReadOnlyList<LobbyPlayerInfo> players,
        DeckCatalogService catalogService)
    {
        var setups = MatchLaunchBuilder.BuildSeatSetups(players, catalogService, fillSoloSeats, targetPlayerCount);
        _sessionTracker.StartMatch(DateTimeOffset.UtcNow, wasBotMatch: fillSoloSeats);
        _matchChannel.StartHostedMatch(setups, catalogService.Catalog);
    }

    private void OnStartRigRequested(
        string rigId,
        IReadOnlyList<LobbyPlayerInfo> players,
        DeckCatalogService catalogService)
    {
        var seats = new List<(long PeerId, string PlayerName)>();
        foreach (var player in players) seats.Add((player.PeerId, player.PlayerName));
        _sessionTracker.StartMatch(DateTimeOffset.UtcNow, wasBotMatch: true, ignoreRecording: true);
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
        RecordMatchCompletionIfNeeded(viewState, events);
    }

    private void RecordMatchCompletionIfNeeded(PlayerViewState viewState, IReadOnlyList<GameEvent> events)
    {
        var record = _sessionTracker.ObserveState(viewState, events, DateTimeOffset.UtcNow);
        if (record is null) return;

        MatchStatisticsService.AppendRecord(MatchStatisticsService.GetDefaultPath(), record);
        var duration = MatchStatisticsService.FormatDuration(record.DurationSeconds);
        var message = record.IsDraw
            ? $"Partida registrada en estadísticas: Empate ({duration})."
            : $"Partida registrada en estadísticas: ganó {record.WinnerName} ({record.WinnerCommander}) en {duration}.";
        _tableView.AppendSystemMessage(message);
    }

    private void OnActionRejected(string reason) =>
        _tableView.AppendSystemMessage($"Acción rechazada: {reason}");

    private void OnExitMatchRequested()
    {
        _sessionTracker.Reset();
        _matchChannel.LeaveMatch();
        _tableView.Visible = false;
        _lobbyView.Visible = true;
        _lobbyView.ReturnFromMatch();
    }
}
