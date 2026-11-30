using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Events;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Panel lateral derecho: muestra la Pila LIFO, Log de eventos, Modo Árbitro y controles de partida.
/// </summary>
public partial class TableSidebarPanel : PanelContainer
{
    private Label _stackLabel = null!;
    private RichTextLabel _logText = null!;
    private Button _refereeToggle = null!;
    private VBoxContainer _refereeBox = null!;
    private OptionButton _targetOption = null!;
    private Button _minus5Button = null!;
    private Button _minus1Button = null!;
    private Button _plus1Button = null!;
    private LineEdit _tokenNameEdit = null!;
    private Button _createTokenButton = null!;
    private Button _undoButton = null!;
    private Button _concedeButton = null!;
    private Button _restartButton = null!;
    private Button _exitButton = null!;

    public event Action<PlayerAction>? RefereeActionRequested;
    public event Action? UndoRequested;
    public event Action? ConcedeRequested;
    public event Action? RestartRequested;
    public event Action? ExitRequested;

    public override void _Ready()
    {
        const string vb = "Margin/VBox";
        _stackLabel = GetNode<Label>($"{vb}/StackScroll/StackListLabel");
        _logText = GetNode<RichTextLabel>($"{vb}/LogRichText");
        _refereeToggle = GetNode<Button>($"{vb}/RefereeToggle");
        _refereeBox = GetNode<VBoxContainer>($"{vb}/RefereeBox");
        _targetOption = GetNode<OptionButton>($"{vb}/RefereeBox/TargetOption");
        _minus5Button = GetNode<Button>($"{vb}/RefereeBox/LifeRow/Minus5Button");
        _minus1Button = GetNode<Button>($"{vb}/RefereeBox/LifeRow/Minus1Button");
        _plus1Button = GetNode<Button>($"{vb}/RefereeBox/LifeRow/Plus1Button");
        _tokenNameEdit = GetNode<LineEdit>($"{vb}/RefereeBox/TokenRow/TokenNameEdit");
        _createTokenButton = GetNode<Button>($"{vb}/RefereeBox/TokenRow/CreateTokenButton");
        _undoButton = GetNode<Button>($"{vb}/RefereeBox/UndoButton");
        _concedeButton = GetNode<Button>($"{vb}/MatchControlsRow/ConcedeButton");
        _restartButton = GetNode<Button>($"{vb}/MatchControlsRow/RestartButton");
        _exitButton = GetNode<Button>($"{vb}/MatchControlsRow/ExitButton");
        BindEvents(true);
    }

    public override void _ExitTree() => BindEvents(false);

    public void ClearLog() => _logText.Clear();

    public void UpdateState(PlayerViewState state, IReadOnlyList<GameEvent> events)
    {
        _stackLabel.Text = state.Stack.Count == 0
            ? "(Vacía)"
            : string.Join("\n", state.Stack.Reverse().Select((item, idx) => $"{idx + 1}. {item.CardName} (J{item.ControllerId + 1})"));

        var isHost = state.ViewerPlayerId == 0;
        var viewerLost = state.Players.FirstOrDefault(p => p.PlayerId == state.ViewerPlayerId)?.HasLost == true;
        _refereeToggle.Visible = isHost;
        _restartButton.Visible = isHost;
        _undoButton.Disabled = !isHost || state.UndoCount == 0;
        _concedeButton.Disabled = viewerLost;
        SyncTargetPlayers(state.Players);
        AppendEvents(events);
    }

    public void AppendWarning(string text) => _logText.AppendText($"[color=orange]{text}[/color]\n");

    private void SyncTargetPlayers(IReadOnlyList<PlayerPublicView> players)
    {
        if (_targetOption.ItemCount == players.Count) return;
        _targetOption.Clear();
        foreach (var player in players) _targetOption.AddItem(player.Name, player.PlayerId);
    }

    private void AppendEvents(IReadOnlyList<GameEvent> events)
    {
        foreach (var ev in events)
        {
            if (ev is RefereeOverrideAppliedEvent ro && ro.Description.Contains("reiniciada", StringComparison.OrdinalIgnoreCase))
                _logText.Clear();
            _logText.AppendText($"• {FormatEvent(ev)}\n");
        }
    }

