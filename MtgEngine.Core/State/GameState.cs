using MtgEngine.Core.Cards;

namespace MtgEngine.Core.State;

/// <summary>
/// Estado completo y clonable de una partida de Commander para 2 a 4 jugadores.
/// </summary>
public sealed class GameState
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
        PendingTargetChoices = [];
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
        PendingTargetChoices = [.. source.PendingTargetChoices];
        PendingDieReturnIds = [.. source.PendingDieReturnIds];
        PendingForcedSacrificeIds = [.. source.PendingForcedSacrificeIds];
        ExtraTurnPlayerIds = [.. source.ExtraTurnPlayerIds];
        Emblems = [.. source.Emblems];
        SpellsCantBeCastThisTurn = source.SpellsCantBeCastThisTurn;
        IsInMulliganPhase = source.IsInMulliganPhase;
        TurnNumber = source.TurnNumber;
        ActivePlayerIndex = source.ActivePlayerIndex;
        PriorityPlayerIndex = source.PriorityPlayerIndex;
        CurrentPhase = source.CurrentPhase;
        CurrentStep = source.CurrentStep;
        ConsecutivePasses = source.ConsecutivePasses;
        CreaturesDiedThisTurnCount = source.CreaturesDiedThisTurnCount;
        HighTideCountThisTurn = source.HighTideCountThisTurn;
        _nextInstanceId = source._nextInstanceId;
        _nextStackItemId = source._nextStackItemId;
        _nextSearchId = source._nextSearchId;
        _nextChoiceId = source._nextChoiceId;
        _nextEmblemId = source._nextEmblemId;
    }

    public bool SpellsCantBeCastThisTurn { get; set; }
    public bool IsInMulliganPhase { get; set; }
    public int TurnNumber { get; set; }
    public int ActivePlayerIndex { get; set; }
    public int PriorityPlayerIndex { get; set; }
    public TurnPhase CurrentPhase { get; set; }
    public TurnStep CurrentStep { get; set; }
    public int ConsecutivePasses { get; set; }
    public int CreaturesDiedThisTurnCount { get; set; }
    public int HighTideCountThisTurn { get; set; }
    public IReadOnlyList<PlayerState> Players => _players;
    public IReadOnlyDictionary<int, CardInstance> Cards => _cards;
    public List<int> Battlefield => _battlefield;
    public List<StackItem> Stack => _stack;
    public CombatState Combat { get; }
    public List<PendingCommanderReplacement> PendingCommanderReplacements { get; }
    public List<PendingLibrarySearch> PendingLibrarySearches { get; }
    public List<PendingCardChoice> PendingCardChoices { get; }
    public List<PendingTargetChoice> PendingTargetChoices { get; }
    public bool HasPendingDecision =>
        IsInMulliganPhase || PendingCommanderReplacements.Count > 0 || PendingLibrarySearches.Count > 0
        || PendingCardChoices.Count > 0 || PendingTargetChoices.Count > 0;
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
        _cards[instance.InstanceId] = instance;
        AddToZoneCollection(instance, initialZone);
        return instance;
    }

    public int AllocateStackItemId() => _nextStackItemId++;
    public int AllocateSearchId() => _nextSearchId++;
    public int AllocateChoiceId() => _nextChoiceId++;
    public int AllocateEmblemId() => _nextEmblemId++;

    public void MoveCardZone(int instanceId, Zone destination)
    {
        var card = GetCard(instanceId);
        var previousZone = card.CurrentZone;
        if (previousZone == destination) return;
        RemoveFromZoneCollection(card);
        if (previousZone == Zone.Exile) { card.ExilePlayPermission = null; card.AttachedToId = null; }
        if (previousZone == Zone.Battlefield)
        {
            if (destination == Zone.Graveyard && CardFaceHelper.IsCreature(card))
            {
                CreaturesDiedThisTurnCount++;
                if (card.ReturnToBattlefieldTappedOnDie && !card.IsToken && !PendingDieReturnIds.Contains(card.InstanceId))
                    PendingDieReturnIds.Add(card.InstanceId);
            }
            if (Effects.AuraRules.IsGraveyardCreatureAura(card.Definition) && card.AttachedToId is int animateHostId)
                PendingForcedSacrificeIds.Add(animateHostId);
            GetPlayer(card.ControllerId).PermanentLeftBattlefieldThisTurn = true;
            ResetOnLeavingBattlefield(card);
        }

        card.CurrentZone = destination;
        card.CommanderReplacementResolvedInCurrentZone = false;
        AddToZoneCollection(card, destination);
    }

    public void MoveCardToBottomOfLibrary(int instanceId)
    {
        var card = GetCard(instanceId);
        var previousZone = card.CurrentZone;
        if (previousZone == Zone.Battlefield)
        {
            if (Effects.AuraRules.IsGraveyardCreatureAura(card.Definition) && card.AttachedToId is int animateHostId)
                PendingForcedSacrificeIds.Add(animateHostId);
            GetPlayer(card.ControllerId).PermanentLeftBattlefieldThisTurn = true;
            ResetOnLeavingBattlefield(card);
        }

        RemoveFromZoneCollection(card);
        card.CurrentZone = Zone.Library;
        card.CommanderReplacementResolvedInCurrentZone = false;
        GetPlayer(card.OwnerId).Library.Insert(0, card.InstanceId);
    }

    /// <summary>
    /// Crea un snapshot profundo del estado para soportar Undo determinista.
    /// </summary>
    public GameState Clone() => new(this);

    private void ResetOnLeavingBattlefield(CardInstance card)
    {
        card.IsTapped = false;
        card.DamageMarked = 0;
        card.HasDeathtouchDamage = false;
        card.HasSummoningSickness = false;
        card.HasActivatedLoyaltyAbilityThisTurn = false;
        card.HasActivatedOncePerTurnAbility = false;
        card.IsTransformed = false;
        card.ExileIfDiesThisTurn = false;
        card.ReturnToBattlefieldTappedOnDie = false;
        card.ReturnControlAtEndOfTurnToPlayerId = null;
        card.UntilEndOfTurnPowerBonus = 0;
        card.UntilEndOfTurnToughnessBonus = 0;
        card.UntilEndOfTurnKeywords.Clear();
        card.AnimationEffect = null;
        card.KickedTimes = 0;
        card.PromisedGiftRecipientPlayerId = null;
        card.CantBlockThisTurn = false;
        card.IsPrepared = false;
        card.LeftDoorUnlocked = false;
        card.RightDoorUnlocked = false;
        card.ControllerId = card.OwnerId;
        card.Counters.Clear();
        DetachCardRelations(card);
    }

    private void DetachCardRelations(CardInstance card)
    {
        if (card.AttachedToId is int hostId && _cards.TryGetValue(hostId, out var host))
        {
            host.Attachments.Remove(card.InstanceId);
        }

        card.AttachedToId = null;
        card.CopiedDefinition = null;
        card.ChosenCreatureType = null;
        foreach (var childId in card.Attachments)
        {
            if (_cards.TryGetValue(childId, out var child))
            {
                child.AttachedToId = null;
            }
        }

        card.Attachments.Clear();
    }

    private void RemoveFromZoneCollection(CardInstance card)
    {
        if (card.CurrentZone == Zone.Battlefield) { _battlefield.Remove(card.InstanceId); return; }
        if (card.CurrentZone == Zone.Stack) return;
        GetPlayer(card.OwnerId).GetOwnedZoneList(card.CurrentZone)?.Remove(card.InstanceId);
    }

    private void AddToZoneCollection(CardInstance card, Zone destination)
    {
        if (destination == Zone.Battlefield) { _battlefield.Add(card.InstanceId); return; }
        if (destination == Zone.Stack) return;
        GetPlayer(card.OwnerId).GetOwnedZoneList(destination)?.Add(card.InstanceId);
    }
}
