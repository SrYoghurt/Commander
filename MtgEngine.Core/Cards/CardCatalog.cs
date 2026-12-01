using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;

namespace MtgEngine.Core.Cards;

/// <summary>
/// Índice en memoria de definiciones de cartas cargadas desde cards_pool.json.
/// </summary>
public sealed class CardCatalog
{
    private readonly Dictionary<string, CardDefinition> _byName;
    private readonly Dictionary<string, CardDefinition> _byFoldedName;

    /// <summary>
    /// Crea un catálogo indexado a partir de una colección de definiciones.
    /// </summary>
    public CardCatalog(IReadOnlyList<CardDefinition> cards)
    {
        ArgumentNullException.ThrowIfNull(cards);

        Cards = cards;
        (_byName, _byFoldedName) = BuildLookups(cards);
        Fingerprint = ComputeFingerprint(cards);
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
    /// Huella determinista del catálogo (SHA-256 corto) para validar compatibilidad entre Host y clientes.
    /// </summary>
    public string Fingerprint { get; }

    /// <summary>
    /// Busca una definición por nombre completo, cara frontal o coincidencia normalizada (sin tildes/puntuación).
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

        var frontFace = CardNameNormalizer.ExtractFrontFace(trimmed);
        if (frontFace is not null && _byName.TryGetValue(frontFace, out definition))
        {
            return true;
        }

        foreach (var candidate in CardNameNormalizer.GetFoldedCandidates(trimmed))
        {
            if (_byFoldedName.TryGetValue(candidate, out definition))
            {
                return true;
            }
        }

        definition = null;
        return false;
    }

    private static (Dictionary<string, CardDefinition> Exact, Dictionary<string, CardDefinition> Folded) BuildLookups(
        IReadOnlyList<CardDefinition> cards)
    {
        var exact = new Dictionary<string, CardDefinition>(StringComparer.OrdinalIgnoreCase);
        var folded = new Dictionary<string, CardDefinition>(StringComparer.Ordinal);

        foreach (var card in cards)
        {
            if (string.IsNullOrWhiteSpace(card.Name)) continue;
            var trimmed = card.Name.Trim();
            exact.TryAdd(trimmed, card);
            var key = CardNameNormalizer.Fold(trimmed);
            if (!string.IsNullOrEmpty(key)) folded.TryAdd(key, card);
        }

        foreach (var card in cards)
        {
            var frontFace = CardNameNormalizer.ExtractFrontFace(card.Name);
            if (frontFace is null) continue;
            exact.TryAdd(frontFace, card);
            var frontKey = CardNameNormalizer.Fold(frontFace);
            if (!string.IsNullOrEmpty(frontKey)) folded.TryAdd(frontKey, card);
        }

        return (exact, folded);
    }

    private static string ComputeFingerprint(IReadOnlyList<CardDefinition> cards)
    {
        if (cards.Count == 0)
        {
            return "empty";
        }

        var sortedEntries = cards
            .Select(c => $"{c.Name.Trim()}|{c.OracleId.Trim()}")
            .OrderBy(e => e, StringComparer.OrdinalIgnoreCase);
        var bytes = Encoding.UTF8.GetBytes(string.Join('\n', sortedEntries));
        return Convert.ToHexStringLower(SHA256.HashData(bytes))[..12];
    }
}
