using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Barra compacta con estado de fase, acceso directo para pasar prioridad, acciones de combate y menú de turno.
/// </summary>
public partial class PhaseStopBar : PanelContainer
{
    private const int ActionEndTurn = 101, ActionToggleAutoPass = 102, ActionPassBots = 103;
    private const int StopResetDefault = 200, StopClearAll = 201;

    private static readonly (TurnStep Step, string Label)[] VisibleSteps =
    [
        (TurnStep.Upkeep, "Mantenimiento (Upkeep)"), (TurnStep.Draw, "Robo (Draw)"),
        (TurnStep.Main1, "Fase Principal 1"), (TurnStep.BeginningOfCombat, "Inicio de Combate"),
        (TurnStep.DeclareAttackers, "Declarar Atacantes"), (TurnStep.DeclareBlockers, "Declarar Bloqueadores"),
        (TurnStep.CombatDamage, "Daño de Combate"), (TurnStep.EndOfCombat, "Fin de Combate"),
        (TurnStep.Main2, "Fase Principal 2"), (TurnStep.EndStep, "Paso Final (End Step)")
    ];

    private readonly HashSet<TurnStep> _stops = [TurnStep.Main1, TurnStep.DeclareAttackers, TurnStep.DeclareBlockers, TurnStep.Main2];
    private Button _phaseButton = null!, _passPriorityButton = null!, _confirmCombatButton = null!, _attackAllButton = null!, _turnActionButton = null!;
    private Label _priorityLabel = null!;
    private PopupMenu _stopsPopup = null!, _turnActionPopup = null!;
    private PlayerViewState? _lastState;
    private bool _hasBots;

    public event Action? PassPriorityRequested, EndTurnRequested, PassBotsRequested, ConfirmCombatRequested, AttackAllRequested;
    public event Action<bool>? AutoPassToggled;
    public bool HasStopOn(TurnStep step) => _stops.Contains(step);

    public override void _Ready()
    {
        _phaseButton = GetNode<Button>("Margin/HBox/PhaseButton"); _priorityLabel = GetNode<Label>("Margin/HBox/PriorityLabel");
        _passPriorityButton = GetNode<Button>("Margin/HBox/PassPriorityButton"); _confirmCombatButton = GetNode<Button>("Margin/HBox/ConfirmCombatButton");
        _attackAllButton = GetNode<Button>("Margin/HBox/AttackAllButton"); _turnActionButton = GetNode<Button>("Margin/HBox/TurnActionButton");
        _stopsPopup = GetNode<PopupMenu>("StopsPopup"); _turnActionPopup = GetNode<PopupMenu>("TurnActionPopup");
        BindEvents(true);
    }

    public override void _ExitTree() => BindEvents(false);

    public void UpdateState(PlayerViewState state, int pendingCombatCount, bool hasBots = false, bool hasPendingPrompt = false, int eligibleAttackerCount = 0)
    {
        _lastState = state;
        _hasBots = hasBots;
        var isMyPriority = !state.IsInMulliganPhase && state.PriorityPlayerId == state.ViewerPlayerId;
        var viewerAutoPass = state.Players.FirstOrDefault(p => p.PlayerId == state.ViewerPlayerId)?.AutoPassTurn == true;
        var prioName = FindPlayerName(state, state.PriorityPlayerId);

        RefreshPhaseButton(state);
        _priorityLabel.Text = state.IsInMulliganPhase ? "Fase de Mulligan" : (isMyPriority ? "● Tu prioridad" : $"Esperando a {prioName}");
        _priorityLabel.TooltipText = _priorityLabel.Text;
        _priorityLabel.AddThemeColorOverride("font_color", isMyPriority ? new Color(0.45f, 0.94f, 0.58f) : new Color(0.68f, 0.74f, 0.84f));

        var canAttack = state.CurrentStep == TurnStep.DeclareAttackers && state.ActivePlayerId == state.ViewerPlayerId && !state.AttackersDeclared;
        var canBlock = state.CurrentStep == TurnStep.DeclareBlockers && state.ActivePlayerId != state.ViewerPlayerId;
        _confirmCombatButton.Visible = isMyPriority && (canAttack || canBlock);
        _confirmCombatButton.Text = state.CurrentStep == TurnStep.DeclareAttackers ? $"Atacar ({pendingCombatCount})" : $"Bloquear ({pendingCombatCount})";
        _attackAllButton.Visible = isMyPriority && canAttack;
        _attackAllButton.Disabled = eligibleAttackerCount <= 0;
        _attackAllButton.Text = eligibleAttackerCount > 0 ? $"Atacar con todo ({eligibleAttackerCount})" : "Atacar con todo";
        _attackAllButton.TooltipText = eligibleAttackerCount > 0 ? $"Declarar ataque con todas tus criaturas disponibles ({eligibleAttackerCount})." : "No tienes criaturas disponibles para atacar.";

        _passPriorityButton.Disabled = !isMyPriority || hasPendingPrompt;
        _passPriorityButton.TooltipText = hasPendingPrompt ? "Completa o cancela la elección pendiente antes de pasar prioridad."
            : isMyPriority ? "Pasar prioridad. Atajo de teclado: Espacio." : "Solo puedes pasar prioridad cuando te corresponde.";
        _turnActionButton.Disabled = state.IsInMulliganPhase;
        _turnActionButton.TooltipText = state.IsInMulliganPhase ? "Las acciones de turno están disponibles después del Mulligan." : "Acciones de turno. F6 alterna Auto-Pass.";
        _turnActionButton.Text = viewerAutoPass ? "Auto-Pass ▾" : (hasBots ? "Turno / Bots ▾" : "Turno ▾");
        _turnActionButton.Modulate = isMyPriority ? new Color(1.0f, 0.92f, 0.62f) : Colors.White;
    }

