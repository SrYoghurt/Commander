namespace MtgEngine.Core.State;

public sealed record PendingDelayedEffect(
    string TriggerKey,
    int SourceInstanceId,
    int ControllerId,
    int CreatedOnTurnNumber,
    IReadOnlyList<int> CardInstanceIds);