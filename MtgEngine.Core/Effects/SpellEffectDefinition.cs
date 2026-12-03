using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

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
    bool ExileOnResolve = false);
