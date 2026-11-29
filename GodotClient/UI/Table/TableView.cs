using System.Collections.Generic;
using System.Linq;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Orquestador visual 2D de la mesa de 4 jugadores: coordina subpaneles y reenvía PlayerAction al Host.
/// </summary>
public partial class TableView : Control
{
    private readonly TableInteractionController _interaction = new();
    private MatchRpcChannel? _channel;
    private DeckCatalogService _catalog = null!;
    private PlayerViewState? _state;

    private CardInspectorPanel _inspector = null!;
    private OpponentBoardPanel[] _opponents = [];
    private PhaseStopBar _phaseBar = null!;
    private MulliganPromptBar _mulliganBar = null!;
    private ActionPromptBar _actionPromptBar = null!;
    private CommanderPromptBar _commanderBar = null!;
    private TableSidebarPanel _sidebar = null!;
    private CardRowContainer _commandRow = null!;
    private CardRowContainer _battlefieldRow = null!;
    private CardRowContainer _handRow = null!;
    private Label _localStatsLabel = null!;
    private AcceptDialog _inspectDialog = null!;

    public override void _Ready()
    {
        _catalog = new DeckCatalogService(new LocalDataPaths());
        BindNodes();
        BindEvents(true);
    }

    public override void _ExitTree() => BindEvents(false);

    public void BindChannel(MatchRpcChannel channel, DeckCatalogService? catalog = null)
    {
        _channel = channel;
        if (catalog is not null) _catalog = catalog;
    }

    public void ApplyState(PlayerViewState state, IReadOnlyList<GameEvent> events)
    {
        _state = state;
        _interaction.Sync(state);

        RenderOpponents(state);
        RenderLocalBoard(state);
        RefreshActionBars(state);
        _inspector.UpdateCommanderSummary(state);
        _sidebar.UpdateState(state, events);
    }

    public void AppendSystemMessage(string message) => _sidebar.AppendWarning(message);

    private void BindNodes()
    {
        const string center = "MainHBox/CenterVBox";
        _inspector = GetNode<CardInspectorPanel>("MainHBox/CardInspectorPanel");
        _opponents = Enumerable.Range(0, 3).Select(i => GetNode<OpponentBoardPanel>($"{center}/OpponentsRow/Opponent{i}")).ToArray();
        _phaseBar = GetNode<PhaseStopBar>($"{center}/PhaseStopBar");
        _mulliganBar = GetNode<MulliganPromptBar>($"{center}/MulliganPromptBar");
        _actionPromptBar = GetNode<ActionPromptBar>($"{center}/ActionPromptBar");
        _commanderBar = GetNode<CommanderPromptBar>($"{center}/CommanderPromptBar");
        _localStatsLabel = GetNode<Label>($"{center}/LocalStatsLabel");
        _commandRow = GetNode<CardRowContainer>($"{center}/BoardSplit/CommandZoneRow");
        _battlefieldRow = GetNode<CardRowContainer>($"{center}/BoardSplit/BattlefieldRow");
        _handRow = GetNode<CardRowContainer>($"{center}/HandRow");
        _sidebar = GetNode<TableSidebarPanel>("MainHBox/TableSidebarPanel");
        _inspectDialog = GetNode<AcceptDialog>("InspectDialog");
    }

    private void BindEvents(bool subscribe)
    {
        if (subscribe)
        {
            _phaseBar.PassPriorityRequested += OnPassPriority;
            _phaseBar.EndTurnRequested += OnEndTurn;
            _phaseBar.PassBotsRequested += OnPassBots;
            _phaseBar.AutoPassToggled += OnAutoPassToggled;
            _phaseBar.ConfirmCombatRequested += OnConfirmCombat;
            _mulliganBar.TakeMulliganRequested += OnTakeMulligan;
            _mulliganBar.KeepHandRequested += OnKeepOpeningHand;
            _actionPromptBar.ManaColorSelected += OnPromptManaSelected;
            _actionPromptBar.TargetSelected += OnPromptTargetSelected;
            _actionPromptBar.Cancelled += OnPromptCancelled;
            _commanderBar.ChoiceSelected += OnCommanderChoice;
            _sidebar.RefereeActionRequested += SendAction;
            _sidebar.UndoRequested += OnUndo;
        }
        else
        {
            _phaseBar.PassPriorityRequested -= OnPassPriority;
            _phaseBar.EndTurnRequested -= OnEndTurn;
            _phaseBar.PassBotsRequested -= OnPassBots;
            _phaseBar.AutoPassToggled -= OnAutoPassToggled;
            _phaseBar.ConfirmCombatRequested -= OnConfirmCombat;
            _mulliganBar.TakeMulliganRequested -= OnTakeMulligan;
            _mulliganBar.KeepHandRequested -= OnKeepOpeningHand;
            _actionPromptBar.ManaColorSelected -= OnPromptManaSelected;
            _actionPromptBar.TargetSelected -= OnPromptTargetSelected;
            _actionPromptBar.Cancelled -= OnPromptCancelled;
            _commanderBar.ChoiceSelected -= OnCommanderChoice;
            _sidebar.RefereeActionRequested -= SendAction;
            _sidebar.UndoRequested -= OnUndo;
        }
        SubscribeCardRows(subscribe);
    }

