namespace MtgEngine.Core.Effects;

/// <summary>
/// Categorías de disparo automático soportadas por el motor de triggers (Nivel 4).
/// </summary>
public enum TriggerKind
{
    EntersBattlefield = 0,
    Dies = 1,
    Sacrificed = 2,
    Attacks = 3,
    SpellCast = 4,
    Upkeep = 5,
    EndStep = 6,
    Landfall = 7,
    OpponentLostLife = 8,
    LandToGraveyard = 9,
    CombatDamageToPlayer = 10,
    PrecombatMain = 11,
    CardDrawn = 12,
    BeginningOfCombat = 13,
    DamageDealt = 14,
    LandTappedForMana = 15,
    Targeted = 16,
    SpellCountered = 17,
    CountersAdded = 18,
    CardLeftGraveyard = 19,
    CreatureToGraveyard = 20,
    Blocks = 21,
    CardPlayedFromExile = 22,
    LeavesBattlefield = 23,
    ManaExpended = 24,
    DrawStep = 25
}
