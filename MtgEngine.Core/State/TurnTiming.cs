namespace MtgEngine.Core.State;

/// <summary>
/// Fases principales de un turno de Magic.
/// </summary>
public enum TurnPhase
{
    Beginning,
    PrecombatMain,
    Combat,
    PostcombatMain,
    Ending
}

/// <summary>
/// Pasos detallados dentro de las fases de un turno.
/// </summary>
public enum TurnStep
{
    Untap,
    Upkeep,
    Draw,
    Main1,
    BeginningOfCombat,
    DeclareAttackers,
    DeclareBlockers,
    CombatDamage,
    EndOfCombat,
    Main2,
    EndStep,
    Cleanup
}
