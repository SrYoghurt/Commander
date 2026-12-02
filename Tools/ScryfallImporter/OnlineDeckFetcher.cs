using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ScryfallImporter;

/// <summary>
/// Importa mazos públicos desde URLs de Archidekt o Moxfield y los exporta a formato .txt compatible con Data/decks/.
/// </summary>
public static partial class OnlineDeckFetcher
{
    [GeneratedRegex(@"archidekt\.com/decks/(\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex ArchidektUrlRegex();

    [GeneratedRegex(@"moxfield\.com/decks/([A-Za-z0-9_-]+)", RegexOptions.IgnoreCase)]
    private static partial Regex MoxfieldUrlRegex();

    public static async Task<string> FetchAndSaveDeckAsync(
        HttpClient http,
        string deckUrl,
        string decksDirectory,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentException.ThrowIfNullOrWhiteSpace(deckUrl);
        Directory.CreateDirectory(decksDirectory);

        if (ArchidektUrlRegex().Match(deckUrl) is { Success: true } archMatch)
        {
            var json = await http.GetStringAsync($"https://archidekt.com/api/decks/{archMatch.Groups[1].Value}/", ct);
            var (name, content) = FormatArchidektJsonToTxt(json);
            return await WriteDeckFileAsync(decksDirectory, name, content, ct);
        }

        if (MoxfieldUrlRegex().Match(deckUrl) is { Success: true } moxMatch)
        {
            var json = await http.GetStringAsync($"https://api2.moxfield.com/v3/decks/all/{moxMatch.Groups[1].Value}", ct);
            var (name, content) = FormatMoxfieldJsonToTxt(json);
            return await WriteDeckFileAsync(decksDirectory, name, content, ct);
        }

        throw new ArgumentException("URL no soportada. Usa un enlace público de Archidekt o Moxfield.", nameof(deckUrl));
    }

    public static (string DeckName, string TxtContent) FormatArchidektJsonToTxt(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var deckName = root.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString() ?? "archidekt_deck" : "archidekt_deck";
        var commanders = new List<string>();
        var mainboard = new List<string>();

        if (root.TryGetProperty("cards", out var cards) && cards.ValueKind == JsonValueKind.Array)
        {
            foreach (var entry in cards.EnumerateArray())
            {
                var qty = entry.TryGetProperty("quantity", out var q) && q.TryGetInt32(out var qv) ? qv : 1;
                var cardName = ReadNestedCardName(entry);
                if (string.IsNullOrWhiteSpace(cardName)) continue;

                var categories = ReadStringList(entry, "categories");
                if (categories.Any(c => c.Equals("Maybeboard", StringComparison.OrdinalIgnoreCase) || c.Equals("Sideboard", StringComparison.OrdinalIgnoreCase)))
                    continue;

                var line = $"{qty} {cardName}";
                if (categories.Any(c => c.Equals("Commander", StringComparison.OrdinalIgnoreCase))) commanders.Add(line);
                else mainboard.Add(line);
            }
        }

        return (SanitizeFileName(deckName), BuildDeckTxt(commanders, mainboard));
    }

    public static (string DeckName, string TxtContent) FormatMoxfieldJsonToTxt(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var deckName = root.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString() ?? "moxfield_deck" : "moxfield_deck";
        var commanders = ExtractMoxfieldBoard(root, "commanders");
        var mainboard = ExtractMoxfieldBoard(root, "mainboard");
        return (SanitizeFileName(deckName), BuildDeckTxt(commanders, mainboard));
    }

    private static List<string> ExtractMoxfieldBoard(JsonElement root, string boardKey)
    {
        var list = new List<string>();
        JsonElement board = default;
        var found = false;
        if (root.TryGetProperty("boards", out var boards) && boards.TryGetProperty(boardKey, out var bObj))
        {
            board = bObj.TryGetProperty("cards", out var nested) ? nested : bObj;
            found = true;
        }
        else if (root.TryGetProperty(boardKey, out var topBoard))
        {
            board = topBoard;
            found = true;
        }
        if (!found || board.ValueKind != JsonValueKind.Object) return list;

        foreach (var prop in board.EnumerateObject())
        {
            var entry = prop.Value;
            var qty = entry.TryGetProperty("quantity", out var q) && q.TryGetInt32(out var qv) ? qv : 1;
            var name = entry.TryGetProperty("card", out var c) && c.TryGetProperty("name", out var nm) && nm.ValueKind == JsonValueKind.String
                ? nm.GetString()
                : prop.Name;
            if (!string.IsNullOrWhiteSpace(name)) list.Add($"{qty} {name}");
        }

        return list;
    }

    private static string? ReadNestedCardName(JsonElement entry)
    {
        if (!entry.TryGetProperty("card", out var card) || card.ValueKind != JsonValueKind.Object) return null;
        if (card.TryGetProperty("oracleCard", out var oracle) && oracle.TryGetProperty("name", out var oName) && oName.ValueKind == JsonValueKind.String)
            return oName.GetString();
        return card.TryGetProperty("name", out var direct) && direct.ValueKind == JsonValueKind.String ? direct.GetString() : null;
    }

    private static List<string> ReadStringList(JsonElement entry, string propName)
    {
        var list = new List<string>();
        if (!entry.TryGetProperty(propName, out var arr) || arr.ValueKind != JsonValueKind.Array) return list;
        foreach (var item in arr.EnumerateArray())
            if (item.ValueKind == JsonValueKind.String && item.GetString() is { } text) list.Add(text);
        return list;
    }

    private static string BuildDeckTxt(List<string> commanders, List<string> mainboard)
    {
        var sb = new StringBuilder();
        if (commanders.Count > 0)
        {
            sb.AppendLine("Commander");
            foreach (var line in commanders) sb.AppendLine(line);
            sb.AppendLine();
        }
        sb.AppendLine("Deck");
        foreach (var line in mainboard) sb.AppendLine(line);
        return sb.ToString();
    }

    private static string SanitizeFileName(string raw)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(raw.Trim().Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray());
        return string.IsNullOrWhiteSpace(cleaned) ? "imported_deck" : cleaned;
    }

    private static async Task<string> WriteDeckFileAsync(string dir, string deckName, string content, CancellationToken ct)
    {
        var path = Path.Combine(dir, $"{deckName}.txt");
        await File.WriteAllTextAsync(path, content, ct);
        return path;
    }
}
