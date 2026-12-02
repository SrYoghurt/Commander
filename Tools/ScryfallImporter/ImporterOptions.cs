namespace ScryfallImporter;

/// <summary>
/// Configuración de rutas y opciones de ejecución para el importador de Scryfall.
/// </summary>
public sealed record ImporterOptions(
    string DecksDirectory,
    string CacheDirectory,
    int DownloadDelayMs = 100,
    bool ForceRefreshBulk = false,
    bool SkipImages = false,
    bool ShowHelp = false,
    bool FetchSymbology = false,
    string? DeckUrl = null)
{
    public string BulkDataPath => Path.Combine(CacheDirectory, "oracle-cards.json");
    public string CardsPoolPath => Path.Combine(CacheDirectory, "cards_pool.json");
    public string ImagesDirectory => Path.Combine(CacheDirectory, "images");
    public string SymbologyPath => Path.Combine(CacheDirectory, "symbology.json");

    /// <summary>
    /// Construye las opciones a partir de argumentos de línea de comandos.
    /// </summary>
    public static ImporterOptions Parse(string[] args, string? baseDirectory = null)
    {
        var root = FindRepositoryRoot(baseDirectory ?? Directory.GetCurrentDirectory());
        var decksDir = Path.Combine(root, "Data", "decks");
        var cacheDir = Path.Combine(root, "Data", "cache");
        var delayMs = 100;
        var refreshBulk = false;
        var skipImages = false;
        var showHelp = false;
        var fetchSymbology = false;
        string? deckUrl = null;

        for (var i = 0; i < args.Length; i++)
        {
            ApplyArgument(args, ref i, ref decksDir, ref cacheDir, ref delayMs, ref refreshBulk, ref skipImages, ref showHelp, ref fetchSymbology, ref deckUrl);
        }

        return new ImporterOptions(decksDir, cacheDir, delayMs, refreshBulk, skipImages, showHelp, fetchSymbology, deckUrl);
    }

    private static void ApplyArgument(
        string[] args,
        ref int index,
        ref string decksDir,
        ref string cacheDir,
        ref int delayMs,
        ref bool refreshBulk,
        ref bool skipImages,
        ref bool showHelp,
        ref bool fetchSymbology,
        ref string? deckUrl)
    {
        switch (args[index])
        {
            case "--decks" when index + 1 < args.Length:
                decksDir = Path.GetFullPath(args[++index]);
                break;
            case "--cache" when index + 1 < args.Length:
                cacheDir = Path.GetFullPath(args[++index]);
                break;
            case "--delay-ms" when index + 1 < args.Length && int.TryParse(args[index + 1], out var parsedDelay):
                delayMs = Math.Max(0, parsedDelay);
                index++;
                break;
            case "--refresh-bulk":
                refreshBulk = true;
                break;
            case "--skip-images":
                skipImages = true;
                break;
            case "--fetch-symbology":
                fetchSymbology = true;
                break;
            case "--deck-url" when index + 1 < args.Length:
                deckUrl = args[++index];
                break;
            case "-h":
            case "--help":
                showHelp = true;
                break;
        }
    }

    private static string FindRepositoryRoot(string startDirectory)
    {
        var current = new DirectoryInfo(startDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "MtgCommander.sln")) ||
                Directory.Exists(Path.Combine(current.FullName, "Data")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        return startDirectory;
    }
}
