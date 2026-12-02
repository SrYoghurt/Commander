using System.Text.Json;

namespace MtgEngine.Core.Cards;

/// <summary>
/// Evalúa reglas oficiales de legalidad de mazos Commander (CQS puro):
/// elegibilidad de comandante, Partner/Background, identidad de color, singleton y banlist.
/// </summary>
public static class CommanderLegalityRules
{
    public static bool CanBeCommander(CardDefinition card)
    {
        ArgumentNullException.ThrowIfNull(card);
        if (CardTypeHelper.IsLegendary(card) && CardTypeHelper.IsCreature(card)) return true;
        return card.OracleText.Contains("can be your commander", StringComparison.OrdinalIgnoreCase);
    }

    public static bool CanBePartnerPair(CardDefinition first, CardDefinition second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        if (IsChooseBackgroundPair(first, second) || IsChooseBackgroundPair(second, first)) return true;
        if (IsPartnerWithMatch(first, second) && IsPartnerWithMatch(second, first)) return true;
        if (HasPlainPartner(first) && HasPlainPartner(second)) return true;
        if (HasFriendsForever(first) && HasFriendsForever(second)) return true;
        return IsDoctorsCompanionPair(first, second) || IsDoctorsCompanionPair(second, first);
    }

    public static bool IsBannedInCommander(CardDefinition card, IReadOnlySet<string>? extraBanlist = null)
    {
        ArgumentNullException.ThrowIfNull(card);
        if (card.CommanderLegality.Equals("banned", StringComparison.OrdinalIgnoreCase)) return true;
        return extraBanlist is not null && extraBanlist.Contains(card.Name);
    }

    public static IReadOnlyList<string> ValidateDeckLegality(
        DeckList deck,
        CardCatalog catalog,
        IReadOnlySet<string>? extraBanlist = null)
    {
        ArgumentNullException.ThrowIfNull(deck);
        ArgumentNullException.ThrowIfNull(catalog);

        var issues = new List<string>();
        var commanders = ResolveKnownCommanders(deck, catalog);
        ValidateCommanders(commanders, issues);

        var allowedColors = commanders
            .SelectMany(c => c.ColorIdentity)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var countsByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in deck.Commanders.Concat(deck.Mainboard))
        {
            if (!catalog.TryGetByName(entry.CardName, out var def)) continue;

            if (IsBannedInCommander(def, extraBanlist))
                issues.Add($"Carta prohibida en Commander: {def.Name}.");

            if (commanders.Count > 0 && def.ColorIdentity.Any(c => !allowedColors.Contains(c)))
                issues.Add($"Fuera de identidad de color del comandante: {def.Name}.");

            countsByName[def.Name] = countsByName.GetValueOrDefault(def.Name) + entry.Quantity;
            if (countsByName[def.Name] > 1 && !AllowsMultipleCopies(def))
                issues.Add($"Violación singleton (>1 copia): {def.Name}.");
        }

        return issues.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    /// <summary>
    /// Carga nombres prohibidos desde un arreglo JSON simple o un objeto { "banned": [...] } (formato MTGJSON/personalizado).
    /// </summary>
    public static HashSet<string> ParseBanlistJson(string json)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(json)) return set;

        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var array = root.ValueKind == JsonValueKind.Array
            ? root
            : root.TryGetProperty("banned", out var b) && b.ValueKind == JsonValueKind.Array ? b : default;

        if (array.ValueKind != JsonValueKind.Array) return set;
        foreach (var item in array.EnumerateArray())
            if (item.ValueKind == JsonValueKind.String && item.GetString() is { Length: > 0 } name) set.Add(name);
        return set;
    }

    private static List<CardDefinition> ResolveKnownCommanders(DeckList deck, CardCatalog catalog)
    {
        var list = new List<CardDefinition>();
        foreach (var entry in deck.Commanders)
            if (catalog.TryGetByName(entry.CardName, out var def)) list.Add(def);
        return list;
    }

    private static void ValidateCommanders(List<CardDefinition> commanders, List<string> issues)
    {
        if (commanders.Count == 0) return;
        if (commanders.Count > 2) { issues.Add("Un mazo Commander puede tener como máximo 2 comandantes."); return; }

        if (commanders.Count == 1)
        {
            if (!CanBeCommander(commanders[0])) issues.Add($"{commanders[0].Name} no es un comandante legal.");
            return;
        }

        if (!CanBePartnerPair(commanders[0], commanders[1]))
            issues.Add($"{commanders[0].Name} y {commanders[1].Name} no forman una pareja Partner/Background válida.");
    }

    private static bool AllowsMultipleCopies(CardDefinition def) =>
        (CardTypeHelper.IsLand(def) && def.Supertypes.Any(s => s.Equals("Basic", StringComparison.OrdinalIgnoreCase)))
        || def.OracleText.Contains("A deck can have any number of cards named", StringComparison.OrdinalIgnoreCase);

    private static bool HasPlainPartner(CardDefinition card) =>
        CanBeCommander(card)
        && card.Keywords.Any(k => k.Equals("Partner", StringComparison.OrdinalIgnoreCase))
        && !card.OracleText.Contains("Partner with ", StringComparison.OrdinalIgnoreCase);

    private static bool IsPartnerWithMatch(CardDefinition first, CardDefinition second) =>
        CanBeCommander(first)
        && first.OracleText.Contains($"Partner with {second.Name}", StringComparison.OrdinalIgnoreCase);

    private static bool IsChooseBackgroundPair(CardDefinition commander, CardDefinition background) =>
        CanBeCommander(commander)
        && (commander.OracleText.Contains("Choose a Background", StringComparison.OrdinalIgnoreCase)
            || commander.Keywords.Any(k => k.Equals("Choose a Background", StringComparison.OrdinalIgnoreCase)))
        && CardTypeHelper.IsLegendary(background)
        && background.Subtypes.Any(s => s.Equals("Background", StringComparison.OrdinalIgnoreCase));

    private static bool HasFriendsForever(CardDefinition card) =>
        CanBeCommander(card)
        && (card.OracleText.Contains("Friends forever", StringComparison.OrdinalIgnoreCase)
            || card.Keywords.Any(k => k.Equals("Friends forever", StringComparison.OrdinalIgnoreCase)));

    private static bool IsDoctorsCompanionPair(CardDefinition doctor, CardDefinition companion) =>
        CanBeCommander(doctor)
        && doctor.Subtypes.Any(s => s.Equals("Time Lord", StringComparison.OrdinalIgnoreCase))
        && doctor.Subtypes.Any(s => s.Equals("Doctor", StringComparison.OrdinalIgnoreCase))
        && CanBeCommander(companion)
        && (companion.OracleText.Contains("Doctor's companion", StringComparison.OrdinalIgnoreCase)
            || companion.Keywords.Any(k => k.Equals("Doctor's companion", StringComparison.OrdinalIgnoreCase)));
}
