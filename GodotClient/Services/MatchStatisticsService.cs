using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;

namespace GodotClient.Services;

/// <summary>
/// Carga, guarda y resume el historial local de partidas en <c>user://match_stats.json</c>.
/// </summary>
public static class MatchStatisticsService
{
    public const string StatsFileName = "match_stats.json";
    public const int MaxStoredRecords = 200;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static string GetDefaultPath() =>
        ProjectSettings.GlobalizePath($"user://{StatsFileName}");

    public static IReadOnlyList<MatchRecord> LoadFromPath(string path)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return [];
            var json = File.ReadAllText(path);
            var parsed = JsonSerializer.Deserialize<List<MatchRecord>>(json, JsonOptions);
            if (parsed is null) return [];

            return parsed
                .Where(r => r is not null)
                .Select(r => r.Sanitize())
                .Take(MaxStoredRecords)
                .ToArray();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    public static IReadOnlyList<MatchRecord> AppendRecord(string path, MatchRecord record)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(record);

        var existing = LoadFromPath(path);
        var updated = new List<MatchRecord>(Math.Min(existing.Count + 1, MaxStoredRecords))
        {
            record.Sanitize()
        };
        updated.AddRange(existing.Take(MaxStoredRecords - 1));
        SaveToPath(path, updated);
        return updated;
    }

    public static void ClearPath(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        SaveToPath(path, []);
    }

    public static MatchStatsSummary Summarize(IReadOnlyList<MatchRecord> records)
    {
        if (records.Count == 0) return new MatchStatsSummary(0, 0, 0, 0, 0, []);

        var localWins = records.Count(r => r.LocalPlayerWon && !r.IsDraw);
        var draws = records.Count(r => r.IsDraw);
        var winRate = Math.Round(localWins * 100.0 / records.Count, 1);
        var avgDuration = (int)Math.Round(records.Average(r => r.DurationSeconds));

        var topCommanders = records
            .Where(r => !r.IsDraw && !string.IsNullOrWhiteSpace(r.WinnerCommander))
            .GroupBy(r => r.WinnerCommander, StringComparer.OrdinalIgnoreCase)
            .Select(g => new CommanderWinStat(g.First().WinnerCommander, g.Count()))
            .OrderByDescending(s => s.Wins)
            .ThenBy(s => s.CommanderName, StringComparer.OrdinalIgnoreCase)
            .Take(5)
            .ToArray();

        return new MatchStatsSummary(records.Count, localWins, draws, winRate, avgDuration, topCommanders);
    }

    public static string FormatDuration(int totalSeconds)
    {
        var safeSeconds = Math.Max(0, totalSeconds);
        var span = TimeSpan.FromSeconds(safeSeconds);
        return span.TotalHours >= 1
            ? $"{(int)span.TotalHours}:{span.Minutes:D2}:{span.Seconds:D2}"
            : $"{span.Minutes:D2}:{span.Seconds:D2}";
    }

    public static string FormatMatchLine(MatchRecord record)
    {
        var date = record.PlayedAtUtc.ToLocalTime().ToString("dd/MM HH:mm");
        var duration = FormatDuration(record.DurationSeconds);
        var mode = record.WasBotMatch ? $"{record.PlayerCount}P Bots" : $"{record.PlayerCount}P";
        var turns = record.TurnCount > 0 ? $"T{record.TurnCount}" : "T?";
        if (record.IsDraw) return $"[{date}] Empate  •  {mode}, {turns}, {duration}";

        var tag = record.LocalPlayerWon ? "★ " : string.Empty;
        return $"[{date}] {tag}Ganó {record.WinnerName} ({record.WinnerCommander})  •  {mode}, {turns}, {duration}";
    }

    private static void SaveToPath(string path, IReadOnlyList<MatchRecord> records)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);
        File.WriteAllText(path, JsonSerializer.Serialize(records, JsonOptions));
    }
}