    private static string FormatEvent(GameEvent ev) => ev switch
    {
        TurnStartedEvent t => $"Turno {t.TurnNumber} (Jugador {t.ActivePlayerId + 1})",
        PhaseChangedEvent p => $"Paso: {p.Phase} / {p.Step}",
        PriorityChangedEvent pr => $"Prioridad -> Jugador {pr.PlayerId + 1}",
        CardDrawnEvent d => $"Jugador {d.PlayerId + 1} robó una carta",
        SpellPutOnStackEvent s => $"En pila: carta #{s.CardInstanceId} (J{s.ControllerId + 1})",
        PermanentEnteredBattlefieldEvent pe => $"Entró al campo: {pe.CardName} (J{pe.ControllerId + 1})",
        DamageDealtEvent dm => $"Daño: {dm.Amount} -> #{dm.TargetId}{(dm.IsCommanderDamage ? " [CMDR]" : "")}",
        LifeChangedEvent lc => $"Vida J{lc.PlayerId + 1}: {lc.OldLife} -> {lc.NewLife}",
        PlayerLostEvent pl => $"J{pl.PlayerId + 1} perdió ({pl.Reason})",
        RefereeOverrideAppliedEvent ro => $"[Árbitro] {ro.Description}",
        MulliganPhaseStartedEvent => "Fase de Mulligan iniciada (1.º gratis)",
        MulliganTakenEvent mt => $"Jugador {mt.PlayerId + 1} hizo Mulligan #{mt.MulliganCount}{(mt.IsFreeMulligan ? " (Gratis)" : "")}",
        OpeningHandKeptEvent ok => $"Jugador {ok.PlayerId + 1} conservó mano{(ok.BottomedCardsCount > 0 ? $" ({ok.BottomedCardsCount} al fondo)" : "")}",
        AbilityActivatedEvent aa => $"Habilidad en pila: {aa.AbilityLabel} (J{aa.ControllerId + 1})",
        TriggerPutOnStackEvent tr => $"Disparo en pila: {tr.TriggerLabel} (J{tr.ControllerId + 1})",
        PermanentSacrificedEvent ps => $"Sacrificado: {ps.CardName} (J{ps.ControllerId + 1})",
        EquipmentAttachedEvent ea => $"Equipo #{ea.EquipmentId} anexado a #{ea.TargetCreatureId}",
        PermanentTransformedEvent pt => $"Transformado: {pt.NewName}",
        ManaUndoneEvent mu => $"J{mu.PlayerId + 1} deshizo agregar maná",
        LibrarySearchRequestedEvent ls => $"J{ls.PlayerId + 1} busca en biblioteca ({ls.SourceName})",
        LibrarySearchResolvedEvent lr => $"J{lr.PlayerId + 1} eligió {lr.SelectedCount} carta(s) y barajó",
        _ => ev.GetType().Name
    };

    private void BindEvents(bool subscribe)
    {
        if (subscribe)
        {
            _refereeToggle.Toggled += OnRefereeToggled;
            _minus5Button.Pressed += OnMinus5; _minus1Button.Pressed += OnMinus1; _plus1Button.Pressed += OnPlus1;
            _createTokenButton.Pressed += OnCreateToken; _undoButton.Pressed += OnUndoPressed;
            _concedeButton.Pressed += OnConcedePressed; _restartButton.Pressed += OnRestartPressed; _exitButton.Pressed += OnExitPressed;
            return;
        }
        _refereeToggle.Toggled -= OnRefereeToggled;
        _minus5Button.Pressed -= OnMinus5; _minus1Button.Pressed -= OnMinus1; _plus1Button.Pressed -= OnPlus1;
        _createTokenButton.Pressed -= OnCreateToken; _undoButton.Pressed -= OnUndoPressed;
        _concedeButton.Pressed -= OnConcedePressed; _restartButton.Pressed -= OnRestartPressed; _exitButton.Pressed -= OnExitPressed;
    }

    private int SelectedTargetId => _targetOption.ItemCount > 0 ? _targetOption.GetSelectedId() : 0;
    private void OnRefereeToggled(bool on) => _refereeBox.Visible = on;
    private void OnMinus5() => RefereeActionRequested?.Invoke(new RefereeAdjustLifeAction(0, SelectedTargetId, -5));
    private void OnMinus1() => RefereeActionRequested?.Invoke(new RefereeAdjustLifeAction(0, SelectedTargetId, -1));
    private void OnPlus1() => RefereeActionRequested?.Invoke(new RefereeAdjustLifeAction(0, SelectedTargetId, 1));
    private void OnCreateToken() => RefereeActionRequested?.Invoke(new RefereeCreateTokenAction(0, SelectedTargetId, _tokenNameEdit.Text, 3, 3));
    private void OnUndoPressed() => UndoRequested?.Invoke();
    private void OnConcedePressed() => ConcedeRequested?.Invoke();
    private void OnRestartPressed() => RestartRequested?.Invoke();
    private void OnExitPressed() => ExitRequested?.Invoke();
}
