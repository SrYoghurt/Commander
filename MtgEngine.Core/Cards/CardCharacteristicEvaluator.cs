using MtgEngine.Core.State;

namespace MtgEngine.Core.Cards;

/// <summary>
/// Evaluador puro (CQS) de características efectivas de un permanente en mesa.
/// </summary>
public static class CardCharacteristicEvaluator
{
    private static readonly string[] BasicLandSubtypes = ["Plains", "Island", "Swamp", "Mountain", "Forest"];

    private static readonly (string Name, string OracleClause, string GrantedSubtype)[] GlobalLandTypeGrantors =
    [
        ("Urborg, Tomb of Yawgmoth", "Each land is a Swamp in addition to its other land types.", "Swamp"),
        ("Yavimaya, Cradle of Growth", "Each land is a Forest in addition to its other land types.", "Forest")
    ];

    public static int GetEffectivePower(CardInstance card)
    {
        var basePower = ParseStat(card.Definition.BasePower);
        var plus = card.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne, 0);
        var minus = card.Counters.GetValueOrDefault(CounterType.MinusOneMinusOne, 0);
        return basePower + plus - minus + card.UntilEndOfTurnPowerBonus;
    }

    public static int GetEffectiveToughness(CardInstance card)
    {
        var baseToughness = ParseStat(card.Definition.BaseToughness);
        var plus = card.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne, 0);
        var minus = card.Counters.GetValueOrDefault(CounterType.MinusOneMinusOne, 0);
        return baseToughness + plus - minus + card.UntilEndOfTurnToughnessBonus;
    }

    public static bool HasKeyword(CardInstance card, string keyword) =>
        CardTypeHelper.HasKeyword(card.Definition, keyword)
        || card.UntilEndOfTurnKeywords.Any(k => k.Equals(keyword, StringComparison.OrdinalIgnoreCase));

    public static bool HasKeyword(GameState state, CardInstance card, string keyword)
    {
        if (HasKeyword(card, keyword))
        {
            return true;
        }

        return GetAttachmentKeywords(state, card).Any(k => k.Equals(keyword, StringComparison.OrdinalIgnoreCase));
    }

    public static IReadOnlyList<string> GetEffectiveKeywords(GameState state, CardInstance card)
    {
        var list = new List<string>(card.Definition.Keywords);
        foreach (var kw in card.UntilEndOfTurnKeywords.Concat(GetAttachmentKeywords(state, card)))
        {
            AddUnique(list, kw);
        }

        return list;
    }

    private static IEnumerable<string> GetAttachmentKeywords(GameState state, CardInstance card)
    {
        foreach (var attachmentId in card.Attachments)
        {
            if (!state.Cards.TryGetValue(attachmentId, out var attachment) || attachment.CurrentZone != Zone.Battlefield)
            {
                continue;
            }

            if (attachment.Definition.Name.Equals("Swiftfoot Boots", StringComparison.OrdinalIgnoreCase))
            {
                yield return "Hexproof";
                yield return "Haste";
            }
            else if (attachment.Definition.Name.Equals("Lightning Greaves", StringComparison.OrdinalIgnoreCase))
            {
                yield return "Shroud";
                yield return "Haste";
            }
        }
    }

    public static IReadOnlyList<string> GetEffectiveSubtypes(GameState state, CardInstance card)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(card);

        if (card.CurrentZone != Zone.Battlefield || !CardTypeHelper.IsLand(card.Definition))
        {
            return card.Definition.Subtypes;
        }

        var subtypes = new List<string>(card.Definition.Subtypes);
        foreach (var permanentId in state.Battlefield)
        {
            var grantor = state.GetCard(permanentId);
            ApplyLandTypeGrantor(grantor, card.ControllerId, subtypes);
        }

        return subtypes;
    }

    public static string GetEffectiveTypeLine(GameState state, CardInstance card)
    {
        var effectiveSubtypes = GetEffectiveSubtypes(state, card);
        if (effectiveSubtypes.Count == card.Definition.Subtypes.Count)
        {
            return card.Definition.TypeLine;
        }

        var addedSubtypes = effectiveSubtypes
            .Where(st => !card.Definition.Subtypes.Any(orig => orig.Equals(st, StringComparison.OrdinalIgnoreCase)))
            .ToArray();
        if (addedSubtypes.Length == 0)
        {
            return card.Definition.TypeLine;
        }

        var separator = card.Definition.TypeLine.Contains("—", StringComparison.Ordinal) ? " " : " — ";
        return $"{card.Definition.TypeLine}{separator}{string.Join(" ", addedSubtypes)}";
    }

    private static void ApplyLandTypeGrantor(CardInstance grantor, int targetControllerId, List<string> subtypes)
    {
        foreach (var (name, clause, grantedSubtype) in GlobalLandTypeGrantors)
        {
            if (MatchesCardOrClause(grantor.Definition, name, clause))
            {
                AddSubtypeUnique(subtypes, grantedSubtype);
            }
        }

        if (grantor.ControllerId == targetControllerId && IsEveryBasicLandTypeGrantor(grantor.Definition))
        {
            foreach (var basic in BasicLandSubtypes)
            {
                AddSubtypeUnique(subtypes, basic);
            }
        }
    }

    private static bool IsEveryBasicLandTypeGrantor(CardDefinition def) =>
        MatchesCardOrClause(def, "Dryad of the Ilysian Grove", "Lands you control are every basic land type in addition to their other types.")
        || MatchesCardOrClause(def, "Prismatic Omen", "Lands you control are every basic land type in addition to their other types.");

    private static bool MatchesCardOrClause(CardDefinition def, string cardName, string oracleClause) =>
        def.Name.Equals(cardName, StringComparison.OrdinalIgnoreCase)
        || def.OracleText.Contains(oracleClause, StringComparison.OrdinalIgnoreCase);

    private static void AddSubtypeUnique(List<string> subtypes, string subtype) =>
        AddUnique(subtypes, subtype);

    private static void AddUnique(List<string> items, string value)
    {
        if (!items.Any(existing => existing.Equals(value, StringComparison.OrdinalIgnoreCase)))
        {
            items.Add(value);
        }
    }

    private static int ParseStat(string? value) =>
        int.TryParse(value, out var parsed) ? parsed : 0;
}
