using MtgEngine.Core.Actions;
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
    private readonly RefereeActionHandler _referee = new();
    private readonly TurnMachine _turnMachine;
    private readonly StackResolver _stackResolver;
    private readonly MulliganManager _mulliganManager;
    private readonly ActionValidator _validator = new();
    private readonly List<GameState> _undoHistory = [];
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
    public int UndoCount => _undoHistory.Count;

    public IReadOnlyList<GameEvent> StartMatch(
        bool enableMulligan = false,
        IReadOnlyCollection<int>? autoKeepPlayerIds = null)
    {
        if (_matchStarted)
        {
            return [];
        }

        _matchStarted = true;
        var events = new List<GameEvent>();
        if (enableMulligan)
        {
            _mulliganManager.BeginMulliganPhase(_state, events, autoKeepPlayerIds);
            return events;
        }

        _turnMachine.StartTurn(_state, events);
        return events;
    }

    public bool CanExecuteAction(PlayerAction action) =>
        _validator.Validate(_state, action) is null;

    public ActionExecutionResult ExecuteAction(PlayerAction action)
    {
        var validationError = _validator.Validate(_state, action);
        if (validationError is not null)
        {
            return ActionExecutionResult.Fail(validationError);
        }

        PushUndoSnapshot();
        var events = new List<GameEvent>();
        ApplyAction(action, events);
        _sba.Process(_state, events);
        DrainAutoPassPriority(events);
        return ActionExecutionResult.Ok(events);
    }

    public bool UndoLastAction()
    {
        if (_undoHistory.Count == 0)
        {
            return false;
        }

        _state = _undoHistory[^1];
        _undoHistory.RemoveAt(_undoHistory.Count - 1);
        return true;
    }

    private void ApplyAction(PlayerAction action, List<GameEvent> events)
    {
        if (_referee.IsRefereeAction(action))
        {
            _referee.Execute(_state, action, events);
            return;
        }

        switch (action)
        {
            case PassPriorityAction:
                AdvanceAfterPriorityPass(events);
                break;
            case EndTurnAction endTurn:
                ExecuteEndTurn(endTurn, events);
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
            case DeclareAttackersAction attackers:
                _combat.DeclareAttackers(_state, attackers, events);
                break;
            case DeclareBlockersAction blockers:
                _combat.DeclareBlockers(_state, blockers, events);
                break;
            case ChooseCommanderZoneReplacementAction choice:
                _sba.ApplyCommanderZoneChoice(_state, choice, events);
                break;
            case TakeMulliganAction takeMulligan:
                _mulliganManager.ExecuteTakeMulligan(_state, _state.GetPlayer(takeMulligan.PlayerId), events);
                break;
            case KeepOpeningHandAction keepHand:
                _mulliganManager.ExecuteKeepOpeningHand(_state, _state.GetPlayer(keepHand.PlayerId), keepHand, events);
                break;
        }
    }

    private void ExecuteEndTurn(EndTurnAction action, List<GameEvent> events)
    {
        var player = _state.GetPlayer(action.PlayerId);
        player.AutoPassTurn = true;
        events.Add(new AutoPassToggledEvent(player.PlayerId, true));
        AdvanceAfterPriorityPass(events);
    }

    private void ExecutePlayLand(PlayLandAction action, List<GameEvent> events)
    {
        var player = _state.GetPlayer(action.PlayerId);
        var card = _state.GetCard(action.CardInstanceId);
        player.LandsPlayedThisTurn++;
        _state.MoveCardZone(card.InstanceId, Zone.Battlefield);
        card.ControllerId = player.PlayerId;
        card.IsTapped = EntersTappedUnconditionally(card.Definition.OracleText);
        _state.ConsecutivePasses = 0;

        events.Add(new ZoneChangedEvent(card.InstanceId, Zone.Hand, Zone.Battlefield));
        events.Add(new PermanentEnteredBattlefieldEvent(card.InstanceId, card.Definition.Name, card.ControllerId, card.IsTapped));
    }

    private static bool EntersTappedUnconditionally(string oracleText)
    {
        if (string.IsNullOrWhiteSpace(oracleText))
        {
            return false;
        }

        return oracleText
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Any(line => line.Trim().Equals("This land enters tapped.", StringComparison.OrdinalIgnoreCase));
    }

    private void ExecuteTapForMana(TapPermanentForManaAction action, List<GameEvent> events)
    {
        var card = _state.GetCard(action.PermanentId);
        var player = _state.GetPlayer(action.PlayerId);
        var amount = ManaProductionRules.GetTapManaAmount(_state, card, action.ManaChoice);

        card.IsTapped = true;
        player.ManaPool.Add(action.ManaChoice, amount);
        _state.ConsecutivePasses = 0;

        events.Add(new PermanentTappedEvent(card.InstanceId, true));
        events.Add(new ManaAddedEvent(player.PlayerId, action.ManaChoice, amount));
    }

    private void AdvanceAfterPriorityPass(List<GameEvent> events)
    {
        _priority.PassPriorityClockwise(_state, events);
        if (!_priority.AllAlivePlayersPassed(_state))
        {
            return;
        }

        if (_state.Stack.Count > 0)
        {
            _stackResolver.ResolveTopOfStack(_state, events);
            return;
        }

        _turnMachine.AdvanceStep(_state, events);
    }

    private void DrainAutoPassPriority(List<GameEvent> events)
    {
        const int maxIterations = 64;
        for (var step = 0; step < maxIterations; step++)
        {
            if (_state.IsInMulliganPhase || _state.PendingCommanderReplacements.Count > 0 || _priority.CountAlivePlayers(_state) <= 1)
            {
                return;
            }

            var holder = _state.Players[_state.PriorityPlayerIndex];
            if (holder.HasLost || !holder.AutoPassTurn)
            {
                return;
            }

            AdvanceAfterPriorityPass(events);
        }
    }

    private void PushUndoSnapshot()
    {
        _undoHistory.Add(_state.Clone());
        if (_undoHistory.Count > MaxUndoSnapshots)
        {
            _undoHistory.RemoveAt(0);
        }
    }
}
