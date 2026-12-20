using System;
using System.Collections.Generic;
using System.Linq;
using MtgEngine.Core.Events;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

/// <summary>
/// Rastrea la sesión de partida en curso para detectar el final una sola vez y construir el <see cref="MatchRecord"/>.
/// </summary>
public sealed class MatchSessionTracker
{
    private readonly MatchCommanderCache _commanderCache = new();
    private DateTimeOffset? _startedAtUtc;
    private bool _wasBotMatch;
    private bool _ignoreRecording;
    private bool _recordedCurrentMatch;

    public void StartMatch(DateTimeOffset startedAtUtc, bool wasBotMatch, bool ignoreRecording = false)
    {
        _startedAtUtc = startedAtUtc;
        _wasBotMatch = wasBotMatch;
        _ignoreRecording = ignoreRecording;
        _recordedCurrentMatch = false;
        _commanderCache.Clear();
    }

    public void Reset()
    {
        _startedAtUtc = null;
        _wasBotMatch = false;
        _ignoreRecording = false;
        _recordedCurrentMatch = false;
        _commanderCache.Clear();
    }

    public MatchRecord? ObserveState(
        PlayerViewState viewState,
        IReadOnlyList<GameEvent> events,
        DateTimeOffset nowUtc)
    {
        if (_ignoreRecording) return null;

        if (ShouldResetForRestart(viewState, events))
        {
            _startedAtUtc = nowUtc;
            _recordedCurrentMatch = false;
            _commanderCache.Clear();
        }

        _startedAtUtc ??= nowUtc;
        _commanderCache.Update(viewState);

        if (_recordedCurrentMatch || viewState.Players.Count < 2) return null;

        var alivePlayers = viewState.Players.Where(p => !p.HasLost).ToList();
        if (alivePlayers.Count > 1) return null;

        _recordedCurrentMatch = true;
        return BuildRecord(viewState, alivePlayers, nowUtc);
    }

    private bool ShouldResetForRestart(PlayerViewState viewState, IReadOnlyList<GameEvent> events)
    {
        if (events.Any(e => e is MulliganPhaseStartedEvent)) return true;
        return _recordedCurrentMatch && viewState.Players.Count >= 2 && viewState.Players.All(p => !p.HasLost);
    }


    private MatchRecord BuildRecord(
        PlayerViewState viewState,
        IReadOnlyList<PlayerPublicView> alivePlayers,
        DateTimeOffset nowUtc)
    {
        var durationSeconds = Math.Max(0, (int)Math.Round((nowUtc - (_startedAtUtc ?? nowUtc)).TotalSeconds));
        var localPlayer = viewState.Players.FirstOrDefault(p => p.PlayerId == viewState.ViewerPlayerId);
        var localName = localPlayer?.Name ?? "Jugador";
        var localCommander = _commanderCache.GetName(viewState.ViewerPlayerId);

        if (alivePlayers.Count == 0)
        {
            return new MatchRecord
            {
                PlayedAtUtc = nowUtc,
                WinnerName = "Empate",
                WinnerCommander = "—",
                LocalPlayerName = localName,
                LocalCommander = localCommander,
                LocalPlayerWon = false,
                PlayerCount = viewState.Players.Count,
                TurnCount = viewState.TurnNumber,
                DurationSeconds = durationSeconds,
                IsDraw = true,
                WasBotMatch = _wasBotMatch
            };
        }

        var winner = alivePlayers[0];
        return new MatchRecord
        {
            PlayedAtUtc = nowUtc,
            WinnerName = winner.Name,
            WinnerCommander = _commanderCache.GetName(winner.PlayerId),
            LocalPlayerName = localName,
            LocalCommander = localCommander,
            LocalPlayerWon = winner.PlayerId == viewState.ViewerPlayerId,
            PlayerCount = viewState.Players.Count,
            TurnCount = viewState.TurnNumber,
            DurationSeconds = durationSeconds,
            IsDraw = false,
            WasBotMatch = _wasBotMatch
        };
    }

}
