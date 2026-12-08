using System.Text.Json;
using MtgEngine.Core.Cards;

namespace ScryfallImporter;

/// <summary>
/// Filtra por streaming el archivo Oracle Cards de Scryfall conservando solo las cartas usadas en los mazos.
/// </summary>
public sealed class BulkCardsFilter
{
    private static readonly HashSet<string> ExcludedLayouts = new(StringComparer.OrdinalIgnoreCase)
    {
        "art_series",
        "token",
        "double_faced_token",
        "emblem"
    };

    /// <summary>
    /// Filtra un stream JSON de Scryfall Oracle Cards y retorna las cartas coincidentes y las faltantes.
    /// </summary>
    public async Task<BulkFilterResult> FilterAsync(
        Stream bulkJsonStream,
        IReadOnlyCollection<string> requestedCardNames,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bulkJsonStream);
        ArgumentNullException.ThrowIfNull(requestedCardNames);

        var pending = BuildPendingLookup(requestedCardNames);
        if (pending.Count == 0)
        {
            return new BulkFilterResult([], []);
        }

        var matched = new List<MatchedScryfallCard>();
        if (IsJsonArrayStream(bulkJsonStream))
        {
            await FilterJsonArrayAsync(bulkJsonStream, pending, matched, cancellationToken);
        }
        else
        {
            await FilterJsonLinesAsync(bulkJsonStream, pending, matched, cancellationToken);
        }

        var sortedMatched = matched
            .OrderBy(card => card.Definition.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var missing = pending.Values
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return new BulkFilterResult(sortedMatched, missing);
    }

    private static bool IsJsonArrayStream(Stream stream)
    {
        if (!stream.CanSeek)
        {
            return true;
        }

        var originalPosition = stream.Position;
        int currentByte;
        while ((currentByte = stream.ReadByte()) != -1)
        {
            if (currentByte is ' ' or '\t' or '\r' or '\n')
            {
                continue;
            }

            stream.Position = originalPosition;
            return currentByte == '[';
        }

        stream.Position = originalPosition;
        return true;
    }

    private static async Task FilterJsonArrayAsync(
        Stream bulkJsonStream,
        Dictionary<string, string> pending,
        List<MatchedScryfallCard> matched,
        CancellationToken cancellationToken)
    {
        await foreach (var element in JsonSerializer.DeserializeAsyncEnumerable<JsonElement>(
            bulkJsonStream, cancellationToken: cancellationToken))
        {
            TryMatchElement(element, pending, matched);
            if (pending.Count == 0)
            {
                break;
            }
        }
    }

    private static async Task FilterJsonLinesAsync(
        Stream bulkJsonStream,
        Dictionary<string, string> pending,
        List<MatchedScryfallCard> matched,
        CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(bulkJsonStream, leaveOpen: true);
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            using var document = JsonDocument.Parse(line);
            TryMatchElement(document.RootElement, pending, matched);
            if (pending.Count == 0)
            {
                break;
            }
        }
    }

    private static Dictionary<string, string> BuildPendingLookup(IReadOnlyCollection<string> requestedNames)
    {
        var lookup = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var rawName in requestedNames)
        {
            var trimmed = rawName.Trim();
            var folded = CardNameNormalizer.Fold(trimmed);
            if (!string.IsNullOrEmpty(folded))
            {
                lookup.TryAdd(folded, trimmed);
            }
        }

        return lookup;
    }

    private static void TryMatchElement(
        JsonElement element,
        Dictionary<string, string> pending,
        List<MatchedScryfallCard> matched)
    {
        if (element.ValueKind != JsonValueKind.Object || IsExcludedCard(element))
        {
            return;
        }

        if (!element.TryGetProperty("name", out var nameProp) || nameProp.ValueKind != JsonValueKind.String)
        {
            return;
        }

        var fullName = nameProp.GetString();
        if (string.IsNullOrWhiteSpace(fullName))
        {
            return;
        }

        var matchedKeys = FindMatchedKeys(fullName, pending);
        if (matchedKeys.Count == 0)
        {
            return;
        }

        foreach (var matchedKey in matchedKeys)
        {
            pending.Remove(matchedKey);
        }

        matched.Add(ScryfallCardMapper.Map(element));
    }

    private static bool IsExcludedCard(JsonElement element)
    {
        if (!element.TryGetProperty("layout", out var layoutProp) || layoutProp.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        var layout = layoutProp.GetString();
        return !string.IsNullOrWhiteSpace(layout) && ExcludedLayouts.Contains(layout);
    }

    private static IReadOnlyList<string> FindMatchedKeys(string fullName, Dictionary<string, string> pending)
    {
        var matchedKeys = new List<string>();
        foreach (var candidate in CardNameNormalizer.GetFoldedCandidates(fullName))
        {
            if (pending.ContainsKey(candidate))
            {
                matchedKeys.Add(candidate);
            }
        }

        return matchedKeys;
    }
}
