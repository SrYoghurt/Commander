using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Mana;
using MtgEngine.Core.Scripting;

namespace ForgeScriptImporter;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        var poolPath = GetArg(args, "--pool") ?? Path.Combine("Data", "cache", "cards_pool.json");
        var outputPath = GetArg(args, "--output") ?? Path.Combine("Data", "cache", "card_scripts.json");
        var cacheDir = GetArg(args, "--cache-dir") ?? Path.Combine("Data", "cache", "forge_scripts");
        var forgeDir = GetArg(args, "--forge-dir");
        var includeManual = args.Contains("--include-manual", StringComparer.OrdinalIgnoreCase);
        var limit = int.TryParse(GetArg(args, "--limit"), out var lim) && lim > 0 ? lim : int.MaxValue;

        if (!File.Exists(poolPath))
        {
            Console.Error.WriteLine($"No se encontró el catálogo en: {Path.GetFullPath(poolPath)}");
            return 1;
        }

        var cards = await CardsPoolSerializer.LoadAsync(poolPath);
        Console.WriteLine($"Catálogo cargado: {cards.Count} cartas desde {poolPath}");

        var manualCovered = 0;
        var basicOrManaOnly = 0;
        var candidates = new List<CardDefinition>();

        foreach (var card in cards)
        {
            if (IsCoveredManually(card))
            {
                manualCovered++;
                if (includeManual) candidates.Add(card);
            }
            else if (IsManaOrVanillaOnly(card))
            {
                basicOrManaOnly++;
            }
            else
            {
                candidates.Add(card);
            }
        }

        var toProcess = candidates.Take(limit).ToArray();
        Console.WriteLine($"Manuales C#: {manualCovered} | Tierras/Maná/Vanilla nativos: {basicOrManaOnly} | Por importar de Forge: {toProcess.Length}");

        var compiled = new List<CompiledCardScript>();
        var unsupportedVerbs = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var remainingManual = new List<string>();
        var notFound = 0;

        using var fetcher = new ForgeScriptFetcher(forgeDir, cacheDir);
        foreach (var card in toProcess)
        {
            var raw = await fetcher.FetchAsync(card.Name);
            if (raw is null) { notFound++; remainingManual.Add($"{card.Name} (no encontrado en Forge)"); continue; }

            var parsed = ForgeScriptParser.Parse(raw, card.Name);
            foreach (var verb in parsed.UnsupportedVerbs)
                unsupportedVerbs[verb] = unsupportedVerbs.GetValueOrDefault(verb) + 1;

            if (parsed.Script is not null) compiled.Add(parsed.Script);
            else remainingManual.Add(card.Name);
        }

        var ordered = compiled.OrderBy(s => s.CardName, StringComparer.OrdinalIgnoreCase).ToArray();
        await CardScriptsSerializer.SaveAsync(outputPath, ordered);
        PrintSummary(outputPath, ordered.Length, notFound, unsupportedVerbs, remainingManual);
        return 0;
    }

    private static bool IsCoveredManually(CardDefinition card) =>
        SpellEffectRegistry.HasManualDefinition(card.Name)
        || ActivatedAbilityRegistry.HasManualAbilities(card.Name)
        || TriggerRegistry.HasManualTriggers(card.Name)
        || HandAbilityRegistry.GetAbilities(card).Count > 0;

    private static bool IsManaOrVanillaOnly(CardDefinition card)
    {
        if (string.IsNullOrWhiteSpace(card.OracleText)) return true;
        if (ManaProductionRules.GetAvailableTapColors(card).Count > 0) return true;
        if (PlaneswalkerAndEquipHandlers.TryGetEquipAbility(card, out _)) return true;
        return false;
    }

    private static void PrintSummary(
        string outputPath,
        int compiledCount,
        int notFoundCount,
        Dictionary<string, int> unsupportedVerbs,
        List<string> remainingManual)
    {
        Console.WriteLine();
        Console.WriteLine($"Scripts compilados guardados en: {outputPath} ({compiledCount} cartas)");
        Console.WriteLine($"Pendientes de revisión manual: {remainingManual.Count} (no encontradas en Forge: {notFoundCount})");

        if (unsupportedVerbs.Count > 0)
        {
            Console.WriteLine("Top verbos de Forge aún no mapeados:");
            foreach (var (verb, count) in unsupportedVerbs.OrderByDescending(kv => kv.Value).Take(10))
                Console.WriteLine($"  - {verb}: {count} carta(s)");
        }

        if (remainingManual.Count > 0)
        {
            Console.WriteLine("Primeras cartas complejas pendientes:");
            foreach (var name in remainingManual.Take(15)) Console.WriteLine($"  * {name}");
        }
    }

    private static string? GetArg(string[] args, string key)
    {
        for (var i = 0; i < args.Length - 1; i++)
            if (args[i].Equals(key, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
        return null;
    }
}
