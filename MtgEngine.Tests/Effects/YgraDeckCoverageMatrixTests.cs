using System.Text.RegularExpressions;
using Xunit.Abstractions;

namespace MtgEngine.Tests.Effects;

public sealed class YgraDeckCoverageMatrixTests
{
    private readonly ITestOutputHelper _output;

    public YgraDeckCoverageMatrixTests(ITestOutputHelper output) => _output = output;

    private static readonly string[] Categories =
    [
        "Efecto específico probado",
        "Soporte genérico probado",
        "Solo definición o script",
        "Sin soporte identificado"
    ];

    [Fact]
    public void P21_Matrix_ShouldClassifyEachUniqueYgraDeckCardExactlyOnce()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var deckPath = Path.Combine(root, "Data", "decks", "ygra_beatdown.txt");
        var matrixPath = Path.Combine(root, "Docs", "DeckCoverageMatrix.md");
        var deckCards = ReadUniqueCardNames(deckPath);
        var matrixLines = File.ReadAllLines(matrixPath);
        var ygraStart = Array.IndexOf(matrixLines, "## Ygra — `Data/decks/ygra_beatdown.txt`");
        var ygraEnd = Array.IndexOf(matrixLines, "### Resumen reproducible");
        Assert.True(ygraStart >= 0 && ygraEnd > ygraStart, "La sección de Ygra debe conservar sus límites identificables.");
        var matrixRows = matrixLines.Skip(ygraStart).Take(ygraEnd - ygraStart)
            .Where(line => line.StartsWith('|') && !line.StartsWith("|---", StringComparison.Ordinal))
            .Select(line => line.Split('|').Select(cell => cell.Trim()).ToArray())
            .Where(cells => cells.Length >= 4 && Categories.Contains(cells[2], StringComparer.Ordinal))
            .ToArray();
        var matrixCards = matrixRows.Select(row => row[1]).ToArray();

        Assert.Equal(86, deckCards.Count);
        Assert.Equal(deckCards.Count, matrixCards.Length);
        Assert.Equal(matrixCards.Length, matrixCards.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.True(deckCards.SetEquals(matrixCards), "La matriz debe cubrir todas las cartas únicas del mazo y ninguna otra.");
        Assert.Equal(47, matrixRows.Count(row => row[2] == "Efecto específico probado"));
        Assert.Equal(15, matrixRows.Count(row => row[2] == "Soporte genérico probado"));
        Assert.Equal(11, matrixRows.Count(row => row[2] == "Solo definición o script"));
        Assert.Equal(13, matrixRows.Count(row => row[2] == "Sin soporte identificado"));
        Assert.Contains(matrixRows, row => row[1] == "Prosperous Innkeeper" && row[2] == Categories[0]);
        Assert.All(new[]
        {
            "Arcane Signet", "Bag End Banquet", "Birds of Paradise", "Campsite Cuisine", "Circle of Dreams Druid", "Culling Ritual",
            "Elves of Deep Shadow", "Fyndhorn Elves", "Gilded Goose", "Heroic Intervention", "Sol Ring", "The Cabbage Merchant"
        }, card => Assert.Contains(matrixRows, row => row[1] == card && row[2] == Categories[0]));
    }

    [Fact]
    public void Matrix_ShouldListAllTwelveDeckFilesWithoutClaimingUnmeasuredCoverage()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var decksDirectory = Path.Combine(root, "Data", "decks");
        var matrixPath = Path.Combine(root, "Docs", "DeckCoverageMatrix.md");
        var deckFiles = Directory.GetFiles(decksDirectory, "*.txt");
        var matrix = File.ReadAllText(matrixPath);

