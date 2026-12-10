using MtgEngine.Core.State;

namespace MtgEngine.Core.Cards;

/// <summary>
/// Resuelve de forma pura (CQS) las características de la cara activa (frontal o transformada) de una <see cref="CardInstance"/>.
/// </summary>
public static class CardFaceHelper
{
    public static CardFaceDefinition? ActiveBack(CardInstance card) =>
        card.IsTransformed ? card.Definition.BackFace : null;

    public static string GetName(CardInstance card) =>
        ActiveBack(card)?.Name ?? card.Definition.Name;

    public static string GetDisplayName(CardInstance card) =>
        ActiveBack(card)?.Name ?? (card.Definition.BackFace is null
            ? card.Definition.Name
            : GetFrontFacePart(card.Definition.Name));

    public static string GetTypeLine(CardInstance card) =>
        ActiveBack(card)?.TypeLine ?? GetFrontFaceTypeLine(card.Definition);

    public static string GetFrontFaceTypeLine(CardDefinition definition) =>
        definition.BackFace is null ? definition.TypeLine : GetFrontFacePart(definition.TypeLine);

    public static string GetFrontFaceOracleText(CardDefinition definition) =>
        definition.BackFace is null ? definition.OracleText : GetFrontFacePart(definition.OracleText);

    public static IReadOnlyList<string> GetTypes(CardInstance card) =>
        ActiveBack(card)?.Types ?? card.Definition.Types;

    public static IReadOnlyList<string> GetSupertypes(CardInstance card) =>
        ActiveBack(card)?.Supertypes ?? card.Definition.Supertypes;

    public static IReadOnlyList<string> GetSubtypes(CardInstance card) =>
        ActiveBack(card)?.Subtypes ?? card.Definition.Subtypes;

    public static string? GetBasePower(CardInstance card) =>
        ActiveBack(card) is { } b ? b.BasePower : card.Definition.BasePower;

    public static string? GetBaseToughness(CardInstance card) =>
        ActiveBack(card) is { } b ? b.BaseToughness : card.Definition.BaseToughness;

    public static string? GetBaseLoyalty(CardInstance card) =>
        ActiveBack(card) is { } b ? b.BaseLoyalty : card.Definition.BaseLoyalty;

    public static string GetOracleText(CardInstance card) =>
        ActiveBack(card)?.OracleText ?? GetFrontFaceOracleText(card.Definition);

    public static IReadOnlyList<string> GetKeywords(CardInstance card) =>
        ActiveBack(card)?.Keywords ?? card.Definition.Keywords;

    public static string GetImagePath(CardInstance card) =>
        ActiveBack(card) is { } b && !string.IsNullOrWhiteSpace(b.ImagePath)
            ? b.ImagePath
            : card.Definition.ImagePath;

    public static bool HasType(CardInstance card, string typeName) =>
        GetTypes(card).Any(t => t.Equals(typeName, StringComparison.OrdinalIgnoreCase))
        || GetTypeLine(card).Contains(typeName, StringComparison.OrdinalIgnoreCase);

    public static bool IsCreature(CardInstance card) => HasType(card, "Creature");
    public static bool IsLand(CardInstance card) => HasType(card, "Land");
    public static bool IsPlaneswalker(CardInstance card) => HasType(card, "Planeswalker");

    public static bool IsLegendary(CardInstance card) =>
        GetSupertypes(card).Any(s => s.Equals("Legendary", StringComparison.OrdinalIgnoreCase))
        || GetTypeLine(card).Contains("Legendary", StringComparison.OrdinalIgnoreCase);

    public static bool CanPlayBackFaceAsLand(CardDefinition definition) =>
        definition.Layout.Equals("modal_dfc", StringComparison.OrdinalIgnoreCase)
        && definition.BackFace is not null
        && CardTypeHelper.HasType(definition.BackFace, "Land");

    private static string GetFrontFacePart(string value)
    {
        var separatorIndex = value.IndexOf("//", StringComparison.Ordinal);
        return separatorIndex < 0 ? value.Trim() : value[..separatorIndex].Trim();
    }
}
