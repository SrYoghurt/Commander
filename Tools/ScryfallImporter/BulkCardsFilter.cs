using System.Text.Json;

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
        await foreach (var element in JsonSerializer.DeserializeAsyncEnumerable<JsonElement>(
            bulkJsonStream, cancellationToken: cancellationToken))
        {
            TryMatchElement(element, pending, matched);
            if (pending.Count == 0)
            {
                break;
            }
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

    private static Dictionary<string, string> BuildPendingLookup(IReadOnlyCollection<string> requestedNames)
    {
        var lookup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var rawName in requestedNames)
        {
            var trimmed = rawName.Trim();
            if (!string.IsNullOrWhiteSpace(trimmed))
            {
                lookup.TryAdd(trimmed, trimmed);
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

        var matchedKey = FindMatchedKey(fullName, pending);
        if (matchedKey is null)
        {
            return;
        }

        pending.Remove(matchedKey);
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

    private static string? FindMatchedKey(string fullName, Dictionary<string, string> pending)
    {
        if (pending.ContainsKey(fullName))
        {
            return fullName;
        }

        var separatorIndex = fullName.IndexOf(" // ", StringComparison.Ordinal);
        if (separatorIndex <= 0)
        {
            return null;
        }

        var frontName = fullName[..separatorIndex].Trim();
        return pending.ContainsKey(frontName) ? frontName : null;
    }
}