        Assert.Equal(12, deckFiles.Length);
        Assert.All(deckFiles, deckPath =>
        {
            var fileName = Path.GetFileName(deckPath);
            var uniqueCardCount = ReadUniqueCardNames(deckPath).Count;
            Assert.Contains($"| `{fileName}` | {uniqueCardCount} |", matrix, StringComparison.Ordinal);
        });
        Assert.Contains("no se calcula un porcentaje global", matrix, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DeckCatalog_ShouldParseAndCountUniqueCardsAcrossAllTwelveFiles()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var decksDirectory = Path.Combine(root, "Data", "decks");
        var deckFiles = Directory.GetFiles(decksDirectory, "*.txt").OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase).ToArray();
        var inventories = deckFiles.Select(path => (Name: Path.GetFileName(path), Cards: ReadUniqueCardNames(path))).ToArray();
        var expectedUniqueCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["Bello The bard.txt"] = 85,
            ["chunli.txt"] = 88,
            ["Korvold.txt"] = 97,
            ["Kuja.txt"] = 79,
            ["lord_windgrace.txt"] = 91,
            ["neko waifu.txt"] = 92,
            ["polilla.txt"] = 88,
            ["rootha_casino mage.txt"] = 87,
            ["ygra_beatdown.txt"] = 86,
            ["Aminatou_control_B3.txt"] = 97,
            ["Multiverse_Reforged.txt"] = 100,
            ["prosper.txt"] = 88
        };

        Assert.Equal(12, inventories.Length);
        Assert.All(inventories, inventory => Assert.NotEmpty(inventory.Cards));
        foreach (var expected in expectedUniqueCounts)
            Assert.Equal(expected.Value, inventories.Single(inventory => inventory.Name.Equals(expected.Key, StringComparison.OrdinalIgnoreCase)).Cards.Count);
        var newDeckNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Aminatou_control_B3.txt", "Multiverse_Reforged.txt", "prosper.txt"
        };
        var existingNineDecks = inventories.Where(inventory => !newDeckNames.Contains(inventory.Name)).ToArray();
        Assert.Equal(671, existingNineDecks.SelectMany(inventory => inventory.Cards).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(793, existingNineDecks.Sum(inventory => inventory.Cards.Count));

        foreach (var inventory in inventories)
            _output.WriteLine($"{inventory.Name}: {inventory.Cards.Count} cartas únicas");

        _output.WriteLine($"Total de nombres únicos sumados por mazo: {inventories.Sum(inventory => inventory.Cards.Count)}");
        _output.WriteLine($"Total de cartas distintas en la unión de los doce catálogos: {inventories.SelectMany(inventory => inventory.Cards).Distinct(StringComparer.OrdinalIgnoreCase).Count()}");
    }

    [Fact]
    public void P21_DeckCatalog_ShouldClassifyEveryUniqueCardUsingVerifiedEvidenceOrConservativeFallback()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var decksDirectory = Path.Combine(root, "Data", "decks");
        var matrixPath = Path.Combine(root, "Docs", "DeckCoverageMatrix.md");
        var deckFiles = Directory.GetFiles(decksDirectory, "*.txt").OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase).ToArray();
        var inventories = deckFiles.Select(path => (Name: Path.GetFileName(path), Cards: ReadUniqueCardNames(path))).ToArray();
        var auditedDeckNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Bello The bard.txt", "chunli.txt", "Korvold.txt", "Kuja.txt", "lord_windgrace.txt",
            "neko waifu.txt", "polilla.txt", "rootha_casino mage.txt", "ygra_beatdown.txt"
        };
        var auditedInventories = inventories.Where(inventory => auditedDeckNames.Contains(inventory.Name)).ToArray();
        var uniqueCards = auditedInventories.SelectMany(inventory => inventory.Cards).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var explicitClassifications = ReadExplicitClassifications(matrixPath);
        var matrix = File.ReadAllText(matrixPath);
        var coreSource = string.Join("\n", Directory.GetFiles(Path.Combine(root, "MtgEngine.Core"), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains("\\obj\\", StringComparison.OrdinalIgnoreCase)
                && !path.Contains("\\bin\\", StringComparison.OrdinalIgnoreCase)
                && !path.Contains("\\Testing\\", StringComparison.OrdinalIgnoreCase))
            .Select(File.ReadAllText));
        var classifications = uniqueCards.ToDictionary(
            card => card,
            card => explicitClassifications.TryGetValue(NormalizeCardName(card), out var status)
                ? status
                : HasExactCodeNameReference(card, coreSource)
                    ? "Solo definición o script"
                    : "Sin soporte identificado",
            StringComparer.OrdinalIgnoreCase);
        var documentedRows = new List<string>();

        Assert.Equal(12, inventories.Length);
        Assert.Equal(9, auditedInventories.Length);
        Assert.Equal(671, uniqueCards.Length);
        Assert.Equal(uniqueCards.Length, classifications.Count);
        var catalogCards = inventories.SelectMany(inventory => inventory.Cards).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.All(explicitClassifications.Keys, card => Assert.Contains(catalogCards, unique => NormalizeCardName(unique) == card));

        foreach (var inventory in auditedInventories)
        {
            var counts = inventory.Cards
                .GroupBy(card => classifications[card], StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
            Assert.Equal(inventory.Cards.Count, counts.Values.Sum());
            documentedRows.Add($"| `{inventory.Name}` | {inventory.Cards.Count} | "
                + string.Join(" | ", Categories.Select(category => counts.GetValueOrDefault(category))) + " |");
            _output.WriteLine($"{inventory.Name}: {inventory.Cards.Count} únicas; "
                + string.Join("; ", Categories.Select(category => $"{category}: {counts.GetValueOrDefault(category)}")));
        }

        var totals = classifications.Values.GroupBy(status => status, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
        Assert.Equal(uniqueCards.Length, totals.Values.Sum());
        foreach (var documentedRow in documentedRows)
            Assert.Contains(documentedRow, matrix, StringComparison.Ordinal);
        var unionRow = $"| Unión de los nueve catálogos | {uniqueCards.Length} | "
            + string.Join(" | ", Categories.Select(category => totals.GetValueOrDefault(category))) + " |";
        Assert.True(matrix.Contains(unionRow, StringComparison.Ordinal), $"La unión debe documentarse como: {unionRow}");
        _output.WriteLine($"Unión de catálogos ({uniqueCards.Length} nombres distintos): "
            + string.Join("; ", Categories.Select(category => $"{category}: {totals.GetValueOrDefault(category)}")));
        _output.WriteLine("Las coincidencias literales del código solo cuentan como definición, nunca como efecto probado; "
            + "los nombres sin coincidencia ni fila de evidencia quedan en 'Sin soporte identificado'.");
    }

    [Fact]
    public void P21_NewDeckInventory_ShouldClassifyEveryUniqueCard()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var decksDirectory = Path.Combine(root, "Data", "decks");
        var matrixPath = Path.Combine(root, "Docs", "DeckCoverageMatrix.md");
        var matrixLines = File.ReadAllLines(matrixPath);
        var expectedCounts = new Dictionary<string, (int Cards, int Specific, int Generic, int Definitions, int Unidentified)>(StringComparer.OrdinalIgnoreCase)
        {
            ["Aminatou_control_B3.txt"] = (97, 39, 22, 4, 32),
            ["Multiverse_Reforged.txt"] = (100, 49, 24, 6, 21)
        };

        foreach (var expected in expectedCounts)
        {
            var cards = ReadUniqueCardNames(Path.Combine(decksDirectory, expected.Key));
            var classifications = ReadNewDeckClassifications(matrixLines, expected.Key);
            var counts = classifications.Values.GroupBy(status => status, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

            Assert.Equal(expected.Value.Cards, cards.Count);
            Assert.Equal(cards.Count, classifications.Count);
            Assert.True(cards.SetEquals(classifications.Keys), $"La clasificación de {expected.Key} debe incluir cada carta única una vez.");
            Assert.Equal(expected.Value.Specific, counts.GetValueOrDefault(Categories[0]));
            Assert.Equal(expected.Value.Generic, counts.GetValueOrDefault(Categories[1]));
            Assert.Equal(expected.Value.Definitions, counts.GetValueOrDefault(Categories[2]));
            Assert.Equal(expected.Value.Unidentified, counts.GetValueOrDefault(Categories[3]));
            var implementedCards = expected.Key.Equals("Aminatou_control_B3.txt", StringComparison.OrdinalIgnoreCase)
                ? new[] { "Aminatou, the Fateshifter", "Buried Alive", "Deadly Rollick", "Erode", "Flare of Denial", "Force of Despair", "Force of Negation", "Force of Will", "Living Death", "Mindbreak Trap", "Necromancy", "Path to Exile", "Peregrine Drake", "Snuff Out", "Swan Song" }
                : new[] { "Aminatou, the Fateshifter", "Deadly Rollick", "Farewell", "Loyal Tutor", "Path to Exile", "Toxic Deluge", "Ugin, Eye of the Storms", "Vandalblast" };
            Assert.All(implementedCards, card => Assert.Equal(Categories[0], classifications[card]));
            _output.WriteLine($"{expected.Key}: {cards.Count} únicas; "
                + string.Join("; ", Categories.Select(category => $"{category}: {counts.GetValueOrDefault(category)}")));
        }

        var newDeckCards = expectedCounts.Keys
            .SelectMany(deckName => ReadUniqueCardNames(Path.Combine(decksDirectory, deckName)))
            .ToArray();
        Assert.Equal(167, newDeckCards.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void P24_ProsperAudit_ShouldDocumentAllCardsWithVerifiedEvidenceSoFar()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var deckPath = Path.Combine(root, "Data", "decks", "prosper.txt");
        var matrixPath = Path.Combine(root, "Docs", "DeckCoverageMatrix.md");
        var cards = ReadUniqueCardNames(deckPath);
        var matrixLines = File.ReadAllLines(matrixPath);
        var previouslyDocumentedCards = new[]
        {
            "Prosper, Tome-Bound", "Wishclaw Talisman", "Apex of Power", "Commune with Lava",
            "Galvanic Relay", "Glimpse the Impossible", "Ignite the Future", "Inspired Tinkering",
            "March of Reckless Joy", "Reckless Impulse", "Bloodstained Mire", "Blood Crypt", "Bojuka Bog",
            "Command Tower", "Culling the Weak", "Dark Ritual", "Entomb", "Exsanguinate", "Infernal Plunge",
            "Light Up the Stage", "Lightning Bolt", "Lotus Petal", "Malakir Rebirth // Malakir Mire",
            "Mayhem Devil", "Rakdos Charm", "Reanimate", "Storm-Kiln Artist", "Underworld Breach"
        };
        var sectionStart = Array.FindIndex(matrixLines, line => line.StartsWith("## Prosper — avance", StringComparison.Ordinal));
        Assert.True(sectionStart >= 0, "Falta la sección de Prosper P-24 en la matriz.");
        var sectionLines = matrixLines.Skip(sectionStart + 1)
            .TakeWhile(line => !line.StartsWith("## ", StringComparison.Ordinal));
        var documentedCards = sectionLines
            .Where(line => line.StartsWith('|'))
            .Select(line => line.Split('|').Select(cell => cell.Trim().Trim('`')).ToArray())
            .Where(cells => cells.Length >= 4 && cells[2] == Categories[0])
            .Select(cells => cells[1])
            .ToArray();

        var newlyVerifiedCards = new[]
        {
            "Abrade", "Aetherflux Reservoir", "Arcane Signet",
            "Birgi, God of Storytelling // Harnfel, Horn of Bounty", "Blightstep Pathway // Searstep Pathway",
            "Bloodsoaked Insight // Sanguine Morass", "Bolas's Citadel", "Bonus Round", "Bubbling Muck",
            "Cabal Coffers", "Cabal Ritual", "Command Beacon", "Dragon's Rage Channeler", "Dragonskull Summit",
            "Electro, Assaulting Battery", "Emergence Zone", "Faithless Looting", "Fellwar Stone",
            "Foreboding Ruins", "Goldspan Dragon", "Grinning Ignus", "Gut Shot", "Haunted Ridge",
            "Helm of Awakening", "Improvisation Capstone", "Jeska's Will",
            "Lindblum, Industrial Regency // Mage Siege", "Liquimetal Torque", "Luxury Suite", "Mana Geyser",
            "Mox Amber", "Nadier's Nightblade", "Party Thrasher", "Past in Flames", "Peer into the Abyss",
            "Professional Face-Breaker", "Pyre Rhymer // Molten Tide", "Ragavan, Nimble Pilferer",
            "Reckless Fireweaver", "Rite of Flame", "Ruby Medallion", "Seething Song", "Sensei's Divining Top",
            "Shadowblood Ridge", "Smoldering Marsh", "Snuff Out", "Sol Ring", "Springleaf Drum",
            "Talisman of Indulgence", "Tendrils of Agony", "The Scarlet Witch", "Toxic Deluge",
            "Treasonous Ogre", "Urborg, Tomb of Yawgmoth", "Winter, Team Player", "Xorn",
            "You Find Some Prisoners", "Zenith Festival"
        };
        var expectedVerifiedCards = previouslyDocumentedCards.Concat(newlyVerifiedCards).ToArray();
        var remainingClassifications = ReadNewDeckClassifications(matrixLines, "prosper.txt");

        Assert.Equal(88, cards.Count);
        Assert.Equal(86, expectedVerifiedCards.Length);
        Assert.Equal(86, documentedCards.Length);
        Assert.Equal(86, documentedCards.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.True(expectedVerifiedCards.ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(documentedCards));
        Assert.Equal(60, remainingClassifications.Count);
        Assert.Equal(58, remainingClassifications.Values.Count(status => status == Categories[0]));
        Assert.Equal(2, remainingClassifications.Values.Count(status => status == Categories[1]));
        Assert.Equal(0, remainingClassifications.Values.Count(status => status == Categories[2]));
        Assert.Equal(0, remainingClassifications.Values.Count(status => status == Categories[3]));
        Assert.True(cards.Except(previouslyDocumentedCards, StringComparer.OrdinalIgnoreCase)
            .ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(remainingClassifications.Keys));
        Assert.All(expectedVerifiedCards, card =>
        {
            Assert.Contains(cards, name => NormalizeCardName(name) == NormalizeCardName(card));
        });
    }

    [Fact]
    public void P25_AlternativeCostClassification_ShouldIncludeEveryDeckOccurrence()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var matrixPath = Path.Combine(root, "Docs", "DeckCoverageMatrix.md");
        var matrixLines = File.ReadAllLines(matrixPath);
        var existingDecks = ReadExplicitClassifications(matrixPath);
        var aminatou = ReadNewDeckClassifications(matrixLines, "Aminatou_control_B3.txt");
        var multiverse = ReadNewDeckClassifications(matrixLines, "Multiverse_Reforged.txt");
        var prosper = ReadNewDeckClassifications(matrixLines, "prosper.txt");

        Assert.Equal(Categories[0], existingDecks[NormalizeCardName("Gush")]);
        Assert.Equal(Categories[0], existingDecks[NormalizeCardName("Snuff Out")]);
        Assert.Equal(Categories[0], aminatou["Deadly Rollick"]);
        Assert.Equal(Categories[0], aminatou["Force of Will"]);
        Assert.Equal(Categories[0], aminatou["Mindbreak Trap"]);
        Assert.Equal(Categories[0], aminatou["Necromancy"]);
        Assert.Equal(Categories[0], aminatou["Snuff Out"]);
        Assert.Equal(Categories[0], multiverse["Deadly Rollick"]);
        Assert.Equal(Categories[0], prosper["Gut Shot"]);
        Assert.Equal(Categories[0], prosper["Snuff Out"]);
    }

    private static HashSet<string> ReadUniqueCardNames(string deckPath) => File.ReadLines(deckPath)
        .Select(line => Regex.Match(line.Trim(), @"^\d+\s*x?\s+(.+)$", RegexOptions.IgnoreCase))
        .Where(match => match.Success)
        .Select(match => Regex.Replace(match.Groups[1].Value.Trim(), @"\s+\([^)]*\)(?:\s+.*)?$", string.Empty).Trim())
        .Where(name => name.Length > 0)
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static Dictionary<string, string> ReadExplicitClassifications(string matrixPath) => File.ReadLines(matrixPath)
        .TakeWhile(line => !line.StartsWith("## Prosper", StringComparison.Ordinal))
        .Where(line => line.StartsWith('|'))
        .Select(line => line.Split('|').Select(cell => cell.Trim().Trim('`')).ToArray())
        .Where(cells => cells.Length >= 4
            && (Categories.Contains(cells[2], StringComparer.Ordinal)
                || (cells[1].Contains(".txt", StringComparison.OrdinalIgnoreCase)
                    && Categories.Contains(cells[3], StringComparer.Ordinal))))
        .ToDictionary(
            cells => NormalizeCardName(Categories.Contains(cells[2], StringComparer.Ordinal) ? cells[1] : cells[2]),
            cells => Categories.Contains(cells[2], StringComparer.Ordinal) ? cells[2] : cells[3],
            StringComparer.OrdinalIgnoreCase);

    private static Dictionary<string, string> ReadNewDeckClassifications(string[] matrixLines, string deckName)
    {
        var start = Array.FindIndex(matrixLines, line => line.StartsWith($"### `{deckName}`", StringComparison.Ordinal));
        Assert.True(start >= 0, $"Falta la sección de clasificación de {deckName}.");
        var end = Array.FindIndex(matrixLines, start + 1, line => line.StartsWith("### ", StringComparison.Ordinal) || line.StartsWith("## ", StringComparison.Ordinal));
        if (end < 0) end = matrixLines.Length;

        var classifications = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var cells in matrixLines.Skip(start).Take(end - start)
                     .Where(line => line.StartsWith('|'))
                     .Select(line => line.Split('|').Select(cell => cell.Trim()).ToArray())
                     .Where(cells => cells.Length >= 4 && Categories.Contains(cells[1], StringComparer.Ordinal)))
        {
            var names = cells[3].Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Select(name => name.Trim('`'))
                .ToArray();
            Assert.Equal(int.Parse(cells[2]), names.Length);
            foreach (var name in names)
                Assert.True(classifications.TryAdd(NormalizeCardName(name), cells[1]), $"{name} aparece más de una vez en la clasificación de {deckName}.");
        }

        return classifications;
    }

    private static string NormalizeCardName(string name) => name.Replace('’', '\'').Trim();

    private static bool HasExactCodeNameReference(string cardName, string source)
    {
        var faces = cardName.Split(" // ", StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return faces.Any(face => Regex.IsMatch(source, $"\\\"{Regex.Escape(face)}\\\"", RegexOptions.IgnoreCase));
    }
}