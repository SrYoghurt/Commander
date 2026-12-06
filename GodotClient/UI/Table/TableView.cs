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
    private readonly GameAudioCuePlayer _audio = new() { Name = "GameAudioCuePlayer" };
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
    private PlayerBattlefieldPanel _battlefieldPanel = null!;
    private CardRowContainer _handRow = null!;
    private Label _localStatsLabel = null!;
    private ManaPoolBar _manaPoolBar = null!;
    private Button _myGraveyardButton = null!;
    private AcceptDialog _inspectDialog = null!;
    private ZoneBrowserDialog _zoneBrowser = null!;
    private LibrarySearchDialog _librarySearchDialog = null!;

    public event System.Action? ExitMatchRequested;

    public override void _Ready() { _catalog = new DeckCatalogService(new LocalDataPaths()); AddChild(_audio); BindNodes(); BindEvents(true); }

    public override void _ExitTree() => BindEvents(false);

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (TableShortcutHandler.TryBuildAction(@event, IsVisibleInTree(), _state, GetViewport().GuiGetFocusOwner()) is not { } action) return;
        _interaction.Prompts.Clear();
        GetViewport().SetInputAsHandled();
        SendAction(action);
    }

    public void BindChannel(MatchRpcChannel channel, DeckCatalogService? catalog = null) { _channel = channel; if (catalog is not null) _catalog = catalog; }

    public void ApplyState(PlayerViewState state, IReadOnlyList<GameEvent> events)
    {
        _state = state;
        _interaction.Sync(state);

        RenderOpponents(state);
        RenderLocalBoard(state);
        RefreshActionBars(state);
        _zoneBrowser.SyncState(state, _catalog);
        _librarySearchDialog.SyncState(state, _catalog);
        _inspector.UpdateCommanderSummary(state);
        _sidebar.UpdateState(state, events, _catalog);
        _audio.PlayForEvents(events);
    }

    public void AppendSystemMessage(string message) => _sidebar.AppendWarning(message);

    private void BindNodes()
    {
        const string center = "MainHBox/CenterVBox";
        _inspector = GetNode<CardInspectorPanel>("MainHBox/CardInspectorPanel");
        _opponents = Enumerable.Range(0, 3).Select(i => GetNode<OpponentBoardPanel>($"{center}/OpponentsRow/Opponent{i}")).ToArray();
        _phaseBar = GetNode<PhaseStopBar>($"{center}/PhaseStopBar"); _mulliganBar = GetNode<MulliganPromptBar>($"{center}/MulliganPromptBar");
        _actionPromptBar = GetNode<ActionPromptBar>($"{center}/ActionPromptBar"); _commanderBar = GetNode<CommanderPromptBar>($"{center}/CommanderPromptBar");
        const string stats = $"{center}/LocalStatsPanel/LocalStatsRow";
        _localStatsLabel = GetNode<Label>($"{stats}/LocalStatsLabel"); _manaPoolBar = GetNode<ManaPoolBar>($"{stats}/ManaPoolBar"); _myGraveyardButton = GetNode<Button>($"{stats}/MyGraveyardButton");
        _commandRow = GetNode<CardRowContainer>($"{center}/BoardSplit/CommandZonePanel/VBox/CommandZoneRow"); _battlefieldPanel = GetNode<PlayerBattlefieldPanel>($"{center}/BoardSplit/PlayerBattlefieldPanel");
        _handRow = GetNode<CardRowContainer>($"{center}/HandPanel/VBox/HandRow"); _sidebar = GetNode<TableSidebarPanel>("MainHBox/TableSidebarPanel");
        _inspectDialog = GetNode<AcceptDialog>("InspectDialog"); _zoneBrowser = GetNode<ZoneBrowserDialog>("ZoneBrowserDialog");
        _librarySearchDialog = GetNode<LibrarySearchDialog>("LibrarySearchDialog");
    }

    private void BindEvents(bool subscribe)
    {
        if (subscribe)
        {
            _phaseBar.PassPriorityRequested += OnPassPriority; _phaseBar.EndTurnRequested += OnEndTurn;
            _phaseBar.PassBotsRequested += OnPassBots; _phaseBar.AutoPassToggled += OnAutoPassToggled;
            _phaseBar.ConfirmCombatRequested += OnConfirmCombat;
            _mulliganBar.TakeMulliganRequested += OnTakeMulligan; _mulliganBar.KeepHandRequested += OnKeepOpeningHand;
            _actionPromptBar.OptionTriggered += OnPromptOptionTriggered;
            _actionPromptBar.Cancelled += OnPromptCancelled; _commanderBar.ChoiceSelected += OnCommanderChoice;
            _sidebar.StackItemHovered += OnStackItemHovered; _sidebar.RefereeActionRequested += SendAction; _sidebar.UndoRequested += OnUndo;
            _sidebar.ConcedeRequested += OnConcede; _sidebar.RestartRequested += OnRestart; _sidebar.ExitRequested += OnExit;
            _myGraveyardButton.Pressed += OnOpenMyGraveyard;
            _zoneBrowser.CardHovered += OnCardHovered; _zoneBrowser.CardClicked += OnZoneBrowserCardClicked;
            _librarySearchDialog.CardHovered += OnCardHovered; _librarySearchDialog.SearchResolved += SendAction;
        }
        else
        {
            _phaseBar.PassPriorityRequested -= OnPassPriority; _phaseBar.EndTurnRequested -= OnEndTurn;
            _phaseBar.PassBotsRequested -= OnPassBots; _phaseBar.AutoPassToggled -= OnAutoPassToggled;
            _phaseBar.ConfirmCombatRequested -= OnConfirmCombat;
            _mulliganBar.TakeMulliganRequested -= OnTakeMulligan; _mulliganBar.KeepHandRequested -= OnKeepOpeningHand;
            _actionPromptBar.OptionTriggered -= OnPromptOptionTriggered;
            _actionPromptBar.Cancelled -= OnPromptCancelled; _commanderBar.ChoiceSelected -= OnCommanderChoice;
            _sidebar.StackItemHovered -= OnStackItemHovered; _sidebar.RefereeActionRequested -= SendAction; _sidebar.UndoRequested -= OnUndo;
            _sidebar.ConcedeRequested -= OnConcede; _sidebar.RestartRequested -= OnRestart; _sidebar.ExitRequested -= OnExit;
            _myGraveyardButton.Pressed -= OnOpenMyGraveyard;
            _zoneBrowser.CardHovered -= OnCardHovered; _zoneBrowser.CardClicked -= OnZoneBrowserCardClicked;
            _librarySearchDialog.CardHovered -= OnCardHovered; _librarySearchDialog.SearchResolved -= SendAction;
        }
        SubscribeCardRows(subscribe);
    }

    private void SubscribeCardRows(bool subscribe)
    {
        foreach (var row in new[] { _commandRow, _handRow })
            if (subscribe) { row.CardHovered += OnCardHovered; row.CardClicked += OnLocalCardClicked; }
            else { row.CardHovered -= OnCardHovered; row.CardClicked -= OnLocalCardClicked; }
        if (subscribe) { _battlefieldPanel.CardHovered += OnCardHovered; _battlefieldPanel.CardClicked += OnLocalCardClicked; }
        else { _battlefieldPanel.CardHovered -= OnCardHovered; _battlefieldPanel.CardClicked -= OnLocalCardClicked; }
        foreach (var opp in _opponents)
            if (subscribe) { opp.CardHovered += OnCardHovered; opp.CardClicked += OnOpponentCardClicked; opp.InspectRequested += OnInspectOpponent; opp.GraveyardRequested += OnInspectOpponentGraveyard; }
            else { opp.CardHovered -= OnCardHovered; opp.CardClicked -= OnOpponentCardClicked; opp.InspectRequested -= OnInspectOpponent; opp.GraveyardRequested -= OnInspectOpponentGraveyard; }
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
        _localStatsLabel.Text = $"{viewer.Name} • {viewer.Life} HP • Tierras: {viewer.LandsPlayedThisTurn}/{viewer.MaxLandsPerTurn} • Bib: {viewer.LibraryCount}";
        _manaPoolBar.UpdatePool(state.ViewerManaPool);
        _myGraveyardButton.Text = $"Cem. {viewer.Graveyard.Count} | Ex. {viewer.Exile.Count}";

        _commandRow.RenderCards(viewer.CommandZone, _catalog);
        _battlefieldPanel.Render(state, _catalog, _interaction.GetBattlefieldSelectedIds());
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
        if (_interaction.TryHandleLocalCardClick(_state, card, out var action)) { RenderLocalBoard(_state); RefreshActionBars(_state); }
        if (action is not null) SendAction(action);
    }

    private void OnOpponentCardClicked(CardView card)
    {
        if (_state is null) return;
        if (_interaction.TryHandleOpponentCardClick(_state, card, out var action)) RefreshActionBars(_state);
        if (action is not null) SendAction(action);
    }

    private void OnPromptOptionTriggered(PlayerAction? action) { if (_state is not null) _actionPromptBar.UpdateState(_state, _interaction.Prompts); if (action is not null) SendAction(action); }
    private void OnPromptCancelled() { _interaction.Prompts.Clear(); if (_state is not null) _actionPromptBar.UpdateState(_state, _interaction.Prompts); }
    private void OnOpenMyGraveyard() { if (_state is not null) _zoneBrowser.OpenForPlayer(_state.ViewerPlayerId, _state, _catalog); }
    private void OnInspectOpponentGraveyard(PlayerPublicView opp) { if (_state is not null) _zoneBrowser.OpenForPlayer(opp.PlayerId, _state, _catalog); }
    private void OnZoneBrowserCardClicked(CardView card) { _inspector.ShowCard(card, _catalog); if (_state is not null && _interaction.Prompts.IsWaitingForCardTarget && _interaction.Prompts.TryResolveCardClick(_state, card, out var a)) { RefreshActionBars(_state); if (a is not null) { _zoneBrowser.Visible = false; SendAction(a); } } }
    private void OnInspectOpponent(PlayerPublicView opponent) { _inspectDialog.DialogText = TableCardActionResolver.FormatOpponentInspection(opponent); _inspectDialog.PopupCentered(); }
    private void OnConfirmCombat() { if (_state is not null && _interaction.Combat.BuildConfirmAction(_state) is PlayerAction a) SendAction(a); }
    private void OnCardHovered(CardView card) => _inspector.ShowCard(card, _catalog);
    private void OnStackItemHovered(StackItemView item) => _inspector.ShowStackItem(item, _catalog);
    private void OnPassPriority() { if (_state is not null) SendAction(new PassPriorityAction(_state.ViewerPlayerId)); }
    private void OnEndTurn() { if (_state is not null) SendAction(new EndTurnAction(_state.ViewerPlayerId)); }
    private void OnPassBots() => _channel?.PassBotPriorities();
    private void OnAutoPassToggled(bool on) { if (_state is not null) SendAction(new ToggleAutoPassTurnAction(_state.ViewerPlayerId, on)); }
    private void OnTakeMulligan() { if (_state is not null) SendAction(new TakeMulliganAction(_state.ViewerPlayerId)); }
    private void OnKeepOpeningHand() { if (_state is not null) SendAction(_interaction.Mulligan.BuildKeepAction(_state)); }
    private void OnCommanderChoice(int playerId, int cardId, bool move) => SendAction(new ChooseCommanderZoneReplacementAction(playerId, cardId, move));
    private void OnUndo() => _channel?.RequestUndo();
    private void OnConcede() { if (_state is not null) SendAction(new ConcedeAction(_state.ViewerPlayerId)); }
    private void OnRestart() { CardTapAnimationTracker.Reset(); _channel?.RequestRestartMatch(); }
    private void OnExit() { _zoneBrowser.Visible = false; _librarySearchDialog.Visible = false; CardTapAnimationTracker.Reset(); ExitMatchRequested?.Invoke(); }
    private void SendAction(PlayerAction action) => _channel?.SendPlayerAction(action);
}
