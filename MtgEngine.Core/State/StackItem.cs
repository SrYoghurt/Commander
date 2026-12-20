using MtgEngine.Core.Actions;
using MtgEngine.Core.Mana;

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
    public bool IsCopy { get; init; }
    public bool IsHandAbility { get; init; }
    public bool IsGrantedFoodAbility { get; init; }
    public bool WasCastOutsideSorceryWindow { get; init; }
    public int? AbilityIndex { get; init; }
    public string? TriggerKey { get; init; }
    public string? DisplayLabel { get; init; }
    public int TriggerValue { get; init; }
    public int? TriggeredPlayerId { get; init; }
    public int? TriggeredPermanentId { get; init; }
    public IReadOnlyList<int> TargetIds { get; init; } = [];
    public IReadOnlyList<int> SelectedModes { get; init; } = [];
    public int XValue { get; init; }
    public int ManaSpent { get; init; }
    public ManaColor? ManaChoice { get; init; }
    public CastOptionKind CastOption { get; init; } = CastOptionKind.Normal;
    public int KickerCount { get; init; }
    public IReadOnlyList<int> ConvokedCreatureIds { get; init; } = [];
    public int? GiftRecipientPlayerId { get; init; }
    public Zone CastFromZone { get; init; } = Zone.Hand;

    public Zone GetZoneWhenLeavingStack(Zone intendedDestination) => CastOption switch
    {
        CastOptionKind.Flashback => Zone.Exile,
        CastOptionKind.Escape when intendedDestination == Zone.Graveyard => Zone.Exile,
        _ => intendedDestination
    };

    /// <summary>
    /// Valor de maná del permanente sacrificado como coste adicional del hechizo (ej. Eldritch Evolution).
    /// </summary>
    public int SacrificedManaValue { get; init; }
    public int SacrificedPower { get; init; }

    /// <summary>
    /// Indica si el coste adicional del hechizo descartó una carta que no es tierra (ej. Grab the Prize).
    /// </summary>
    public bool DiscardedNonlandCard { get; init; }
}
