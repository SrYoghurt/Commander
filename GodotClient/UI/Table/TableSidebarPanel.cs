using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Events;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Panel lateral derecho: coordina la Pila visual, el Registro compacto/minimizable, Modo Árbitro y controles.
/// Las acciones destructivas (conceder, reiniciar, salir) piden confirmación antes de notificar al exterior.
/// </summary>
public partial class TableSidebarPanel : PanelContainer
{

    private StackPanel _stackPanel = null!;
    private MatchLogPanel _logPanel = null!;
    private Button _refereeToggle = null!;
    private VBoxContainer _refereeBox = null!;
    private OptionButton _targetOption = null!;
    private Button _minus5Button = null!;
    private Button _minus1Button = null!;
    private Button _plus1Button = null!;
    private OptionButton _tokenOption = null!;
    private Button _createTokenButton = null!;
    private Button _undoButton = null!;
    private SandboxToolsPanel _sandboxPanel = null!;
    private Button _concedeButton = null!;
    private Button _restartButton = null!;
    private Button _exitButton = null!;
    private Button _optionsButton = null!;
    private ConfirmationDialog _confirmDialog = null!;
    private Action? _pendingConfirm;

    public event Action<StackItemView>? StackItemHovered;
    public event Action<PlayerAction>? RefereeActionRequested;
    public event Action? UndoRequested;
    public event Action? ConcedeRequested;
    public event Action? RestartRequested;
    public event Action? ExitRequested;
    public event Action? OptionsRequested;

    public override void _Ready()
    {
        const string vb = "Margin/VBox";
        _stackPanel = GetNode<StackPanel>($"{vb}/StackPanel");
        _logPanel = GetNode<MatchLogPanel>($"{vb}/MatchLogPanel");
        _refereeToggle = GetNode<Button>($"{vb}/RefereeToggle");
        _refereeBox = GetNode<VBoxContainer>($"{vb}/RefereeBox");
        _targetOption = GetNode<OptionButton>($"{vb}/RefereeBox/TargetOption");
        _minus5Button = GetNode<Button>($"{vb}/RefereeBox/LifeRow/Minus5Button");
        _minus1Button = GetNode<Button>($"{vb}/RefereeBox/LifeRow/Minus1Button");
        _plus1Button = GetNode<Button>($"{vb}/RefereeBox/LifeRow/Plus1Button");
        _tokenOption = GetNode<OptionButton>($"{vb}/RefereeBox/TokenRow/TokenOption");
        _createTokenButton = GetNode<Button>($"{vb}/RefereeBox/TokenRow/CreateTokenButton");
        _undoButton = GetNode<Button>($"{vb}/RefereeBox/UndoButton");
        _sandboxPanel = GetNode<SandboxToolsPanel>($"{vb}/RefereeBox/SandboxToolsPanel");
        _sandboxPanel.Configure(() => SelectedTargetId);
        _concedeButton = GetNode<Button>($"{vb}/MatchControlsRow/ConcedeButton");
        _restartButton = GetNode<Button>($"{vb}/MatchControlsRow/RestartButton");
        _exitButton = GetNode<Button>($"{vb}/MatchControlsRow/ExitButton");
        _optionsButton = GetNode<Button>($"{vb}/MatchControlsRow/OptionsButton");
        RefereeTokenPresetCatalog.Populate(_tokenOption);
        _confirmDialog = new ConfirmationDialog { Name = "ConfirmActionDialog", CancelButtonText = "Cancelar" };
        AddChild(_confirmDialog);
        BindEvents(true);
    }

    public override void _ExitTree() => BindEvents(false);

    public void ClearLog() => _logPanel.Clear();

    public void UpdateState(PlayerViewState state, IReadOnlyList<GameEvent> events, DeckCatalogService catalog)
    {
        _stackPanel.Render(state, catalog);
        _logPanel.AppendEvents(events);

        var isHost = state.ViewerPlayerId == 0;
        var viewerLost = state.Players.FirstOrDefault(p => p.PlayerId == state.ViewerPlayerId)?.HasLost == true;
        _refereeToggle.Visible = isHost;
        _restartButton.Visible = isHost;
        _undoButton.Disabled = !isHost || state.UndoCount == 0;
        _concedeButton.Disabled = viewerLost;
        SyncTargetPlayers(state.Players);
        _sandboxPanel.UpdateState(state, catalog);
    }

    public void AppendWarning(string text) => _logPanel.AppendWarning(text);

    private void SyncTargetPlayers(IReadOnlyList<PlayerPublicView> players)
    {
        if (_targetOption.ItemCount == players.Count) return;
        _targetOption.Clear();
        foreach (var player in players) _targetOption.AddItem(player.Name, player.PlayerId);
    }


