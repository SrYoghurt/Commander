using MtgEngine.Core.Effects;
using MtgEngine.Core.Scripting;

namespace MtgEngine.Core.State;

/// <summary>
/// Efecto autoritativo que se aplica al objetivo seleccionado en una elección de objetivo pendiente.
/// </summary>
public enum TargetChoiceEffectKind
{
    ExilePlayerGraveyard,
    DealDamage,
    DrainLife,
    ExecuteScriptStep,
    CastSpellCopy,
    DoubleCreaturePower,
    RedirectStackTarget,
    LoseLife,
    CreateTokenCopy,
    HazelBrewmasterExileAndFood,
    ExileColoredPermanent,
    GiveControl,
    SetStackTarget,
    ElectroDischarge,
    DoublePowerAsCounters,
    ExileGraveyardLinked,
    GrantTripleGreenMana,
    CastFreeExiledSpell,
    SeasonBuffControlledCreature,
    RootcastTwoCounters,
    RootcastCopyControlledToken,
    RootcastPlayerSquirrelToken,
    RootcastOpponentSacrificeArtifact,
    IchormoonAddCounter,
    OathOfTeferiFlicker,
    ElderspellBoostPlaneswalker,
    NowhereToRunDebuff,
    ArchaeomancerReturn,
    SisterHospitallerReanimate,
    VenserBounce,
    AirbenderExile,
    AirbenderFlicker,
    RaffineConnive,
    BahamutDestroy,
    SzarelPutCounters,
    TillerEngineTap,
    DreadhordeArcanistCast,
    ZealousConscriptsSteal,
    EnchantersBaneChoice,
    KarazikarTap,
    PersistentConstrictorCounter,
    NekoWaifuCastSpell,
    SphinxBoneWandDamage
}

/// <summary>
/// Decisión pendiente de elegir un objetivo (jugador, permanente, carta de cementerio o hechizo en pila).
/// Mantiene IDs de jugadores y objetivos de carta/pila separados para evitar colisiones.
/// </summary>
public sealed record PendingTargetChoice(
    int ChoiceId,
    int PlayerId,
    int SourceInstanceId,
    string SourceName,
    string PromptText,
    TargetKind TargetKind,
    TargetChoiceEffectKind EffectKind,
    int Amount,
    bool IsOptional,
    IReadOnlyList<int> EligiblePlayerIds,
    IReadOnlyList<int> EligibleCardIds,
    StackItem? PendingStackItem = null,
    ScriptStep? PendingScriptStep = null);