    private void RefreshPhaseButton(PlayerViewState state)
    {
        var stepLabel = VisibleSteps.FirstOrDefault(s => s.Step == state.CurrentStep).Label ?? state.CurrentStep.ToString();
        var stopBadge = _stops.Contains(state.CurrentStep) ? " ⏸" : string.Empty;
        _phaseButton.Text = $"T{state.TurnNumber} • {stepLabel} ({FindPlayerName(state, state.ActivePlayerId)}){stopBadge}  ▾";
        _phaseButton.TooltipText = $"{_phaseButton.Text}\nClic para configurar paradas automáticas ({_stops.Count} activas).";
        _phaseButton.Modulate = state.CurrentPhase == TurnPhase.Combat ? new Color(1.0f, 0.82f, 0.68f) : Colors.White;
    }

    private void OnPhaseButtonPressed()
    {
        _stopsPopup.Clear();
        for (var i = 0; i < VisibleSteps.Length; i++)
        {
            var (step, label) = VisibleSteps[i];
            _stopsPopup.AddCheckItem(_lastState?.CurrentStep == step ? $"{label}  ◀" : label, i);
            _stopsPopup.SetItemChecked(_stopsPopup.ItemCount - 1, _stops.Contains(step));
        }
        _stopsPopup.AddSeparator();
        _stopsPopup.AddItem("Restaurar paradas por defecto", StopResetDefault);
        _stopsPopup.AddItem("Quitar todas las paradas", StopClearAll);
        PopupBelow(_stopsPopup, _phaseButton);
    }

    private void OnTurnActionButtonPressed()
    {
        if (_lastState is null || _lastState.IsInMulliganPhase) return;
        TurnActionMenuBuilder.Populate(_turnActionPopup, _lastState, _hasBots);
        PopupBelow(_turnActionPopup, _turnActionButton);
    }

    private void OnStopPopupIdPressed(long id)
    {
        if (id == StopResetDefault) { _stops.Clear(); _stops.UnionWith([TurnStep.Main1, TurnStep.DeclareAttackers, TurnStep.DeclareBlockers, TurnStep.Main2]); }
        else if (id == StopClearAll) _stops.Clear();
        else if (id >= 0 && id < VisibleSteps.Length)
        {
            var step = VisibleSteps[id].Step;
            if (!_stops.Add(step)) _stops.Remove(step);
            _stopsPopup.SetItemChecked((int)id, _stops.Contains(step));
        }
        if (_lastState is not null) RefreshPhaseButton(_lastState);
    }

    private void OnTurnActionIdPressed(long id)
    {
        if (id == ActionEndTurn) EndTurnRequested?.Invoke();
        else if (id == ActionPassBots) PassBotsRequested?.Invoke();
        else if (id == ActionToggleAutoPass)
            AutoPassToggled?.Invoke(_lastState?.Players.FirstOrDefault(p => p.PlayerId == _lastState.ViewerPlayerId)?.AutoPassTurn != true);
    }

    private void BindEvents(bool on)
    {
        if (on) { _phaseButton.Pressed += OnPhaseButtonPressed; _passPriorityButton.Pressed += OnPassPriorityPressed; _turnActionButton.Pressed += OnTurnActionButtonPressed; _confirmCombatButton.Pressed += OnConfirmCombat; _attackAllButton.Pressed += OnAttackAll; _stopsPopup.IdPressed += OnStopPopupIdPressed; _turnActionPopup.IdPressed += OnTurnActionIdPressed; }
        else { _phaseButton.Pressed -= OnPhaseButtonPressed; _passPriorityButton.Pressed -= OnPassPriorityPressed; _turnActionButton.Pressed -= OnTurnActionButtonPressed; _confirmCombatButton.Pressed -= OnConfirmCombat; _attackAllButton.Pressed -= OnAttackAll; _stopsPopup.IdPressed -= OnStopPopupIdPressed; _turnActionPopup.IdPressed -= OnTurnActionIdPressed; }
    }

    private static string FindPlayerName(PlayerViewState s, int id) => s.Players.FirstOrDefault(p => p.PlayerId == id)?.Name ?? $"J{id + 1}";
    private static void PopupBelow(PopupMenu popup, Control anchor) { popup.ResetSize(); popup.Position = WindowBoundsGuard.ClampPopupPosition(popup, anchor.GetGlobalRect(), anchor.GetViewportRect()); popup.Popup(); }
    private void OnPassPriorityPressed() => PassPriorityRequested?.Invoke();
    private void OnConfirmCombat() => ConfirmCombatRequested?.Invoke();
    private void OnAttackAll() => AttackAllRequested?.Invoke();
}
