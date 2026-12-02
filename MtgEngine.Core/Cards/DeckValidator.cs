namespace MtgEngine.Core.Cards;

/// <summary>
/// Valida que un mazo parseado tenga comandante, conteo Commander y todas sus cartas/imágenes en caché.
/// </summary>
public sealed class DeckValidator
{
    private readonly CardCatalog _catalog;
    private readonly Func<string, bool> _imageExists;

    /// <summary>
    /// Crea un validador usando una función personalizada de verificación de imágenes.
    /// </summary>
    public DeckValidator(CardCatalog catalog, Func<string, bool> imageExists)
    {
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _imageExists = imageExists ?? throw new ArgumentNullException(nameof(imageExists));
    }

    /// <summary>
    /// Crea un validador comprobando las imágenes en disco respecto al directorio de caché.
    /// </summary>
    public DeckValidator(CardCatalog catalog, string cacheDirectory)
        : this(catalog, relativePath => IsImageOnDisk(cacheDirectory, relativePath))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheDirectory);
    }

    /// <summary>
    /// Valida un <see cref="DeckList"/> y resuelve las definiciones de su(s) comandante(s).
    /// </summary>
    public DeckValidationResult Validate(DeckList deck)
    {
        ArgumentNullException.ThrowIfNull(deck);

        var commanders = ResolveCommanders(deck);
        var missingDefinitions = new List<string>();
        var missingImages = new List<string>();

        ValidateUniqueCardAssets(deck, missingDefinitions, missingImages);

        var totalCards = deck.Commanders.Sum(e => e.Quantity) + deck.Mainboard.Sum(e => e.Quantity);
        var legalityWarnings = CommanderLegalityRules.ValidateDeckLegality(deck, _catalog);

        return new DeckValidationResult(
            deck.SourceName,
            commanders,
            totalCards,
            missingDefinitions,
            missingImages,
            deck.Warnings,
            legalityWarnings);
    }

    private List<CardDefinition> ResolveCommanders(DeckList deck)
    {
        var commanders = new List<CardDefinition>();

        foreach (var entry in deck.Commanders)
        {
            if (_catalog.TryGetByName(entry.CardName, out var definition))
            {
                commanders.Add(definition);
                continue;
            }

            commanders.Add(new CardDefinition
            {
                OracleId = string.Empty,
                ScryfallId = string.Empty,
                Name = entry.CardName
            });
        }

        return commanders;
    }

    private void ValidateUniqueCardAssets(
        DeckList deck,
        List<string> missingDefinitions,
        List<string> missingImages)
    {
        var checkedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var entry in deck.Commanders.Concat(deck.Mainboard))
        {
            if (!checkedNames.Add(entry.CardName))
            {
                continue;
            }

            if (!_catalog.TryGetByName(entry.CardName, out var definition))
            {
                missingDefinitions.Add(entry.CardName);
                continue;
            }

            if (string.IsNullOrWhiteSpace(definition.ImagePath) || !_imageExists(definition.ImagePath))
            {
                missingImages.Add(definition.Name);
            }
        }
    }

    private static bool IsImageOnDisk(string cacheDirectory, string relativeImagePath)
    {
        var normalized = relativeImagePath.Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.Combine(cacheDirectory, normalized);
        return File.Exists(fullPath);
    }
}
