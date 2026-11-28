using MtgEngine.Core.Events;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Resultado tipado al procesar una <see cref="Actions.PlayerAction"/> en el motor.
/// </summary>
public sealed record ActionExecutionResult(
    bool IsSuccess,
    string? ErrorReason,
    IReadOnlyList<GameEvent> Events)
{
    public static ActionExecutionResult Ok(IReadOnlyList<GameEvent> events) =>
        new(true, null, events);

    public static ActionExecutionResult Fail(string reason) =>
        new(false, reason, []);
}
