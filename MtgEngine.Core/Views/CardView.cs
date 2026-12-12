using MtgEngine.Core.Effects;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Core.Actions;

namespace MtgEngine.Core.Views;

/// <summary>
/// Proyección de una habilidad activada disponible sobre un permanente en mesa.
/// </summary>
public sealed record ActivatedAbilityView(
    int AbilityIndex,
    string Label,
    TargetKind RequiredTargetKind,
    bool RequiresManaColorChoice,
    bool CanActivateNow,
    int DiscardFromHandCount = 0,
    bool DiscardLandOnly = false,
    string? SacrificeControlledType = null,
    bool SacrificeCannotBeSelf = false,
    int SacrificeControlledCount = 1,
    bool ForageCost = false,
    int ManaChoiceCount = 1,
    bool UsesManaChoiceDistribution = false,
    string? TapControlledTypeCost = null,
    int TapControlledTypeCount = 1);

public sealed record SpellModeView(
    int ModeIndex,
    string Label,
    TargetKind RequiredTargetKind);

public sealed record CardFaceView(
    string Name,
    string ManaCost,
    string TypeLine,
    string OracleText,
    int EffectivePower,
    int EffectiveToughness,
    string ImagePath);

public sealed record GraveyardCastPermissionView(
    string SourceName,
    CastOptionKind CastOption,
    SpellAdditionalCostKind AdditionalCost = SpellAdditionalCostKind.None);

/// <summary>
/// Proyección visual segura de una carta visible para un jugador.
/// </summary>
public sealed record CardView
{
    public required int InstanceId { get; init; }
    public required string Name { get; init; }
    public string ManaCost { get; init; } = string.Empty;
    public decimal ManaValue { get; init; }
    public IReadOnlyList<string> Colors { get; init; } = [];
    public string TypeLine { get; init; } = string.Empty;
    public string OracleText { get; init; } = string.Empty;
    public string ImagePath { get; init; } = string.Empty;
    public int OwnerId { get; init; }
    public int ControllerId { get; init; }
    public Zone CurrentZone { get; init; }
    public bool IsCommander { get; init; }
    public bool IsToken { get; init; }
    public bool IsTapped { get; init; }
    public bool HasSummoningSickness { get; init; }
    public bool HasStaticAbilities { get; init; }
    public IReadOnlyList<int> AffectedByContinuousEffectIds { get; init; } = [];
    public int DamageMarked { get; init; }
    public int EffectivePower { get; init; }
    public int EffectiveToughness { get; init; }
    public IReadOnlyDictionary<CounterType, int> Counters { get; init; } = new Dictionary<CounterType, int>();
    public IReadOnlyList<string> Keywords { get; init; } = [];
    public int? AttachedToId { get; init; }
    public IReadOnlyList<ManaColor> AvailableTapManaColors { get; init; } = [];
    public IReadOnlyList<ActivatedAbilityView> AvailableAbilities { get; init; } = [];
    public IReadOnlyList<ActivatedAbilityView> AvailableHandAbilities { get; init; } = [];
    public TargetKind RequiredTargetKind { get; init; }
    public SpellAdditionalCostKind RequiredAdditionalCost { get; init; }
    public SpellAlternativeCostDefinition? AlternativeCost { get; init; }
    public int XCount { get; init; }
    public int MaxAffordableX { get; init; }
    public bool HasKicker { get; init; }
    public bool IsMultikicker { get; init; }
    public string KickerCostText { get; init; } = string.Empty;
    public int MaxAffordableKicker { get; init; }
    public TargetKind? KickedTargetKind { get; init; }
    public bool CanAffordWithAutoTap { get; init; }
    public IReadOnlyList<int> AutoTapPreviewIds { get; init; } = [];
    public IReadOnlyList<SpellModeView> AvailableModes { get; init; } = [];
    public bool HasOptionalPayLifeOnEnter { get; init; }
    public bool IsTransformed { get; init; }
    public bool CanPlayBackFaceAsLand { get; init; }
    public CardFaceView? BackFace { get; init; }
    public IReadOnlyList<string> GraveyardLandPlayPermissionSources { get; init; } = [];
    public bool CanCastWithFlashbackFromGraveyard { get; init; }
    public IReadOnlyList<GraveyardCastPermissionView> GraveyardCastPermissions { get; init; } = [];
    public bool HasPrototype { get; init; }
    public string PrototypeCostText { get; init; } = string.Empty;
    public string PrototypeStatsText { get; init; } = string.Empty;
    public bool CanAffordPrototypeWithAutoTap { get; init; }
    public bool HasImpending { get; init; }
    public string ImpendingCostText { get; init; } = string.Empty;
    public int ImpendingCounters { get; init; }
    public bool CanAffordImpendingWithAutoTap { get; init; }
    public bool HasOffspring { get; init; }
    public string OffspringCostText { get; init; } = string.Empty;
    public bool CanAffordOffspringWithAutoTap { get; init; }
}

/// <summary>
/// Proyección de un elemento en la pila LIFO (hechizo, habilidad activada o disparada).
/// </summary>
public sealed record StackItemView(
    int StackItemId,
    int SourceInstanceId,
    string CardName,
    string ImagePath,
    int ControllerId,
    bool IsSpell,
    IReadOnlyList<int> TargetIds,
    string? AbilityText = null,
    bool IsTriggeredAbility = false,
    string? TargetSummary = null,
    string ManaCost = "",
    string TypeLine = "",
    string OracleText = "");

/// <summary>
/// Reserva de maná visible del jugador local.
/// </summary>
public sealed record ManaPoolView(
    int White,
    int Blue,
    int Black,
    int Red,
    int Green,
    int Colorless,
    int Total);
