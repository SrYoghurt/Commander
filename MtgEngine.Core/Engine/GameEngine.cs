using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Motor principal autoritativo de reglas: procesa comandos, ejecuta turnos/pila y mantiene snapshots de Undo.
/// </summary>
public sealed class GameEngine
{
    public const int MaxUndoSnapshots = 20;

    private readonly PriorityManager _priority = new();
    private readonly CombatManager _combat = new();
    private readonly StateBasedActionProcessor _sba = new();
    private readonly TriggerManager _triggers = new();
    private readonly RefereeActionHandler _referee = new();
    private readonly TurnMachine _turnMachine;
    private readonly StackResolver _stackResolver;
    private readonly MulliganManager _mulliganManager;
    private readonly ActionValidator _validator = new();
    private readonly UndoHistoryManager _undo = new();
    private GameState _state;
    private bool _matchStarted;

    public GameEngine(GameState initialState, Random? rng = null)
    {
        _state = initialState ?? throw new ArgumentNullException(nameof(initialState));
        _turnMachine = new TurnMachine(_priority, _combat, _sba);
        _stackResolver = new StackResolver(_priority);
        _mulliganManager = new MulliganManager(_turnMachine, rng);
    }

    public GameState State => _state;
    public int UndoCount => _undo.Count;

    public IReadOnlyList<GameEvent> StartMatch(
        bool enableMulligan = false,
        IReadOnlyCollection<int>? autoKeepPlayerIds = null)
    {
        if (_matchStarted) return [];
        _matchStarted = true;
        var events = new List<GameEvent>();
        if (enableMulligan)
        {
            _mulliganManager.BeginMulliganPhase(_state, events, autoKeepPlayerIds);
            return events;
        }

        _turnMachine.StartTurn(_state, events);
        _triggers.QueueTriggers(_state, events, 0);
        return events;
    }

    public bool CanExecuteAction(PlayerAction action) =>
        _validator.Validate(_state, action) is null
        && (action is not UndoManaAction undo || _undo.CanUndoMana(undo.PlayerId));

    public ActionExecutionResult ExecuteAction(PlayerAction action)
    {
        var validationError = _validator.Validate(_state, action);
        if (validationError is not null) return ActionExecutionResult.Fail(validationError);
        if (action is UndoManaAction undoMana) return ExecuteUndoMana(undoMana.PlayerId);

        _undo.Push(_state, action, MaxUndoSnapshots);
        var events = new List<GameEvent>();
        var scannedCount = 0;
        ApplyAction(action, events, ref scannedCount);
        FlushSbaAndTriggers(events, ref scannedCount);
        DrainAutoPassPriority(events, ref scannedCount);
        return ActionExecutionResult.Ok(events);
    }

    public bool UndoLastAction()
    {
        if (!_undo.TryUndoAny(out var restored)) return false;
        _state = restored;
        return true;
    }

    private void ApplyAction(PlayerAction action, List<GameEvent> events, ref int scannedCount)
    {
        if (_referee.IsRefereeAction(action))
        {
            _referee.Execute(_state, action, events);
            return;
        }

        switch (action)
        {
            case PassPriorityAction:
                AdvanceAfterPriorityPass(events, ref scannedCount);
                break;
            case EndTurnAction endTurn:
                ExecuteEndTurn(endTurn, events, ref scannedCount);
                break;
            case ConcedeAction concede:
                ConcedeActionHandler.Execute(_state, _priority, concede, events);
                break;
            case ToggleAutoPassTurnAction toggle:
                _state.GetPlayer(toggle.PlayerId).AutoPassTurn = toggle.Enabled;
                events.Add(new AutoPassToggledEvent(toggle.PlayerId, toggle.Enabled));
                break;
            case PlayLandAction playLand:
                ExecutePlayLand(playLand, events);
                break;
            case TapPermanentForManaAction tapMana:
                ExecuteTapForMana(tapMana, events);
                break;
            case CastSpellAction castSpell:
                _stackResolver.PutSpellOnStack(_state, castSpell, events);
                break;
            case ActivateAbilityAction activateAbility:
                _stackResolver.PutAbilityOnStack(_state, activateAbility, events);
                break;
            case ActivateHandAbilityAction handAbility:
                _stackResolver.PutHandAbilityOnStack(_state, handAbility, events);
                break;
            case DeclareAttackersAction attackers:
                _combat.DeclareAttackers(_state, attackers, events);
                break;
            case DeclareBlockersAction blockers:
                _combat.DeclareBlockers(_state, blockers, events);
                break;
            case ChooseCommanderZoneReplacementAction choice: _sba.ApplyCommanderZoneChoice(_state, choice, events); break;
            case ResolveLibrarySearchAction libSearch: LibrarySearchManager.Execute(_state, libSearch, events); break;
            case TakeMulliganAction takeMulligan: _mulliganManager.ExecuteTakeMulligan(_state, _state.GetPlayer(takeMulligan.PlayerId), events); break;
            case KeepOpeningHandAction keepHand: _mulliganManager.ExecuteKeepOpeningHand(_state, _state.GetPlayer(keepHand.PlayerId), keepHand, events); break;
        }
    }

