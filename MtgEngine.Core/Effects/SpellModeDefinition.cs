using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Define un modo individual de un hechizo modal junto con su objetivo y resolución.
/// </summary>
public sealed record SpellModeDefinition(
    string Label,
    TargetKind TargetKind,
    string TargetPrompt,
    Action<GameState, StackItem, List<GameEvent>> Resolve,
    Func<GameState, int, int, string?>? ExtraTargetCheck = null,
    string AdditionalManaCost = "");
