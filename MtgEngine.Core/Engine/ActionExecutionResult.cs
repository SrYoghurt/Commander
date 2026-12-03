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
    /// <summary>
    /// Código estable del rechazo (<see cref="ActionErrorCode.None"/> cuando la acción tuvo éxito).
    /// </summary>
    public ActionErrorCode ErrorCode { get; init; }

    public static ActionExecutionResult Ok(IReadOnlyList<GameEvent> events) =>
        new(true, null, events);

    public static ActionExecutionResult Fail(string reason) =>
        Fail(ActionErrorCode.Unspecified, reason);

    public static ActionExecutionResult Fail(ActionErrorCode code, string reason) =>
        new(false, reason, []) { ErrorCode = code };

    public static ActionExecutionResult Fail(ActionValidationError error) =>
        Fail(error.Code, error.Message);
}
