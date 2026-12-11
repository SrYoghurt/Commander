using System;
using System.Linq;
using Godot;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Barra interactiva para decidir Mulligan o conservar mano inicial (incluyendo cartas al fondo).
/// </summary>
public partial class MulliganPromptBar : PanelContainer
{
    private Label _promptLabel = null!;
    private Button _takeMulliganButton = null!;
    private Button _keepHandButton = null!;

    public event Action? TakeMulliganRequested;
    public event Action? KeepHandRequested;

    public override void _Ready()
    {
        _promptLabel = GetNode<Label>("Margin/HBox/PromptLabel");
        _takeMulliganButton = GetNode<Button>("Margin/HBox/ButtonsRow/TakeMulliganButton");
        _keepHandButton = GetNode<Button>("Margin/HBox/ButtonsRow/KeepHandButton");
        _takeMulliganButton.Pressed += OnTakeMulliganPressed;
        _keepHandButton.Pressed += OnKeepHandPressed;
    }

    public override void _ExitTree()
    {
        _takeMulliganButton.Pressed -= OnTakeMulliganPressed;
        _keepHandButton.Pressed -= OnKeepHandPressed;
    }

    public void UpdateState(PlayerViewState state, int selectedBottomCount)
    {
        Visible = state.IsInMulliganPhase;
        if (!state.IsInMulliganPhase)
        {
            return;
        }

        if (state.ViewerHasKeptOpeningHand)
        {
            RenderWaitingState(state);
            return;
        }

        RenderDecisionState(state, selectedBottomCount);
    }

    private void RenderWaitingState(PlayerViewState state)
    {
        var pending = state.Players
            .Where(p => !p.HasLost && !p.HasKeptOpeningHand)
            .Select(p => p.Name);
        _promptLabel.Text = $"Conservaste tu mano. Esperando a: {string.Join(", ", pending)}";
        _takeMulliganButton.Visible = false;
        _keepHandButton.Visible = false;
    }

    private void RenderDecisionState(PlayerViewState state, int selectedBottomCount)
    {
        var required = state.ViewerRequiredBottomCount;
        var canMulligan = state.ViewerHand.Count > 0 && required < state.ViewerHand.Count;

        _promptLabel.Text = BuildPromptText(state, selectedBottomCount);
        _takeMulliganButton.Visible = true;
        _takeMulliganButton.Disabled = !canMulligan;
        _takeMulliganButton.Text = state.ViewerMulligansTaken == 0
            ? "Mulligan (Gratis)"
            : $"Mulligan (quedas con {Math.Max(0, state.ViewerHand.Count - state.ViewerMulligansTaken)})";

        _keepHandButton.Visible = true;
        _keepHandButton.Disabled = selectedBottomCount != required;
        _keepHandButton.Text = required > 0
            ? $"Conservar mano ({selectedBottomCount}/{required})"
            : "Conservar mano (7)";
    }

    private static string BuildPromptText(PlayerViewState state, int selectedBottomCount)
    {
        if (state.ViewerMulligansTaken == 0)
        {
            return "Mulligan: Tu primer mulligan en Commander es gratis (7 cartas).";
        }

        if (state.ViewerRequiredBottomCount == 0)
        {
            return "Mulligan #1 (Gratis): Puedes conservar estas 7 cartas o pedir otro mulligan (-1 carta).";
        }

        return $"Mulligan #{state.ViewerMulligansTaken}: Haz clic en {state.ViewerRequiredBottomCount} carta(s) de tu mano para enviar al fondo ({selectedBottomCount}/{state.ViewerRequiredBottomCount}).";
    }

    private void OnTakeMulliganPressed() => TakeMulliganRequested?.Invoke();
    private void OnKeepHandPressed() => KeepHandRequested?.Invoke();
}
