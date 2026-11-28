namespace MtgEngine.Core.State;

/// <summary>
/// Elemento en espera dentro de la pila LIFO (hechizo o habilidad activada/disparada).
/// </summary>
public sealed record StackItem
{
    public required int StackItemId { get; init; }
    public required int SourceInstanceId { get; init; }
    public required int ControllerId { get; init; }
    public bool IsSpell { get; init; } = true;
    public int? AbilityIndex { get; init; }
    public IReadOnlyList<int> TargetIds { get; init; } = [];
    public IReadOnlyList<int> SelectedModes { get; init; } = [];
    public int XValue { get; init; }
}
