namespace MtgEngine.Core.State;

/// <summary>
/// Decisión pendiente de reemplazo de Comandante (Regla 903.9) al moverse a cementerio o exilio.
/// </summary>
public sealed record PendingCommanderReplacement(int PlayerId, int CardInstanceId, Zone FromZone);
