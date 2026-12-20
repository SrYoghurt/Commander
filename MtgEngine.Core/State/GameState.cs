using MtgEngine.Core.Cards;

namespace MtgEngine.Core.State;

/// <summary>
/// Estado completo y clonable de una partida de Commander para 2 a 4 jugadores.
/// </summary>
public sealed partial class GameState
{
    public const int MinPlayerCount = 2;
    public const int MaxPlayerCount = 4;
    public const int StandardPlayerCount = 4;

    private readonly List<PlayerState> _players;
    private readonly Dictionary<int, CardInstance> _cards;
    private readonly List<int> _battlefield;
    private readonly List<StackItem> _stack;
    private int _nextInstanceId = 1;
    private int _nextStackItemId = 1;
    private int _nextSearchId = 1;
    private int _nextChoiceId = 1;
    private int _nextEmblemId = 1;
    private int _nextSacrificeBatchId = 1;

    public GameState(IEnumerable<PlayerState> players)
    {
        ArgumentNullException.ThrowIfNull(players);
        _players = players.Select(p => p ?? throw new ArgumentNullException(nameof(players))).ToList();
        if (_players.Count is < MinPlayerCount or > MaxPlayerCount)
        {
            throw new ArgumentException($"Se requieren entre {MinPlayerCount} y {MaxPlayerCount} jugadores.", nameof(players));
        }

        _cards = [];
        _battlefield = [];
        _stack = [];
        Combat = new CombatState();
        PendingCommanderReplacements = [];
        PendingLibrarySearches = [];
        PendingCardChoices = [];
        PendingOptionChoices = [];
        PendingTargetChoices = [];
        PendingDelayedEffects = [];
        PendingDieReturnIds = [];
        PendingForcedSacrificeIds = [];
        ExtraTurnPlayerIds = [];
        Emblems = [];
        TurnNumber = 1;
        CurrentPhase = TurnPhase.Beginning;
        CurrentStep = TurnStep.Untap;
    }

