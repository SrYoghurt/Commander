using System.Diagnostics.CodeAnalysis;

namespace MtgEngine.Core.Cards;

/// <summary>
/// Índice en memoria de definiciones de cartas cargadas desde cards_pool.json.
/// </summary>
public sealed class CardCatalog
{
    private readonly Dictionary<string, CardDefinition> _byName;

    /// <summary>
    /// Crea un catálogo indexado a partir de una colección de definiciones.
    /// </summary>
    public CardCatalog(IReadOnlyList<CardDefinition> cards)
    {
        ArgumentNullException.ThrowIfNull(cards);

        Cards = cards;
        _byName = BuildLookup(cards);
    }

    /// <summary>
    /// Todas las definiciones registradas en el catálogo.
    /// </summary>
    public IReadOnlyList<CardDefinition> Cards { get; }

    /// <summary>
    /// Cantidad total de definiciones únicas en el catálogo.
    /// </summary>
    public int Count => Cards.Count;

    /// <summary>
    /// Busca una definición por nombre completo o por el nombre de su cara frontal (cartas dobles).
    /// </summary>
    public bool TryGetByName(string cardName, [NotNullWhen(true)] out CardDefinition? definition)
    {
        if (string.IsNullOrWhiteSpace(cardName))
        {
            definition = null;
            return false;
        }

        var trimmed = cardName.Trim();
        if (_byName.TryGetValue(trimmed, out definition))
        {
            return true;
        }

        var frontFace = ExtractFrontFaceName(trimmed);
        if (frontFace is not null && _byName.TryGetValue(frontFace, out definition))
        {
            return true;
        }

        definition = null;
        return false;
    }

    private static Dictionary<string, CardDefinition> BuildLookup(IReadOnlyList<CardDefinition> cards)
    {
        var lookup = new Dictionary<string, CardDefinition>(StringComparer.OrdinalIgnoreCase);

        foreach (var card in cards)
        {
            if (string.IsNullOrWhiteSpace(card.Name))
            {
                continue;
            }

            lookup.TryAdd(card.Name.Trim(), card);
        }

        foreach (var card in cards)
        {
            var frontFace = ExtractFrontFaceName(card.Name);
            if (frontFace is not null)
            {
                lookup.TryAdd(frontFace, card);
            }
        }

        return lookup;
    }

    private static string? ExtractFrontFaceName(string name)
    {
        var separatorIndex = name.IndexOf(" // ", StringComparison.Ordinal);
        if (separatorIndex <= 0)
        {
            return null;
        }

        return name[..separatorIndex].Trim();
    }
}
