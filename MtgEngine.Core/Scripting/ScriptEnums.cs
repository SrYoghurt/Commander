namespace MtgEngine.Core.Scripting;

/// <summary>
/// Verbos ejecutables soportados por el intérprete declarativo de scripts de cartas.
/// </summary>
public enum ScriptVerb
{
    DealDamage,
    DamageAllCreatures,
    DamageAllMatching,
    DestroyTarget,
    DestroyAllCreatures,
    DestroyAllMatching,
    ExileTarget,
    ExileFromGraveyard,
    ExilePlayerGraveyard,
    ExileAllMatching,
    BounceTarget,
    BounceSpellOnStack,
    BounceAllMatching,
    TuckTarget,
    CounterSpell,
    DrawCards,
    GainLife,
    LoseLife,
    AddMana,
    MillCards,
    PumpTarget,
    PumpAll,
    PutPlusOneCounter,
    PutCounter,
    CreateToken,
    SearchLibrary,
    UntapLands,
    UntapPermanent,
    UntapAll,
    TapPermanent,
    DiscardCards,
    ReanimateTarget,
    RegrowthTarget,
    ReturnAllLandsFromGraveyard,
    PutLandFromHand,
    FightTarget,
    DigTopToHand,
    DigUntil,
    SacrificeSelf,
    SacrificePermanent,
    GainControlTarget,
    CopyPermanent,
    CopySpell,
    Scry,
    Surveil,
    RegenerateTarget,
    AddExtraTurn,
    AnimateSelf
}

/// <summary>
/// Fórmula dinámica para resolver valores "X" en scripts Forge en tiempo de ejecución.
/// </summary>
public enum ScriptDynamicAmount
{
    Fixed,
    ControlledCreatures,
    ControlledLands,
    ControlledSubtype,
    SourcePower,
    SourceCounters,
    TriggeredCardPower,
    TriggeredSpellManaValue,
    TriggeredAmount,
    XPaid,
    DoubleCurrentStats,
    DoubleCurrentPower,
    TotalCommanderCastCount
}

/// <summary>
/// Filtro de permanentes para efectos masivos (PumpAll, DestroyAllMatching, UntapAll, DamageAllMatching).
/// </summary>
public enum ScriptPermanentFilter
{
    Any,
    Creature,
    ControlledCreature,
    NonElementalCreature,
    Artifact,
    Enchantment,
    ArtifactOrEnchantment,
    NonlandPermanent,
    Land,
    ControlledLand,
    ControlledPermanent
}

/// <summary>
/// Alcance de jugador para disparadores declarativos.
/// </summary>
public enum TriggerPlayerScope
{
    Any,
    You,
    Opponent
}

/// <summary>
/// Filtro de carta o permanente para disparadores declarativos.
/// </summary>
public enum TriggerCardFilter
{
    Any,
    Self,
    Creature,
    OtherCreature,
    Land,
    TappedPermanent,
    TappedLand,
    InstantOrSorcery,
    NonCreature,
    NonTokenPermanent,
    Subtype
}