    private void SubscribeCardRows(bool subscribe)
    {
        foreach (var row in new[] { _commandRow, _battlefieldRow, _handRow })
        {
            if (subscribe) { row.CardHovered += OnCardHovered; row.CardClicked += OnLocalCardClicked; }
            else { row.CardHovered -= OnCardHovered; row.CardClicked -= OnLocalCardClicked; }
        }

        foreach (var opp in _opponents)
        {
            if (subscribe) { opp.CardHovered += OnCardHovered; opp.CardClicked += OnOpponentCardClicked; opp.InspectRequested += OnInspectOpponent; }
            else { opp.CardHovered -= OnCardHovered; opp.CardClicked -= OnOpponentCardClicked; opp.InspectRequested -= OnInspectOpponent; }
        }
    }

    private void RenderOpponents(PlayerViewState state)
    {
        var rivals = state.Players.Where(p => p.PlayerId != state.ViewerPlayerId).ToArray();
        var highlighted = state.AttackerToDefender.Keys.ToHashSet();
        for (var i = 0; i < _opponents.Length; i++)
        {
            _opponents[i].Visible = i < rivals.Length;
            if (i < rivals.Length) _opponents[i].Bind(rivals[i], state, _catalog, highlighted);
        }
    }

    private void RenderLocalBoard(PlayerViewState state)
    {
        var viewer = state.Players.First(p => p.PlayerId == state.ViewerPlayerId);
        var mp = state.ViewerManaPool;
        _localStatsLabel.Text = $"{viewer.Name} • {viewer.Life} HP • Maná: {mp.Total} (W:{mp.White} U:{mp.Blue} B:{mp.Black} R:{mp.Red} G:{mp.Green} C:{mp.Colorless}) • Bib: {viewer.LibraryCount} • Cem: {viewer.Graveyard.Count}";

        _commandRow.RenderCards(viewer.CommandZone, _catalog);
        _battlefieldRow.RenderCards(state.Battlefield.Where(c => c.ControllerId == state.ViewerPlayerId), _catalog, selectedIds: _interaction.GetBattlefieldSelectedIds());
        _handRow.RenderCards(state.ViewerHand, _catalog, selectedIds: _interaction.GetHandSelectedIds());
    }

    private void RefreshActionBars(PlayerViewState state)
    {
        _commanderBar.UpdateState(state);
        _mulliganBar.UpdateState(state, _interaction.Mulligan.SelectedCount);
        _actionPromptBar.UpdateState(state, _interaction.Prompts);
        _phaseBar.UpdateState(state, _interaction.Combat.GetPendingCount(state.CurrentStep), _channel?.HasBotSeats == true);
    }

    private void OnLocalCardClicked(CardView card)
    {
        if (_state is null) return;
        if (_interaction.TryHandleLocalCardClick(_state, card, out var action))
        {
            RenderLocalBoard(_state);
            RefreshActionBars(_state);
        }
        if (action is not null) SendAction(action);
    }

    private void OnOpponentCardClicked(CardView card)
    {
        if (_state is null) return;
        if (_interaction.TryHandleOpponentCardClick(_state, card, out var action))
        {
            RefreshActionBars(_state);
        }
        if (action is not null) SendAction(action);
    }

    private void OnPromptManaSelected(ManaColor color) { if (_state is not null && _interaction.Prompts.SelectManaColor(_state.ViewerPlayerId, color) is PlayerAction a) { _actionPromptBar.UpdateState(_state, _interaction.Prompts); SendAction(a); } }
    private void OnPromptTargetSelected(int targetId) { if (_state is not null && _interaction.Prompts.SelectExplicitTarget(_state.ViewerPlayerId, targetId) is PlayerAction a) { _actionPromptBar.UpdateState(_state, _interaction.Prompts); SendAction(a); } }
    private void OnPromptCancelled() { _interaction.Prompts.Clear(); if (_state is not null) _actionPromptBar.UpdateState(_state, _interaction.Prompts); }
    private void OnInspectOpponent(PlayerPublicView opponent) { _inspectDialog.DialogText = TableCardActionResolver.FormatOpponentInspection(opponent); _inspectDialog.PopupCentered(); }
    private void OnConfirmCombat() { if (_state is not null && _interaction.Combat.BuildConfirmAction(_state) is PlayerAction a) SendAction(a); }
    private void OnCardHovered(CardView card) => _inspector.ShowCard(card, _catalog);
    private void OnPassPriority() { if (_state is not null) SendAction(new PassPriorityAction(_state.ViewerPlayerId)); }
    private void OnEndTurn() { if (_state is not null) SendAction(new EndTurnAction(_state.ViewerPlayerId)); }
    private void OnPassBots() => _channel?.PassBotPriorities();
    private void OnAutoPassToggled(bool on) { if (_state is not null) SendAction(new ToggleAutoPassTurnAction(_state.ViewerPlayerId, on)); }
    private void OnTakeMulligan() { if (_state is not null) SendAction(new TakeMulliganAction(_state.ViewerPlayerId)); }
    private void OnKeepOpeningHand() { if (_state is not null) SendAction(_interaction.Mulligan.BuildKeepAction(_state)); }
    private void OnCommanderChoice(int playerId, int cardId, bool move) => SendAction(new ChooseCommanderZoneReplacementAction(playerId, cardId, move));
    private void OnUndo() => _channel?.RequestUndo();
    private void SendAction(PlayerAction action) => _channel?.SendPlayerAction(action);
}
