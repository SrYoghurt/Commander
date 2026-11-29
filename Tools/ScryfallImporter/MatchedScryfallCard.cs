using MtgEngine.Core.Cards;

namespace ScryfallImporter;

/// <summary>
/// Resultado de mapear una carta de Scryfall: definición normalizada y URL de imagen.
/// </summary>
public sealed record MatchedScryfallCard(
    CardDefinition Definition,
    string? ImageUrl,
    string? BackImageUrl = null);
