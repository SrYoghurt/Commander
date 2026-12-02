using MtgEngine.Core.Cards;

namespace ScryfallImporter;

/// <summary>
/// Resumen de ejecución del importador de mazos y catálogo Scryfall.
/// </summary>
public sealed record ImportSummary(
    int DeckFilesRead,
    int UniqueCardsRequested,
    int CardsMatched,
    int ImagesDownloaded,
    int ImagesSkippedExisting,
    IReadOnlyList<string> MissingCardNames,
    IReadOnlyList<string> Warnings);

/// <summary>
/// Orquesta la lectura de mazos .txt, filtrado de Scryfall Oracle Cards y descarga de imágenes locales.
/// </summary>
public sealed class ImportPipeline
{
    private readonly DeckTxtParser _deckParser = new();
    private readonly BulkCardsFilter _bulkFilter = new();
    private readonly ScryfallApiClient _apiClient;
    private readonly TextWriter _output;

    public ImportPipeline(ScryfallApiClient apiClient, TextWriter? output = null)
    {
        _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
        _output = output ?? Console.Out;
    }

    /// <summary>
    /// Ejecuta el flujo completo de importación según las opciones indicadas.
    /// </summary>
    public async Task<ImportSummary> RunAsync(ImporterOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        Directory.CreateDirectory(options.DecksDirectory);
        Directory.CreateDirectory(options.CacheDirectory);
        Directory.CreateDirectory(options.ImagesDirectory);

        var (deckCount, uniqueNames, warnings) = LoadUniqueCardNames(options.DecksDirectory);
        if (uniqueNames.Count == 0)
        {
            _output.WriteLine($"No se encontraron cartas en {options.DecksDirectory}. Agrega archivos .txt y vuelve a ejecutar.");
            return new ImportSummary(deckCount, 0, 0, 0, 0, [], warnings);
        }

        await EnsureBulkFileAsync(options, cancellationToken);
        var filterResult = await FilterBulkFileAsync(options.BulkDataPath, uniqueNames, cancellationToken);
        var definitions = filterResult.MatchedCards.Select(card => card.Definition).ToArray();
        await CardsPoolSerializer.SaveAsync(options.CardsPoolPath, definitions, cancellationToken);

        var (downloaded, skipped) = await DownloadMissingImagesAsync(filterResult.MatchedCards, options, cancellationToken);
        var (tokenDl, tokenSk) = await DownloadMissingTokenImagesAsync(filterResult.MatchedCards, options, cancellationToken);
        if (options.FetchSymbology)
        {
            await _apiClient.DownloadSymbologyAsync(options.SymbologyPath, cancellationToken);
            _output.WriteLine($"Catálogo de símbolos guardado en: {options.SymbologyPath}");
        }

        return new ImportSummary(
            deckCount,
            uniqueNames.Count,
            definitions.Length,
            downloaded + tokenDl,
            skipped + tokenSk,
            filterResult.MissingCardNames,
            warnings);
    }

    private (int DeckFilesRead, IReadOnlyList<string> UniqueNames, IReadOnlyList<string> Warnings) LoadUniqueCardNames(
        string decksDirectory)
    {
        var files = Directory.GetFiles(decksDirectory, "*.txt", SearchOption.TopDirectoryOnly)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var warnings = new List<string>();

        foreach (var file in files)
        {
            var content = File.ReadAllText(file);
            var deck = _deckParser.Parse(content, Path.GetFileName(file));
            names.UnionWith(deck.GetUniqueCardNames());
            warnings.AddRange(deck.Warnings.Select(warning => $"{deck.SourceName}: {warning}"));
        }

        return (files.Length, names.OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToArray(), warnings);
    }

    private async Task EnsureBulkFileAsync(ImporterOptions options, CancellationToken cancellationToken)
    {
        if (!options.ForceRefreshBulk && File.Exists(options.BulkDataPath))
        {
            _output.WriteLine($"Usando Oracle Cards en caché: {options.BulkDataPath}");
            return;
        }

        _output.WriteLine("Descargando Oracle Cards bulk data desde Scryfall...");
        await _apiClient.DownloadOracleBulkAsync(options.BulkDataPath, cancellationToken);
        _output.WriteLine($"Bulk data guardado en: {options.BulkDataPath}");
    }

    private async Task<BulkFilterResult> FilterBulkFileAsync(
        string bulkDataPath,
        IReadOnlyList<string> uniqueNames,
        CancellationToken cancellationToken)
    {
        _output.WriteLine($"Filtrando {uniqueNames.Count} cartas únicas desde Oracle Cards...");
        await using var stream = File.OpenRead(bulkDataPath);
        return await _bulkFilter.FilterAsync(stream, uniqueNames, cancellationToken);
    }

    private async Task<(int Downloaded, int Skipped)> DownloadMissingImagesAsync(
        IReadOnlyList<MatchedScryfallCard> cards,
        ImporterOptions options,
        CancellationToken cancellationToken)
    {
        if (options.SkipImages)
        {
            return (0, cards.Count);
        }

        var downloaded = 0;
        var skipped = 0;

        foreach (var card in cards)
        {
            var (dl, sk) = await TryDownloadSingleImageAsync(card.Definition.ImagePath, card.ImageUrl, options, cancellationToken);
            downloaded += dl;
            skipped += sk;

            if (card.Definition.BackFace is { ImagePath.Length: > 0 } back && !string.IsNullOrWhiteSpace(card.BackImageUrl))
            {
                var (bdl, bsk) = await TryDownloadSingleImageAsync(back.ImagePath, card.BackImageUrl, options, cancellationToken);
                downloaded += bdl;
                skipped += bsk;
            }
        }

        return (downloaded, skipped);
    }

    private async Task<(int Downloaded, int Skipped)> DownloadMissingTokenImagesAsync(
        IReadOnlyList<MatchedScryfallCard> cards,
        ImporterOptions options,
        CancellationToken cancellationToken)
    {
        if (options.SkipImages) return (0, 0);
        var seenTokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var downloaded = 0;
        var skipped = 0;

        foreach (var token in cards.SelectMany(c => c.TokenParts ?? []))
        {
            if (!seenTokens.Add(token.RelativeImagePath)) continue;
            var targetPath = Path.Combine(options.CacheDirectory, token.RelativeImagePath);
            if (File.Exists(targetPath)) { skipped++; continue; }

            var imageUrl = await _apiClient.FetchCardImageUrlAsync(token.ScryfallUri, cancellationToken);
            if (string.IsNullOrWhiteSpace(imageUrl)) continue;
            await _apiClient.DownloadImageAsync(imageUrl, targetPath, cancellationToken);
            downloaded++;
            if (options.DownloadDelayMs > 0) await Task.Delay(options.DownloadDelayMs, cancellationToken);
        }

        return (downloaded, skipped);
    }

    private async Task<(int Downloaded, int Skipped)> TryDownloadSingleImageAsync(
        string relativePath, string? imageUrl, ImporterOptions options, CancellationToken cancellationToken)
    {
        var targetPath = Path.Combine(options.CacheDirectory, relativePath);
        if (File.Exists(targetPath) || string.IsNullOrWhiteSpace(imageUrl)) return (0, 1);

        await _apiClient.DownloadImageAsync(imageUrl, targetPath, cancellationToken);
        if (options.DownloadDelayMs > 0) await Task.Delay(options.DownloadDelayMs, cancellationToken);
        return (1, 0);
    }
}
