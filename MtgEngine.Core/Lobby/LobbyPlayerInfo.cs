namespace MtgEngine.Core.Lobby;

/// <summary>
/// Estado sincronizable de un jugador conectado en la sala de Lobby.
/// </summary>
public sealed record LobbyPlayerInfo
{
    public required long PeerId { get; init; }
    public required int SeatIndex { get; init; }
    public required string PlayerName { get; init; }
    public bool IsHost { get; init; }
    public string DeckName { get; init; } = string.Empty;
    public IReadOnlyList<string> CommanderNames { get; init; } = [];
    public IReadOnlyList<string> CommanderImagePaths { get; init; } = [];
    public int TotalCards { get; init; }
    public bool CardsReady { get; init; }
    public bool IsReadyToPlay { get; init; }
    public string ProtocolVersion { get; init; } = MatchProtocolInfo.CurrentProtocolVersion;
    public string CatalogFingerprint { get; init; } = string.Empty;
    public bool IsVersionCompatible { get; init; } = true;
    public string CompatibilityWarning { get; init; } = string.Empty;
}
