using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Ranura declarativa de objetivo para hechizos multi-objetivo (fijos o "hasta X objetivos").
/// </summary>
public sealed record TargetSlotDefinition(
    TargetKind Kind,
    string Prompt,
    Func<GameState, int, int, string?>? ExtraCheck = null,
    bool UpToX = false);

/// <summary>
/// Define el tipo de objetivo y la estrategia de resolución de un hechizo registrado.
/// </summary>
public sealed record SpellEffectDefinition(
    TargetKind TargetKind,
    string TargetPrompt,
    Action<GameState, StackItem, List<GameEvent>> Resolve,
    Func<GameState, int, int, string?>? ExtraTargetCheck = null,
    Func<GameState, int, int, string?>? ExtraCastCheck = null,
    SpellAdditionalCostKind AdditionalCost = SpellAdditionalCostKind.None,
    IReadOnlyList<SpellModeDefinition>? Modes = null,
    bool ExileOnResolve = false,
    IReadOnlyList<TargetSlotDefinition>? TargetSlots = null,
    bool AllowMultipleModes = false,
    TargetKind? KickedTargetKind = null,
    IReadOnlyList<TargetSlotDefinition>? GiftTargetSlots = null,
    SpellAlternativeCostDefinition? AlternativeCost = null,
    int LifeCostPerX = 0,
    bool AllowMultipleModesIfControlsCommander = false,
    bool AllowTwoModesIfControlsWizard = false);
