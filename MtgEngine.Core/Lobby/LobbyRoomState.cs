namespace MtgEngine.Core.Lobby;

/// <summary>
/// Administra los asientos (hasta 4 jugadores), selección de mazos y estado de preparación en el Lobby.
/// </summary>
public sealed class LobbyRoomState
{
    public const int MinPlayers = 2;
    public const int MaxPlayers = 4;

    private readonly Dictionary<long, LobbyPlayerInfo> _playersByPeer = new();

    /// <summary>
    /// Jugadores actualmente conectados ordenados por asiento (0..3).
    /// </summary>
    public IReadOnlyList<LobbyPlayerInfo> GetOrderedPlayers()
    {
        return _playersByPeer.Values
            .OrderBy(player => player.SeatIndex)
            .ToArray();
    }

    /// <summary>
    /// Indica si la sala tiene entre 2 y 4 jugadores y todos tienen mazo válido, versión compatible y estado listo.
    /// </summary>
    public bool CanStartMatch() =>
        _playersByPeer.Count is >= MinPlayers and <= MaxPlayers
        && _playersByPeer.Values.All(player => player.CardsReady && player.IsReadyToPlay && player.IsVersionCompatible);

    /// <summary>
    /// Indica si la sala alcanzó los 4 jugadores y todos tienen mazo válido y estado listo.
    /// </summary>
    public bool CanStartFourPlayerMatch() =>
        _playersByPeer.Count == MaxPlayers && CanStartMatch();

    /// <summary>
    /// Agrega o actualiza un jugador en el primer asiento libre (0..3). Retorna false si la sala está llena.
    /// </summary>
    public bool TryAddPlayer(long peerId, string playerName, bool isHost)
    {
        if (_playersByPeer.ContainsKey(peerId))
        {
            return true;
        }

        var nextSeat = FindFirstFreeSeat();
        if (nextSeat < 0)
        {
            return false;
        }

        var sanitizedName = SanitizeName(playerName, nextSeat);
        _playersByPeer[peerId] = new LobbyPlayerInfo
        {
            PeerId = peerId,
            SeatIndex = nextSeat,
            PlayerName = sanitizedName,
            IsHost = isHost
        };

        return true;
    }

    /// <summary>
    /// Elimina a un jugador desconectado de la sala.
    /// </summary>
    public bool RemovePlayer(long peerId)
    {
        return _playersByPeer.Remove(peerId);
    }

    /// <summary>
    /// Actualiza nombre, mazo y comandante(s) seleccionados por un jugador.
    /// </summary>
    public bool TryUpdateSelection(long peerId, LobbyDeckSelection selection)
    {
        ArgumentNullException.ThrowIfNull(selection);

        if (!_playersByPeer.TryGetValue(peerId, out var existing))
        {
            return false;
        }

        _playersByPeer[peerId] = existing with
        {
            PlayerName = SanitizeName(selection.PlayerName, existing.SeatIndex),
            DeckName = selection.DeckName.Trim(),
            CommanderNames = selection.CommanderNames.ToArray(),
            CommanderImagePaths = selection.CommanderImagePaths.ToArray(),
            TotalCards = selection.TotalCards,
            CardsReady = selection.CardsReady,
            ProtocolVersion = selection.ProtocolVersion?.Trim() ?? string.Empty,
            CatalogFingerprint = selection.CatalogFingerprint?.Trim() ?? string.Empty,
            IsReadyToPlay = selection.CardsReady && existing.IsReadyToPlay
        };

        RevalidateCompatibility();
        return true;
    }

    /// <summary>
    /// Actualiza el estado de confirmación ("Listo") del jugador si sus cartas y versión son compatibles.
    /// </summary>
    public bool TrySetReady(long peerId, bool isReady)
    {
        if (!_playersByPeer.TryGetValue(peerId, out var existing))
        {
            return false;
        }

        _playersByPeer[peerId] = existing with
        {
            IsReadyToPlay = isReady && existing.CardsReady && existing.IsVersionCompatible
        };

        return true;
    }

    /// <summary>
    /// Reinicia por completo el estado de la sala.
    /// </summary>
    public void Clear()
    {
        _playersByPeer.Clear();
    }

    private int FindFirstFreeSeat()
    {
        var occupied = _playersByPeer.Values.Select(player => player.SeatIndex).ToHashSet();
        for (var seat = 0; seat < MaxPlayers; seat++)
        {
            if (!occupied.Contains(seat))
            {
                return seat;
            }
        }

        return -1;
    }

    private void RevalidateCompatibility()
    {
        var host = _playersByPeer.Values.FirstOrDefault(p => p.IsHost);
        if (host is null) return;

        foreach (var peerId in _playersByPeer.Keys.ToArray())
        {
            var player = _playersByPeer[peerId];
            var (ok, warning) = player.IsHost
                ? (true, string.Empty)
                : MatchProtocolInfo.EvaluateCompatibility(
                    host.ProtocolVersion,
                    host.CatalogFingerprint,
                    player.ProtocolVersion,
                    player.CatalogFingerprint);

            _playersByPeer[peerId] = player with
            {
                IsVersionCompatible = ok,
                CompatibilityWarning = warning,
                IsReadyToPlay = ok && player.IsReadyToPlay
            };
        }
    }

    private static string SanitizeName(string rawName, int seatIndex)
    {
        var trimmed = rawName?.Trim() ?? string.Empty;
        return string.IsNullOrWhiteSpace(trimmed) ? $"Jugador {seatIndex + 1}" : trimmed;
    }
}
