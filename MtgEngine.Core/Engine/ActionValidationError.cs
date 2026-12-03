namespace MtgEngine.Core.Engine;

/// <summary>
/// Rechazo tipado producido por <see cref="ActionValidator"/>: código estable + mensaje legible para el jugador.
/// </summary>
public sealed record ActionValidationError(ActionErrorCode Code, string Message)
{
    /// <summary>
    /// Adapta el resultado <c>string?</c> de un sub-validador a un error tipado (null cuando la validación pasó).
    /// </summary>
    public static ActionValidationError? From(ActionErrorCode code, string? message) =>
        message is null ? null : new ActionValidationError(code, message);
}