    private void BindEvents(bool subscribe)
    {
        if (subscribe)
        {
            _stackPanel.ItemHovered += OnStackItemHovered;
            _refereeToggle.Toggled += OnRefereeToggled;
            _minus5Button.Pressed += OnMinus5; _minus1Button.Pressed += OnMinus1; _plus1Button.Pressed += OnPlus1;
            _createTokenButton.Pressed += OnCreateToken; _undoButton.Pressed += OnUndoPressed;
            _sandboxPanel.ActionRequested += OnSandboxAction; _sandboxPanel.WarningRaised += AppendWarning;
            _targetOption.ItemSelected += OnTargetPlayerSelected;
            _concedeButton.Pressed += OnConcedePressed; _restartButton.Pressed += OnRestartPressed; _exitButton.Pressed += OnExitPressed; _optionsButton.Pressed += OnOptionsPressed;
            _confirmDialog.Confirmed += OnConfirmed; _confirmDialog.Canceled += OnConfirmDismissed;
            return;
        }
        _stackPanel.ItemHovered -= OnStackItemHovered;
        _refereeToggle.Toggled -= OnRefereeToggled;
        _minus5Button.Pressed -= OnMinus5; _minus1Button.Pressed -= OnMinus1; _plus1Button.Pressed -= OnPlus1;
        _createTokenButton.Pressed -= OnCreateToken; _undoButton.Pressed -= OnUndoPressed;
        _sandboxPanel.ActionRequested -= OnSandboxAction; _sandboxPanel.WarningRaised -= AppendWarning;
        _targetOption.ItemSelected -= OnTargetPlayerSelected;
        _concedeButton.Pressed -= OnConcedePressed; _restartButton.Pressed -= OnRestartPressed; _exitButton.Pressed -= OnExitPressed; _optionsButton.Pressed -= OnOptionsPressed;
        _confirmDialog.Confirmed -= OnConfirmed; _confirmDialog.Canceled -= OnConfirmDismissed;
    }

    private int SelectedTargetId => _targetOption.ItemCount > 0 ? _targetOption.GetSelectedId() : 0;
    private void OnStackItemHovered(StackItemView item) => StackItemHovered?.Invoke(item);
    private void OnRefereeToggled(bool on) => _refereeBox.Visible = on;
    private void OnMinus5() => RefereeActionRequested?.Invoke(new RefereeAdjustLifeAction(0, SelectedTargetId, -5));
    private void OnMinus1() => RefereeActionRequested?.Invoke(new RefereeAdjustLifeAction(0, SelectedTargetId, -1));
    private void OnPlus1() => RefereeActionRequested?.Invoke(new RefereeAdjustLifeAction(0, SelectedTargetId, 1));
    private void OnCreateToken()
    {
        var selectedId = _tokenOption.GetSelectedId();
        if (RefereeTokenPresetCatalog.Get(selectedId) is not { } token) return;
        RefereeActionRequested?.Invoke(new RefereeCreateTokenAction(0, SelectedTargetId, token.Name, token.Power, token.Toughness, token.Keywords));
    }
    private void OnUndoPressed() => UndoRequested?.Invoke();
    private void OnSandboxAction(PlayerAction action) => RefereeActionRequested?.Invoke(action);
    private void OnTargetPlayerSelected(long _) => _sandboxPanel.RefreshAutoPassButton();
    private void OnOptionsPressed() => OptionsRequested?.Invoke();

    private void OnConcedePressed() =>
        Ask("Conceder partida", "¿Conceder la partida? Quedarás eliminado.", "Conceder", () => ConcedeRequested?.Invoke());

    private void OnRestartPressed() =>
        Ask("Reiniciar partida", "¿Reiniciar la partida en curso? Se perderá el estado actual.", "Reiniciar", () => RestartRequested?.Invoke());

    private void OnExitPressed() =>
        Ask("Salir de la partida", "¿Salir de la partida y volver al Lobby?", "Salir", () => ExitRequested?.Invoke());

    private void Ask(string title, string text, string confirmText, Action onConfirm)
    {
        _pendingConfirm = onConfirm;
        _confirmDialog.Title = title;
        _confirmDialog.DialogText = text;
        _confirmDialog.OkButtonText = confirmText;
        _confirmDialog.PopupCentered();
    }

    private void OnConfirmed()
    {
        var action = _pendingConfirm;
        _pendingConfirm = null;
        action?.Invoke();
    }

    private void OnConfirmDismissed() => _pendingConfirm = null;
}