    private GameState(GameState source)
    {
        _players = source._players.Select(p => p.Clone()).ToList();
        _cards = source._cards.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.Clone());
        _battlefield = [.. source._battlefield];
        _stack = [.. source._stack];
        Combat = source.Combat.Clone();
        PendingCommanderReplacements = [.. source.PendingCommanderReplacements];
        PendingLibrarySearches = [.. source.PendingLibrarySearches];
        PendingCardChoices = [.. source.PendingCardChoices];
        PendingOptionChoices = [.. source.PendingOptionChoices];
        PendingTargetChoices = [.. source.PendingTargetChoices];
        PendingDelayedEffects = source.PendingDelayedEffects
            .Select(effect => effect with { CardInstanceIds = [.. effect.CardInstanceIds] }).ToList();
        PendingDieReturnIds = [.. source.PendingDieReturnIds];
        PendingForcedSacrificeIds = [.. source.PendingForcedSacrificeIds];
        ExtraTurnPlayerIds = [.. source.ExtraTurnPlayerIds];
        Emblems = [.. source.Emblems];
        SpellsCantBeCastThisTurn = source.SpellsCantBeCastThisTurn;
        CreaturesCantAttackThisTurn = source.CreaturesCantAttackThisTurn;
        ExtraCombatPhasesAfterMain = source.ExtraCombatPhasesAfterMain;
        PreventCombatDamageThisTurn = source.PreventCombatDamageThisTurn;
        IsInMulliganPhase = source.IsInMulliganPhase;
        TurnNumber = source.TurnNumber;
        ActivePlayerIndex = source.ActivePlayerIndex;
        PriorityPlayerIndex = source.PriorityPlayerIndex;
        CurrentPhase = source.CurrentPhase;
        CurrentStep = source.CurrentStep;
        ConsecutivePasses = source.ConsecutivePasses;
        CreaturesDiedThisTurnCount = source.CreaturesDiedThisTurnCount;
        HighTideCountThisTurn = source.HighTideCountThisTurn;
        BubblingMuckCountThisTurn = source.BubblingMuckCountThisTurn;
        BonusRoundCountThisTurn = source.BonusRoundCountThisTurn;
        TotalInstantSorceryCastThisTurn = source.TotalInstantSorceryCastThisTurn;
        SingleCombatLockedUntilEndOfPlayerTurnId = source.SingleCombatLockedUntilEndOfPlayerTurnId;
        SingleCombatCastTurnNumber = source.SingleCombatCastTurnNumber;
        _nextInstanceId = source._nextInstanceId;
        _nextStackItemId = source._nextStackItemId;
        _nextSearchId = source._nextSearchId;
        _nextChoiceId = source._nextChoiceId;
        _nextEmblemId = source._nextEmblemId;
        _nextSacrificeBatchId = source._nextSacrificeBatchId;
    }

    public bool SpellsCantBeCastThisTurn { get; set; }
    public bool CreaturesCantAttackThisTurn { get; set; }
    public int ExtraCombatPhasesAfterMain { get; set; }
    public bool PreventCombatDamageThisTurn { get; set; }
    public bool IsInMulliganPhase { get; set; }
    public int TurnNumber { get; set; }
    public int ActivePlayerIndex { get; set; }
    public int PriorityPlayerIndex { get; set; }
    public TurnPhase CurrentPhase { get; set; }
    public TurnStep CurrentStep { get; set; }
    public int ConsecutivePasses { get; set; }
    public int CreaturesDiedThisTurnCount { get; set; }
    public int HighTideCountThisTurn { get; set; }
    public int BubblingMuckCountThisTurn { get; set; }
    public int BonusRoundCountThisTurn { get; set; }
    public int TotalInstantSorceryCastThisTurn { get; set; }
    public int? SingleCombatLockedUntilEndOfPlayerTurnId { get; set; }
    public int SingleCombatCastTurnNumber { get; set; }
    public IReadOnlyList<PlayerState> Players => _players;
    public IReadOnlyDictionary<int, CardInstance> Cards => _cards;
    public List<int> Battlefield => _battlefield;
    public List<StackItem> Stack => _stack;
    public CombatState Combat { get; }
    public List<PendingCommanderReplacement> PendingCommanderReplacements { get; }
    public List<PendingLibrarySearch> PendingLibrarySearches { get; }
    public List<PendingCardChoice> PendingCardChoices { get; }
    public List<PendingOptionChoice> PendingOptionChoices { get; }
    public List<PendingTargetChoice> PendingTargetChoices { get; }
    public List<PendingDelayedEffect> PendingDelayedEffects { get; }
    public bool HasPendingDecision =>
        IsInMulliganPhase || PendingCommanderReplacements.Count > 0 || PendingLibrarySearches.Count > 0
        || PendingCardChoices.Count > 0 || PendingOptionChoices.Count > 0 || PendingTargetChoices.Count > 0;
    public List<int> PendingDieReturnIds { get; }
    public List<int> PendingForcedSacrificeIds { get; }
    public List<int> ExtraTurnPlayerIds { get; }
    public List<EmblemState> Emblems { get; }

    public PlayerState GetPlayer(int playerId) =>
        _players.FirstOrDefault(p => p.PlayerId == playerId)
        ?? throw new KeyNotFoundException($"No existe jugador con ID {playerId}.");

    public CardInstance GetCard(int instanceId) =>
        _cards.TryGetValue(instanceId, out var card)
            ? card
            : throw new KeyNotFoundException($"No existe carta con InstanceId {instanceId}.");

    public CardInstance CreateCardInstance(CardDefinition definition, int ownerId, Zone initialZone, bool isCommander = false, bool isToken = false)
    {
        GetPlayer(ownerId);
        var instance = new CardInstance(_nextInstanceId++, definition, ownerId, initialZone, isCommander, isToken);
        if (initialZone == Zone.Battlefield) instance.EnteredBattlefieldTurnNumber = TurnNumber;
        _cards[instance.InstanceId] = instance;
        AddToZoneCollection(instance, initialZone);
        return instance;
    }

    public int AllocateStackItemId() => _nextStackItemId++;
    public int AllocateSearchId() => _nextSearchId++;
    public int AllocateChoiceId() => _nextChoiceId++;

    public int AllocateSacrificeBatchId() => _nextSacrificeBatchId++;
    public int AllocateEmblemId() => _nextEmblemId++;


    /// <summary>
    /// Crea un snapshot profundo del estado para soportar Undo determinista.
    /// </summary>
    public GameState Clone() => new(this);

}
