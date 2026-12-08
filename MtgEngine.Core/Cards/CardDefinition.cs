namespace MtgEngine.Core.Cards;

/// <summary>
/// Definición estática e inmutable de una carta impresa proveniente de Scryfall.
/// </summary>
public sealed record CardDefinition
{
    public required string OracleId { get; init; }
    public required string ScryfallId { get; init; }
    public required string Name { get; init; }
    public string ManaCost { get; init; } = string.Empty;
    public decimal ManaValue { get; init; }
    public string TypeLine { get; init; } = string.Empty;
    public IReadOnlyList<string> Types { get; init; } = [];
    public IReadOnlyList<string> Supertypes { get; init; } = [];
    public IReadOnlyList<string> Subtypes { get; init; } = [];
    public string? BasePower { get; init; }
    public string? BaseToughness { get; init; }
    public string? BaseLoyalty { get; init; }
    public IReadOnlyList<string>? Colors { get; init; }
    public IReadOnlyList<string> ColorIdentity { get; init; } = [];
    public string OracleText { get; init; } = string.Empty;
    public IReadOnlyList<string> Keywords { get; init; } = [];
    public string ImagePath { get; init; } = string.Empty;
    public string Layout { get; init; } = "normal";
    public string CommanderLegality { get; init; } = "legal";
    public CardFaceDefinition? BackFace { get; init; }
}
