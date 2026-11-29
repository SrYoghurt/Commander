using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Barra de fases clickable para configurar paradas, pasar prioridad, F6 y confirmar combate.
/// </summary>
public partial class PhaseStopBar : PanelContainer
{
    private static readonly (TurnStep Step, string Label)[] VisibleSteps =
    [
        (TurnStep.Upkeep, "Upk"),
        (TurnStep.Draw, "Draw"),
        (TurnStep.Main1, "Main1"),
        (TurnStep.BeginningOfCombat, "BegCbt"),
        (TurnStep.DeclareAttackers, "Atk"),
        (TurnStep.DeclareBlockers, "Blk"),
        (TurnStep.CombatDamage, "Dmg"),
        (TurnStep.EndOfCombat, "EndCbt"),
        (TurnStep.Main2, "Main2"),
        (TurnStep.EndStep, "End")
    ];

    private readonly Dictionary<TurnStep, Button> _stepButtons = [];
    private readonly HashSet<TurnStep> _stops = [TurnStep.Main1, TurnStep.DeclareAttackers, TurnStep.DeclareBlockers, TurnStep.Main2];
    private Container _stepsRow = null!;
    private Button _confirmCombatButton = null!;
    private Button _passPriorityButton = null!;
    private Button _endTurnButton = null!;
    private Button _passBotsButton = null!;
    private Button _autoPassButton = null!;

    public event Action? PassPriorityRequested;
    public event Action? EndTurnRequested;
    public event Action? PassBotsRequested;
    public event Action<bool>? AutoPassToggled;
    public event Action? ConfirmCombatRequested;

    public bool HasStopOn(TurnStep step) => _stops.Contains(step);

    public override void _Ready()
    {
        _stepsRow = GetNode<Container>("Margin/HBox/StepsRow");
        _confirmCombatButton = GetNode<Button>("Margin/HBox/ConfirmCombatButton");
        _passPriorityButton = GetNode<Button>("Margin/HBox/PassPriorityButton");
        _endTurnButton = GetNode<Button>("Margin/HBox/EndTurnButton");
        _passBotsButton = GetNode<Button>("Margin/HBox/PassBotsButton");
        _autoPassButton = GetNode<Button>("Margin/HBox/AutoPassButton");

        BuildStepButtons();
        _confirmCombatButton.Pressed += OnConfirmCombat;
        _passPriorityButton.Pressed += OnPassPriority;
        _endTurnButton.Pressed += OnEndTurn;
        _passBotsButton.Pressed += OnPassBots;
        _autoPassButton.Toggled += OnAutoPassToggled;
    }

    public override void _ExitTree()
    {
        foreach (var (_, button) in _stepButtons)
        {
            if (IsInstanceValid(button)) button.QueueFree();
        }

        _confirmCombatButton.Pressed -= OnConfirmCombat;
        _passPriorityButton.Pressed -= OnPassPriority;
        _endTurnButton.Pressed -= OnEndTurn;
        _passBotsButton.Pressed -= OnPassBots;
        _autoPassButton.Toggled -= OnAutoPassToggled;
    }

    public void UpdateState(PlayerViewState state, int pendingCombatCount, bool hasBots = false)
    {
        var isMyPriority = !state.IsInMulliganPhase && state.PriorityPlayerId == state.ViewerPlayerId;
        var canEndTurn = isMyPriority && state.ActivePlayerId == state.ViewerPlayerId && state.Stack.Count == 0;
        var viewerAutoPass = state.Players.FirstOrDefault(p => p.PlayerId == state.ViewerPlayerId)?.AutoPassTurn == true;

        _passPriorityButton.Disabled = !isMyPriority;
        _endTurnButton.Disabled = !canEndTurn;
        _passBotsButton.Visible = hasBots;
        _passBotsButton.Disabled = state.IsInMulliganPhase || isMyPriority;
        _autoPassButton.Disabled = state.IsInMulliganPhase;
        _autoPassButton.SetPressedNoSignal(viewerAutoPass);

        var canAttack = state.CurrentStep == TurnStep.DeclareAttackers && state.ActivePlayerId == state.ViewerPlayerId && !state.AttackersDeclared;
        var canBlock = state.CurrentStep == TurnStep.DeclareBlockers && state.ActivePlayerId != state.ViewerPlayerId;
        _confirmCombatButton.Visible = isMyPriority && (canAttack || canBlock);
        _confirmCombatButton.Text = state.CurrentStep == TurnStep.DeclareAttackers
            ? $"Atacar ({pendingCombatCount})"
            : $"Bloquear ({pendingCombatCount})";

        foreach (var (step, label) in VisibleSteps)
        {
            var btn = _stepButtons[step];
            var marker = _stops.Contains(step) ? "• " : string.Empty;
            btn.Text = $"{marker}{label}";
            btn.Modulate = state.CurrentStep == step ? new Color(1.0f, 0.85f, 0.3f) : Colors.White;
        }
    }

    private void BuildStepButtons()
    {
        foreach (var (step, label) in VisibleSteps)
        {
            var button = new Button { Text = label, ToggleMode = true, ButtonPressed = _stops.Contains(step) };
            button.AddThemeFontSizeOverride("font_size", 11);
            var captured = step;
            button.Toggled += pressed => ToggleStop(captured, pressed);
            _stepsRow.AddChild(button);
            _stepButtons[step] = button;
        }
    }

    private void ToggleStop(TurnStep step, bool enabled)
    {
        if (enabled) _stops.Add(step);
        else _stops.Remove(step);
        _stepButtons[step].Text = $"{(enabled ? "• " : string.Empty)}{GetLabel(step)}";
    }

    private static string GetLabel(TurnStep step)
    {
        foreach (var (s, lbl) in VisibleSteps)
        {
            if (s == step) return lbl;
        }

        return step.ToString();
    }

    private void OnPassPriority() => PassPriorityRequested?.Invoke();
    private void OnEndTurn() => EndTurnRequested?.Invoke();
    private void OnPassBots() => PassBotsRequested?.Invoke();
    private void OnAutoPassToggled(bool pressed) => AutoPassToggled?.Invoke(pressed);
    private void OnConfirmCombat() => ConfirmCombatRequested?.Invoke();
}
