namespace MtgEngine.Core.Mana;

/// <summary>
/// Paso individual de giro sugerido por el auto-tapper autoritativo.
/// </summary>
public sealed record AutoTapStep(int PermanentId, ManaColor ChosenColor);

/// <summary>
/// Plan puro (CQS) de fuentes a girar para pagar un coste efectivo sin mutar <see cref="MtgEngine.Core.State.GameState"/>.
/// </summary>
public sealed record AutoTapPlan(bool CanAfford, IReadOnlyList<AutoTapStep> Taps, int LifeCost)
{
    public static AutoTapPlan CannotAfford { get; } = new(false, [], 0);
}
