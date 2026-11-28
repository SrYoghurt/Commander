using MtgEngine.Core.Mana;

namespace MtgEngine.Core.Actions;

/// <summary>
/// Contrato base e inmutable para toda intención enviada por un jugador al motor.
/// </summary>
public abstract record PlayerAction(int PlayerId);

public sealed record PassPriorityAction(int PlayerId) : PlayerAction(PlayerId);

public sealed record ToggleAutoPassTurnAction(int PlayerId, bool Enabled) : PlayerAction(PlayerId);

public sealed record PlayLandAction(int PlayerId, int CardInstanceId) : PlayerAction(PlayerId);

public sealed record TapPermanentForManaAction(
    int PlayerId,
    int PermanentId,
    ManaColor ManaChoice) : PlayerAction(PlayerId);

public sealed record CastSpellAction(
    int PlayerId,
    int CardInstanceId,
    IReadOnlyList<int>? TargetIds = null,
    IReadOnlyList<int>? SelectedModes = null,
    int XValue = 0) : PlayerAction(PlayerId);

public sealed record DeclareAttackersAction(
    int PlayerId,
    IReadOnlyDictionary<int, int> AttackerToDefenderMap) : PlayerAction(PlayerId);

public sealed record DeclareBlockersAction(
    int PlayerId,
    IReadOnlyDictionary<int, int> BlockerToAttackerMap) : PlayerAction(PlayerId);

public sealed record ChooseCommanderZoneReplacementAction(
    int PlayerId,
    int CardInstanceId,
    bool MoveToCommandZone) : PlayerAction(PlayerId);