    private void ExecuteEndTurn(EndTurnAction action, List<GameEvent> events, ref int scannedCount)
    {
        var player = _state.GetPlayer(action.PlayerId);
        player.AutoPassTurn = true;
        events.Add(new AutoPassToggledEvent(player.PlayerId, true));
        AdvanceAfterPriorityPass(events, ref scannedCount);
    }

    private void ExecutePlayLand(PlayLandAction action, List<GameEvent> events)
    {
        var player = _state.GetPlayer(action.PlayerId);
        var card = _state.GetCard(action.CardInstanceId);
        player.LandsPlayedThisTurn++;
        if (action.PayLifeToEnterUntapped)
        {
            ResourceEffectHandlers.AdjustLife(player, -LandEntryRules.ShocklandLifeCost, events);
        }

        _state.MoveCardZone(card.InstanceId, Zone.Battlefield);
        card.ControllerId = player.PlayerId;
        card.IsTransformed = action.PlayBackFace && CardFaceHelper.CanPlayBackFaceAsLand(card.Definition);
        card.IsTapped = LandEntryRules.ShouldEnterTapped(_state, player, card, action.PayLifeToEnterUntapped);
        card.HasSummoningSickness = CardCharacteristicEvaluator.IsCreature(_state, card)
            && !CardCharacteristicEvaluator.HasKeyword(_state, card, "Haste");
        PermanentLifecycleHelper.InitializeEntersBattlefieldCounters(card);
        _state.ConsecutivePasses = 0;

        events.Add(new ZoneChangedEvent(card.InstanceId, Zone.Hand, Zone.Battlefield));
        events.Add(new PermanentEnteredBattlefieldEvent(card.InstanceId, CardFaceHelper.GetName(card), card.ControllerId, card.IsTapped));
    }

    private void ExecuteTapForMana(TapPermanentForManaAction action, List<GameEvent> events)
    {
        var card = _state.GetCard(action.PermanentId);
        var player = _state.GetPlayer(action.PlayerId);
        var bundle = ManaProductionRules.GetTapManaBundle(_state, card, action.ManaChoice);
        var lifeCost = ManaProductionRules.GetTapLifeCost(card.Definition, action.ManaChoice);
        var selfDamage = ManaProductionRules.GetTapSelfDamage(card.Definition, action.ManaChoice);

        card.IsTapped = true;
        _state.ConsecutivePasses = 0;
        events.Add(new PermanentTappedEvent(card.InstanceId, true));
        if (lifeCost > 0) ResourceEffectHandlers.AdjustLife(player, -lifeCost, events);

        foreach (var (color, amount) in bundle)
        {
            player.ManaPool.Add(color, amount);
            events.Add(new ManaAddedEvent(player.PlayerId, color, amount));
        }

        if (selfDamage <= 0) return;
        ResourceEffectHandlers.AdjustLife(player, -selfDamage, events);
        events.Add(new DamageDealtEvent(card.InstanceId, player.PlayerId, selfDamage, false, false));
    }

    private void AdvanceAfterPriorityPass(List<GameEvent> events, ref int scannedCount)
    {
        _priority.PassPriorityClockwise(_state, events);
        if (!_priority.AllAlivePlayersPassed(_state))
        {
            return;
        }

        if (_state.Stack.Count > 0)
        {
            _stackResolver.ResolveTopOfStack(_state, events);
        }
        else
        {
            _turnMachine.AdvanceStep(_state, events);
        }

        FlushSbaAndTriggers(events, ref scannedCount);
    }

    private void FlushSbaAndTriggers(List<GameEvent> events, ref int scannedCount)
    {
        _sba.Process(_state, events);
        _triggers.QueueTriggers(_state, events, scannedCount);
        scannedCount = events.Count;
    }

    private void DrainAutoPassPriority(List<GameEvent> events, ref int scannedCount)
    {
        const int maxIterations = 64;
        for (var step = 0; step < maxIterations; step++)
        {
            if (_state.IsInMulliganPhase || _state.PendingCommanderReplacements.Count > 0
                || _state.PendingLibrarySearches.Count > 0 || _priority.CountAlivePlayers(_state) <= 1)
            {
                return;
            }

            var holder = _state.Players[_state.PriorityPlayerIndex];
            if (holder.HasLost || !holder.AutoPassTurn)
            {
                return;
            }

            AdvanceAfterPriorityPass(events, ref scannedCount);
        }
    }

    private ActionExecutionResult ExecuteUndoMana(int playerId)
    {
        if (!_undo.TryUndoMana(playerId, out var restored))
        {
            return ActionExecutionResult.Fail("No hay una acción de agregar maná reciente para deshacer.");
        }

        _state = restored;
        return ActionExecutionResult.Ok([new ManaUndoneEvent(playerId)]);
    }
}
