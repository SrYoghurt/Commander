using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Define un disparador automático de un permanente, su condición de disparo y su resolución.
/// </summary>
public sealed record TriggerDefinition(
    string TriggerKey,
    TriggerKind Kind,
    string Label,
    Func<GameState, CardInstance, GameEvent, bool> Matches,
    Action<GameState, StackItem, List<GameEvent>> Resolve,
    Func<GameState, CardInstance, GameEvent, int?>? GetTriggeredPlayerId = null,
    Func<GameState, CardInstance, GameEvent, int>? GetTriggerValue = null,
    Func<GameState, CardInstance, GameEvent, IReadOnlyList<int>>? GetTargetIds = null,
    TargetKind? TargetChoiceKind = null,
    string? TargetChoicePrompt = null,
    Func<GameState, CardInstance, GameEvent, int?>? GetTriggeredPermanentId = null);
