using System;
using System.Collections.Generic;

namespace GodotClient.Services;

/// <summary>
/// Registro persistente de una partida terminada (ganador, comandante, duración y metadatos locales).
/// </summary>
public sealed record MatchRecord
{
    public DateTimeOffset PlayedAtUtc { get; init; } = DateTimeOffset.UtcNow;
    public string WinnerName { get; init; } = "Empate";
    public string WinnerCommander { get; init; } = "Sin comandante";
    public string LocalPlayerName { get; init; } = "Jugador";
    public string LocalCommander { get; init; } = "Sin comandante";
    public bool LocalPlayerWon { get; init; }
    public int PlayerCount { get; init; }
    public int TurnCount { get; init; }
    public int DurationSeconds { get; init; }
    public bool IsDraw { get; init; }
    public bool WasBotMatch { get; init; }

    public MatchRecord Sanitize() => this with
    {
        WinnerName = string.IsNullOrWhiteSpace(WinnerName) ? "Empate" : WinnerName.Trim(),
        WinnerCommander = string.IsNullOrWhiteSpace(WinnerCommander) ? "Sin comandante" : WinnerCommander.Trim(),
        LocalPlayerName = string.IsNullOrWhiteSpace(LocalPlayerName) ? "Jugador" : LocalPlayerName.Trim(),
        LocalCommander = string.IsNullOrWhiteSpace(LocalCommander) ? "Sin comandante" : LocalCommander.Trim(),
        PlayerCount = Math.Max(0, PlayerCount),
        TurnCount = Math.Max(0, TurnCount),
        DurationSeconds = Math.Max(0, DurationSeconds)
    };
}

/// <summary>
/// Resumen acumulado de victorias por comandante ganador.
/// </summary>
public sealed record CommanderWinStat(string CommanderName, int Wins);

/// <summary>
/// Resumen agregado calculado sobre el historial local de partidas.
/// </summary>
public sealed record MatchStatsSummary(
    int TotalMatches,
    int LocalWins,
    int Draws,
    double LocalWinRatePercent,
    int AverageDurationSeconds,
    IReadOnlyList<CommanderWinStat> TopWinningCommanders);
