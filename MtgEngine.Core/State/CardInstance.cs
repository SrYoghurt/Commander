using MtgEngine.Core.Cards;

namespace MtgEngine.Core.State;

/// <summary>
/// Representa una instancia viva de carta o token dentro de una partida.
/// </summary>
public sealed class CardInstance
{
    private readonly CardDefinition _baseDefinition;

    public CardInstance(int instanceId, CardDefinition definition, int ownerId, Zone initialZone, bool isCommander = false, bool isToken = false)
    {
        ArgumentNullException.ThrowIfNull(definition);
        InstanceId = instanceId;
        _baseDefinition = definition;
        OwnerId = ownerId;
        ControllerId = ownerId;
        CurrentZone = initialZone;
        IsCommander = isCommander;
        IsToken = isToken;
    }

    private CardInstance(CardInstance source)
    {
        InstanceId = source.InstanceId;
        _baseDefinition = source._baseDefinition;
        CopiedDefinition = source.CopiedDefinition;
        ChosenCreatureType = source.ChosenCreatureType;
        OwnerId = source.OwnerId;
        ControllerId = source.ControllerId;
        CurrentZone = source.CurrentZone;
        IsCommander = source.IsCommander;
        IsToken = source.IsToken;
        EnteredBattlefieldTurnNumber = source.EnteredBattlefieldTurnNumber;
        IsTapped = source.IsTapped;
        HasSummoningSickness = source.HasSummoningSickness;
        DamageMarked = source.DamageMarked;
        HasDeathtouchDamage = source.HasDeathtouchDamage;
        CommanderReplacementResolvedInCurrentZone = source.CommanderReplacementResolvedInCurrentZone;
        LoyaltyActivationsThisTurn = source.LoyaltyActivationsThisTurn;
        EnteredXValue = source.EnteredXValue;
        HasActivatedOncePerTurnAbility = source.HasActivatedOncePerTurnAbility;
        LastOncePerTurnTriggerTurn = source.LastOncePerTurnTriggerTurn;
        IsTransformed = source.IsTransformed;
        ExileIfDiesThisTurn = source.ExileIfDiesThisTurn;
        ReturnToBattlefieldTappedOnDie = source.ReturnToBattlefieldTappedOnDie;
        ReturnControlAtEndOfTurnToPlayerId = source.ReturnControlAtEndOfTurnToPlayerId;
        AttachedToId = source.AttachedToId;
        HasBecomeAura = source.HasBecomeAura;
        SacrificeAtNextCleanup = source.SacrificeAtNextCleanup;
        LastBattlefieldAttachmentIds = [.. source.LastBattlefieldAttachmentIds];
        LastBattlefieldControllerId = source.LastBattlefieldControllerId;
        HazelBrewmasterExiledCreatureIds = [.. source.HazelBrewmasterExiledCreatureIds];
        ExiledLinkedCardIds = [.. source.ExiledLinkedCardIds];
        Counters = new Dictionary<CounterType, int>(source.Counters);
        Attachments = [.. source.Attachments];
        UntilEndOfTurnKeywords = [.. source.UntilEndOfTurnKeywords];
        UntilEndOfTurnAddedTypes = [.. source.UntilEndOfTurnAddedTypes];
        UntilEndOfTurnPowerBonus = source.UntilEndOfTurnPowerBonus;
        UntilEndOfTurnToughnessBonus = source.UntilEndOfTurnToughnessBonus;
        GrantedFlashbackUntilEndOfTurn = source.GrantedFlashbackUntilEndOfTurn;
        AnimationEffect = source.AnimationEffect;
        ExilePlayPermission = source.ExilePlayPermission;
        KickedTimes = source.KickedTimes;
        PromisedGiftRecipientPlayerId = source.PromisedGiftRecipientPlayerId;
        CantBlockThisTurn = source.CantBlockThisTurn;
        IsPrepared = source.IsPrepared;
        LeftDoorUnlocked = source.LeftDoorUnlocked;
        RightDoorUnlocked = source.RightDoorUnlocked;
        IsMonstrous = source.IsMonstrous;
        RegenerationShields = source.RegenerationShields;
        WasCastFromStack = source.WasCastFromStack;
        EnteredWithOffspring = source.EnteredWithOffspring;
        IsPrototyped = source.IsPrototyped;
        UntilEndOfTurnTripleGreenMana = source.UntilEndOfTurnTripleGreenMana;
        IsSupperForSpidersFoodOnly = source.IsSupperForSpidersFoodOnly;
        DiedFromBattlefieldThisTurn = source.DiedFromBattlefieldThisTurn;
        HasLegolasReflexesTriggerThisTurn = source.HasLegolasReflexesTriggerThisTurn;
        ActivatedAbilitiesBlockedThisTurn = source.ActivatedAbilitiesBlockedThisTurn;
        IsFaceDownManifest = source.IsFaceDownManifest;
        SacrificeAtNextEndStep = source.SacrificeAtNextEndStep;
        TimesAttackedThisTurn = source.TimesAttackedThisTurn;
        ExileAtNextEndStep = source.ExileAtNextEndStep;
        HadMinusOneCounterOnLastDeath = source.HadMinusOneCounterOnLastDeath;
        CopiedDefinitionExpiresAtEndOfTurn = source.CopiedDefinitionExpiresAtEndOfTurn;
        PreventAllCombatDamageThisTurn = source.PreventAllCombatDamageThisTurn;
        IsCaseSolved = source.IsCaseSolved;
    }

