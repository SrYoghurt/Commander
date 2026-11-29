namespace MtgEngine.Core.Cards;

/// <summary>
/// Definición estática e inmutable de la cara posterior (o secundaria) de una carta de doble cara.
/// </summary>
public sealed record CardFaceDefinition
{
    public required string Name { get; init; }
    public string ManaCost { get; init; } = string.Empty;
    public string TypeLine { get; init; } = string.Empty;
    public IReadOnlyList<string> Types { get; init; } = [];
    public IReadOnlyList<string> Supertypes { get; init; } = [];
    public IReadOnlyList<string> Subtypes { get; init; } = [];
    public string? BasePower { get; init; }
    public string? BaseToughness { get; init; }
    public string? BaseLoyalty { get; init; }
    public string OracleText { get; init; } = string.Empty;
    public IReadOnlyList<string> Keywords { get; init; } = [];
    public string ImagePath { get; init; } = string.Empty;
}
