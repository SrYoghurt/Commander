namespace MtgEngine.Core.Mana;

/// <summary>
/// Requisito híbrido que puede pagarse con cualquiera de los colores indicados (ej. {B/G}).
/// </summary>
public sealed record HybridManaRequirement(IReadOnlyList<ManaColor> Options);

/// <summary>
/// Representación estructurada e inmutable de un coste de maná.
/// </summary>
public sealed record ManaCost
{
    public static ManaCost Zero { get; } = new();

    public int Generic { get; init; }
    public int White { get; init; }
    public int Blue { get; init; }
    public int Black { get; init; }
    public int Red { get; init; }
    public int Green { get; init; }
    public int Colorless { get; init; }
    public int XCount { get; init; }
    public IReadOnlyList<HybridManaRequirement> HybridRequirements { get; init; } = [];
    public IReadOnlyList<ManaColor> PhyrexianRequirements { get; init; } = [];

    /// <summary>
    /// Valor de maná base (CMC) ignorando {X}, según la regla 202.3e.
    /// </summary>
    public int ManaValue =>
        Generic + White + Blue + Black + Red + Green + Colorless + HybridRequirements.Count + PhyrexianRequirements.Count;

    public int GetRequiredFixed(ManaColor color) => color switch
    {
        ManaColor.White => White,
        ManaColor.Blue => Blue,
        ManaColor.Black => Black,
        ManaColor.Red => Red,
        ManaColor.Green => Green,
        ManaColor.Colorless => Colorless,
        _ => 0
    };
}