    public int InstanceId { get; }
    public CardDefinition BaseDefinition => _baseDefinition;
    public CardDefinition? CopiedDefinition { get; set; }
    public CardDefinition Definition => CopiedDefinition ?? _baseDefinition;
    public string? ChosenCreatureType { get; set; }
    public int OwnerId { get; }
    public int ControllerId { get; set; }
    public Zone CurrentZone { get; set; }
    public bool IsCommander { get; }
    public bool IsToken { get; }
    public int EnteredBattlefieldTurnNumber { get; set; }
    public bool IsTapped { get; set; }
    public bool HasSummoningSickness { get; set; }
    public int DamageMarked { get; set; }
    public bool HasDeathtouchDamage { get; set; }
    public bool CommanderReplacementResolvedInCurrentZone { get; set; }
    public bool HasActivatedLoyaltyAbilityThisTurn
    {
        get => LoyaltyActivationsThisTurn > 0;
        set => LoyaltyActivationsThisTurn = value ? Math.Max(1, LoyaltyActivationsThisTurn) : 0;
    }
    public int LoyaltyActivationsThisTurn { get; set; }
    public int EnteredXValue { get; set; }
    public bool HasActivatedOncePerTurnAbility { get; set; }
    public int LastOncePerTurnTriggerTurn { get; set; }
    public bool IsTransformed { get; set; }
    public bool ExileIfDiesThisTurn { get; set; }
    public bool ReturnToBattlefieldTappedOnDie { get; set; }
    public int? ReturnControlAtEndOfTurnToPlayerId { get; set; }
    public int? AttachedToId { get; set; }
    public bool HasBecomeAura { get; set; }
    public bool SacrificeAtNextCleanup { get; set; }
    public List<int> LastBattlefieldAttachmentIds { get; } = [];
    public int LastBattlefieldControllerId { get; set; }
    public List<int> HazelBrewmasterExiledCreatureIds { get; } = [];
    public List<int> ExiledLinkedCardIds { get; } = [];
    public Dictionary<CounterType, int> Counters { get; } = [];
    public List<int> Attachments { get; } = [];
    public List<string> UntilEndOfTurnKeywords { get; } = [];
    public List<string> UntilEndOfTurnAddedTypes { get; } = [];
    public int UntilEndOfTurnPowerBonus { get; set; }
    public int UntilEndOfTurnToughnessBonus { get; set; }
    public bool GrantedFlashbackUntilEndOfTurn { get; set; }
    public PermanentAnimationEffect? AnimationEffect { get; set; }
    public PlayFromExilePermission? ExilePlayPermission { get; set; }
    public int KickedTimes { get; set; }
    public int? PromisedGiftRecipientPlayerId { get; set; }
    public bool CantBlockThisTurn { get; set; }
    public bool IsPrepared { get; set; }
    public bool LeftDoorUnlocked { get; set; }
    public bool RightDoorUnlocked { get; set; }
    public bool IsMonstrous { get; set; }
    public int RegenerationShields { get; set; }
    public bool WasCastFromStack { get; set; }
    public bool EnteredWithOffspring { get; set; }
    public bool IsPrototyped { get; set; }
    public bool UntilEndOfTurnTripleGreenMana { get; set; }
    public bool IsSupperForSpidersFoodOnly { get; set; }
    public bool DiedFromBattlefieldThisTurn { get; set; }
    public bool HasLegolasReflexesTriggerThisTurn { get; set; }
    public bool ActivatedAbilitiesBlockedThisTurn { get; set; }
    public bool IsFaceDownManifest { get; set; }
    public bool SacrificeAtNextEndStep { get; set; }
    public int TimesAttackedThisTurn { get; set; }
    public bool ExileAtNextEndStep { get; set; }
    public bool HadMinusOneCounterOnLastDeath { get; set; }
    public bool CopiedDefinitionExpiresAtEndOfTurn { get; set; }
    public bool PreventAllCombatDamageThisTurn { get; set; }
    public bool IsCaseSolved { get; set; }

    /// <summary>
    /// Crea una copia aislada de esta carta para snapshots e historial de Undo.
    /// </summary>
    public CardInstance Clone() => new(this);
}

/// <summary>
/// Efecto de animación de permanente en Capa 4 + 6 + 7b (ej. Nissa, Raging Ravine, Restless Ridgeline).
/// </summary>
public sealed record PermanentAnimationEffect(
    int BasePower,
    int BaseToughness,
    IReadOnlyList<string> AddedSubtypes,
    IReadOnlyList<string> AddedKeywords,
    bool ExpiresAtEndOfTurn,
    int? ExpiresAtControllerTurnStartPlayerId = null);

public enum ExilePlayExpiry
{
    EndOfCurrentTurn,
    EndOfAllowedPlayerNextTurn,
    Indefinite
}

/// <summary>
/// Permiso declarativo para jugar o lanzar una carta desde el exilio con caducidad opcional.
/// </summary>
public sealed record PlayFromExilePermission(
    int AllowedPlayerId,
    ExilePlayExpiry Expiry,
    int GrantedOnTurnNumber,
    bool FreeCast = false,
    bool SpendManaAsAnyColor = false,
    int? LinkedSourceId = null,
    string? AlternativeManaCost = null);
