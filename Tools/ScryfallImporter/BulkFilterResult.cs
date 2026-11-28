namespace ScryfallImporter;

/// <summary>
/// Resultado del filtrado de Oracle Cards de Scryfall contra la lista de cartas pedidas.
/// </summary>
public sealed record BulkFilterResult(
    IReadOnlyList<MatchedScryfallCard> MatchedCards,
    IReadOnlyList<string> MissingCardNames);
