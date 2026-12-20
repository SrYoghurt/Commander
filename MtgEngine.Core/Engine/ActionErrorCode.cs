namespace MtgEngine.Core.Engine;

/// <summary>
/// Código tipado y estable del motivo por el que el motor rechazó una <see cref="Actions.PlayerAction"/>.
/// Complementa al texto localizado <see cref="ActionExecutionResult.ErrorReason"/>, que puede cambiar libremente.
/// </summary>
public enum ActionErrorCode
{
    None = 0,
    Unspecified = 1,

    // Estado general de la partida y ventanas de decisión
    PlayerNotActive = 10,
    MulliganInProgress = 11,
    PendingCommanderDecision = 12,
    PendingLibrarySearch = 13,
    NotPriorityHolder = 14,
    UnsupportedAction = 15,
    NothingToUndo = 16,
    PendingCardChoice = 17,
    PendingTargetChoice = 18,
    PendingOptionChoice = 19,

    // Turno y timing
    NotActivePlayer = 20,
    StackNotEmpty = 21,
    NotSorceryTiming = 22,

    // Tierras y maná
    LandLimitReached = 30,
    InvalidLandPlay = 31,
    InsufficientLife = 32,
    PermanentNotControlled = 33,
    PermanentAlreadyTapped = 34,
    SummoningSickness = 35,
    CannotProduceMana = 36,

    // Hechizos
    CardNotAvailable = 40,
    NotASpell = 41,
    InvalidXValue = 42,
    InsufficientMana = 43,
    InvalidModes = 44,
    CastRestrictionNotMet = 45,
    InvalidAdditionalCost = 46,
    InvalidTarget = 47,

    // Habilidades, combate y decisiones delegadas
    InvalidAbilityActivation = 50,
    InvalidAttackDeclaration = 51,
    InvalidBlockDeclaration = 52,
    InvalidCommanderChoice = 53,
    InvalidMulliganAction = 54,
    InvalidLibrarySearch = 55,
    InvalidRefereeAction = 56,
    InvalidCardChoice = 57,
    InvalidTargetChoice = 58,
    InvalidOptionChoice = 59,

    // Errores internos controlados (con restauración de snapshot)
    InternalInvariantViolation = 60
}
