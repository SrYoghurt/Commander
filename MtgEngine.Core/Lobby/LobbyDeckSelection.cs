namespace MtgEngine.Core.Lobby;

/// <summary>
/// Datos enviados por un jugador al seleccionar o validar su mazo en el Lobby.
/// </summary>
public sealed record LobbyDeckSelection(
    string PlayerName,
    string DeckName,
    IReadOnlyList<string> CommanderNames,
    IReadOnlyList<string> CommanderImagePaths,
    int TotalCards,
    bool CardsReady,
    string ProtocolVersion = MatchProtocolInfo.CurrentProtocolVersion,
    string CatalogFingerprint = "");
