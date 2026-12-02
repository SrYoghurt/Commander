namespace MtgEngine.Core.Cards;

/// <summary>
/// Resultado de validar un mazo Commander contra el catálogo local y caché de imágenes.
/// </summary>
public sealed record DeckValidationResult(
    string DeckName,
    IReadOnlyList<CardDefinition> Commanders,
    int TotalMainAndCommanders,
    IReadOnlyList<string> MissingDefinitions,
    IReadOnlyList<string> MissingImages,
    IReadOnlyList<string> ParseWarnings,
    IReadOnlyList<string>? LegalityWarnings = null)
{
    public IReadOnlyList<string> CommanderLegalityWarnings => LegalityWarnings ?? [];
    /// <summary>
    /// Indica si todas las cartas del mazo existen en el catálogo y tienen su imagen en caché.
    /// </summary>
    public bool IsCatalogComplete => MissingDefinitions.Count == 0 && MissingImages.Count == 0;

    /// <summary>
    /// Indica si el mazo está listo para jugar en sala (comandante definido, 100 cartas y caché completa).
    /// </summary>
    public bool IsReady => Commanders.Count > 0 && TotalMainAndCommanders == 100 && IsCatalogComplete;
}
