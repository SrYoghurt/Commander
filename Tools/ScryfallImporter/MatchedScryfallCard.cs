using MtgEngine.Core.Cards;

namespace ScryfallImporter;

/// <summary>
/// Referencia a un token oficial declarado en all_parts de Scryfall para descargar su arte local.
/// </summary>
public sealed record TokenPartReference(
    string Name,
    string ScryfallUri,
    string RelativeImagePath);

/// <summary>
/// Resultado de mapear una carta de Scryfall: definición normalizada, URLs de imagen y tokens asociados.
/// </summary>
public sealed record MatchedScryfallCard(
    CardDefinition Definition,
    string? ImageUrl,
    string? BackImageUrl = null,
    IReadOnlyList<TokenPartReference>? TokenParts = null);
