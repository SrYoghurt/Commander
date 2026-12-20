using System;
using System.Collections.Generic;
using System.IO;
using GodotClient.Services;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Tests.Services;

[Trait("Task", "P-13")]
public sealed class MatchStatisticsTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), $"commander-stats-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public void P13_SaveLoadAndSummarize_ShouldTrackWinsCommandersAndDuration()
    {
        var path = Path.Combine(_tempDir, "match_stats.json");
        Assert.Empty(MatchStatisticsService.LoadFromPath(path));

        var first = new MatchRecord
        {
            PlayedAtUtc = new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero),
            WinnerName = "Milton",
            WinnerCommander = "Prosper, Tome-Bound",
            LocalPlayerName = "Milton",
            LocalCommander = "Prosper, Tome-Bound",
            LocalPlayerWon = true,
            PlayerCount = 4,
            TurnCount = 9,
            DurationSeconds = 1200
        };
        var second = new MatchRecord
        {
            PlayedAtUtc = new DateTimeOffset(2026, 12, 20, 13, 0, 0, TimeSpan.Zero),
            WinnerName = "Ana",
            WinnerCommander = "Bello, Bard of the Brambles",
            LocalPlayerName = "Milton",
            LocalCommander = "Ygra, Eater of All",
            LocalPlayerWon = false,
            PlayerCount = 4,
            TurnCount = 7,
            DurationSeconds = 600
        };

        MatchStatisticsService.AppendRecord(path, first);
        var records = MatchStatisticsService.AppendRecord(path, second);

        Assert.Equal(2, records.Count);
        Assert.Equal("Ana", records[0].WinnerName);
        Assert.Equal("Milton", records[1].WinnerName);

        var summary = MatchStatisticsService.Summarize(records);
        Assert.Equal(2, summary.TotalMatches);
        Assert.Equal(1, summary.LocalWins);
        Assert.Equal(0, summary.Draws);
        Assert.Equal(50.0, summary.LocalWinRatePercent);
        Assert.Equal(900, summary.AverageDurationSeconds);
        Assert.Equal(2, summary.TopWinningCommanders.Count);
        Assert.Equal("15:00", MatchStatisticsService.FormatDuration(summary.AverageDurationSeconds));
        Assert.Equal("1:05:09", MatchStatisticsService.FormatDuration(3909));

        MatchStatisticsService.ClearPath(path);
        Assert.Empty(MatchStatisticsService.LoadFromPath(path));

        File.WriteAllText(path, "{ corrupto");
        Assert.Empty(MatchStatisticsService.LoadFromPath(path));
    }

    [Fact]
    public void P13_SessionTracker_ShouldRecordOnceOnWinnerRememberCommanderAndResetOnRestart()
    {
        var tracker = new MatchSessionTracker();
        var start = new DateTimeOffset(2026, 12, 20, 14, 0, 0, TimeSpan.Zero);
        tracker.StartMatch(start, wasBotMatch: true);

        var initial = BuildViewState(turn: 1, p0Lost: false, p1Lost: false, includeCommandersInZone: true);
        Assert.Null(tracker.ObserveState(initial, [], start.AddSeconds(5)));

        // Comandante ya no está visible en zonas públicas (ej. en biblioteca), pero fue cacheado al inicio.
        var finished = BuildViewState(turn: 8, p0Lost: false, p1Lost: true, includeCommandersInZone: false);
        var record = tracker.ObserveState(finished, [new PlayerLostEvent(1, "Vida <= 0")], start.AddSeconds(425));

        Assert.NotNull(record);
        Assert.Equal("Milton", record.WinnerName);
        Assert.Equal("Prosper, Tome-Bound", record.WinnerCommander);
        Assert.Equal("Prosper, Tome-Bound", record.LocalCommander);
        Assert.True(record.LocalPlayerWon);
        Assert.False(record.IsDraw);
        Assert.True(record.WasBotMatch);
        Assert.Equal(2, record.PlayerCount);
        Assert.Equal(8, record.TurnCount);
        Assert.Equal(425, record.DurationSeconds);

        // Estados posteriores en la misma partida finalizada no deben duplicar el registro.
        Assert.Null(tracker.ObserveState(finished, [], start.AddSeconds(440)));

        // Al reiniciar la partida (MulliganPhaseStartedEvent), vuelve a registrar la siguiente.
        var restarted = BuildViewState(turn: 1, p0Lost: false, p1Lost: false, includeCommandersInZone: true);
        Assert.Null(tracker.ObserveState(restarted, [new MulliganPhaseStartedEvent()], start.AddSeconds(500)));

        var drawEnd = BuildViewState(turn: 5, p0Lost: true, p1Lost: true, includeCommandersInZone: true);
        var drawRecord = tracker.ObserveState(drawEnd, [], start.AddSeconds(620));
        Assert.NotNull(drawRecord);
        Assert.True(drawRecord.IsDraw);
        Assert.Equal("Empate", drawRecord.WinnerName);
        Assert.Equal(120, drawRecord.DurationSeconds);
    }

    [Fact]
    public void P13_SessionTracker_ShouldIgnoreDebugRigMatches()
    {
        var tracker = new MatchSessionTracker();
        var start = new DateTimeOffset(2026, 12, 20, 15, 0, 0, TimeSpan.Zero);
        tracker.StartMatch(start, wasBotMatch: true, ignoreRecording: true);

        var finished = BuildViewState(turn: 2, p0Lost: false, p1Lost: true, includeCommandersInZone: true);
        Assert.Null(tracker.ObserveState(finished, [], start.AddSeconds(30)));
    }

    private static PlayerViewState BuildViewState(int turn, bool p0Lost, bool p1Lost, bool includeCommandersInZone)
    {
        var cmd0 = new CardView
        {
            InstanceId = 101,
            Name = "Prosper, Tome-Bound",
            OwnerId = 0,
            ControllerId = 0,
            IsCommander = true
        };
        var cmd1 = new CardView
        {
            InstanceId = 202,
            Name = "Korvold, Fae-Cursed King",
            OwnerId = 1,
            ControllerId = 1,
            IsCommander = true
        };

        return new PlayerViewState
        {
            ViewerPlayerId = 0,
            TurnNumber = turn,
            ViewerManaPool = new ManaPoolView(0, 0, 0, 0, 0, 0, 0),
            Players =
            [
                new PlayerPublicView
                {
                    PlayerId = 0,
                    Name = "Milton",
                    HasLost = p0Lost,
                    CommanderIds = [101],
                    CommandZone = includeCommandersInZone ? [cmd0] : []
                },
                new PlayerPublicView
                {
                    PlayerId = 1,
                    Name = "Bot 2",
                    HasLost = p1Lost,
                    CommanderIds = [202],
                    CommandZone = includeCommandersInZone ? [cmd1] : []
                }
            ]
        };
    }
}
