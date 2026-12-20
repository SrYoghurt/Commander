using System.Diagnostics.CodeAnalysis;

namespace MtgEngine.Core.Cards;

/// <summary>
/// Índice normalizado basado en <see cref="CardNameNormalizer"/> para resolver nombres de carta
/// con tolerancia a tildes, puntuación, prefijos "A-", separadores split y cara frontal de doble cara.
/// </summary>
public static class RegistryNameIndex
{
    public static Dictionary<string, TValue> Build<TValue>(IReadOnlyDictionary<string, TValue> source)
    {
        var index = new Dictionary<string, TValue>(source.Count, StringComparer.Ordinal);
        foreach (var (name, value) in source)
        {
            var folded = CardNameNormalizer.Fold(name);
            if (!string.IsNullOrEmpty(folded))
            {
                index.TryAdd(folded, value);
            }
        }

        return index;
    }

    public static bool TryGetValue<TValue>(
        IReadOnlyDictionary<string, TValue> exactRegistry,
        IReadOnlyDictionary<string, TValue> normalizedIndex,
        string cardName,
        [NotNullWhen(true)] out TValue? value)
    {
        if (exactRegistry.TryGetValue(cardName, out value) && value is not null)
        {
            return true;
        }

        foreach (var candidate in CardNameNormalizer.GetFoldedCandidates(cardName))
        {
            if (normalizedIndex.TryGetValue(candidate, out value) && value is not null)
            {
                return true;
            }
        }

        value = default;
        return false;
    }
}
