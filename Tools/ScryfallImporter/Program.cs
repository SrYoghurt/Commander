using ScryfallImporter;

var options = ImporterOptions.Parse(args);
if (options.ShowHelp)
{
    PrintHelp();
    return 0;
}

using var httpClient = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
var apiClient = new ScryfallApiClient(httpClient);
var pipeline = new ImportPipeline(apiClient);

try
{
    if (!string.IsNullOrWhiteSpace(options.DeckUrl))
    {
        var saved = await OnlineDeckFetcher.FetchAndSaveDeckAsync(httpClient, options.DeckUrl, options.DecksDirectory);
        Console.WriteLine($"Mazo descargado desde URL -> {saved}");
    }

    var summary = await pipeline.RunAsync(options);
    PrintSummary(summary, options);
    return summary.MissingCardNames.Count > 0 ? 2 : 0;
}
catch (HttpRequestException ex)
{
    Console.Error.WriteLine($"Error de red al consultar Scryfall: {ex.Message}");
    return 1;
}
catch (Exception ex) when (ex is IOException or InvalidDataException)
{
    Console.Error.WriteLine($"Error procesando archivos de caché o mazos: {ex.Message}");
    return 1;
}

static void PrintHelp()
{
    Console.WriteLine("Uso: dotnet run --project Tools/ScryfallImporter -- [opciones]");
    Console.WriteLine("  --decks <ruta>    Carpeta con archivos .txt (default: Data/decks)");
    Console.WriteLine("  --cache <ruta>    Carpeta de salida en caché (default: Data/cache)");
    Console.WriteLine("  --delay-ms <ms>   Pausa entre descargas de imágenes (default: 100)");
    Console.WriteLine("  --refresh-bulk      Re-descarga oracle-cards.json aunque exista en caché");
    Console.WriteLine("  --skip-images       Genera solo cards_pool.json sin descargar imágenes");
    Console.WriteLine("  --fetch-symbology   Descarga Data/cache/symbology.json desde Scryfall");
    Console.WriteLine("  --deck-url <url>    Descarga un mazo público de Archidekt o Moxfield a Data/decks/");
}

static void PrintSummary(ImportSummary summary, ImporterOptions options)
{
    Console.WriteLine($"Mazos leídos: {summary.DeckFilesRead}");
    Console.WriteLine($"Cartas únicas solicitadas: {summary.UniqueCardsRequested}");
    Console.WriteLine($"Cartas encontradas: {summary.CardsMatched} -> {options.CardsPoolPath}");
    Console.WriteLine($"Imágenes descargadas: {summary.ImagesDownloaded} (omitidas existentes: {summary.ImagesSkippedExisting})");

    foreach (var warning in summary.Warnings)
    {
        Console.WriteLine($"[Aviso] {warning}");
    }

    foreach (var missing in summary.MissingCardNames)
    {
        Console.WriteLine($"[No encontrada] {missing}");
    }
}
