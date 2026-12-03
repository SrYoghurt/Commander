using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Mana;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Barra dinámica para maná con color MTG, shocklands, habilidades, costes, modos, {X} y objetivos.
/// </summary>
public partial class ActionPromptBar : PanelContainer
{
    private readonly List<(Button Button, Action Handler)> _dynamicButtons = [];
    private Label _promptLabel = null!;
    private HFlowContainer _optionsRow = null!;
    private Button _cancelButton = null!;

    public event Action<PlayerAction?>? OptionTriggered;
    public event Action? Cancelled;

    public override void _Ready()
    {
        _promptLabel = GetNode<Label>("Margin/HBox/PromptLabel");
        _optionsRow = GetNode<HFlowContainer>("Margin/HBox/OptionsRow");
        _cancelButton = GetNode<Button>("Margin/HBox/CancelButton");
        _cancelButton.Pressed += OnCancelPressed;
    }

    public override void _ExitTree()
    {
        _cancelButton.Pressed -= OnCancelPressed;
        ClearOptionButtons();
    }

    public void UpdateState(PlayerViewState state, TableActionPromptState ps)
    {
        ClearOptionButtons();
        if (state.PendingLibrarySearch is null && !string.IsNullOrWhiteSpace(state.WaitingForLibrarySearchPlayerName))
        {
            ShowWaitingMessage($"Esperando a que {state.WaitingForLibrarySearchPlayerName} busque en su biblioteca...");
            return;
        }

        if (state.PendingCardChoice is null && !string.IsNullOrWhiteSpace(state.WaitingForCardChoicePlayerName))
        {
            ShowWaitingMessage($"Esperando a que {state.WaitingForCardChoicePlayerName} elija cartas...");
            return;
        }

        if (state.PendingTargetChoice is { } targetChoice)
        {
            RenderPendingTargetChoice(state, targetChoice);
            return;
        }

        if (!string.IsNullOrWhiteSpace(state.WaitingForTargetChoicePlayerName))
        {
            ShowWaitingMessage($"Esperando a que {state.WaitingForTargetChoicePlayerName} elija un objetivo...");
            return;
        }

        _cancelButton.Visible = true;
        Visible = ps.HasPendingPrompt;
        if (!ps.HasPendingPrompt) return;

        var content = ActionPromptOptionBuilder.Build(state, ps);
        _promptLabel.Text = content.Title;
        foreach (var option in content.Options)
        {
            AddOptionButton(option);
        }
    }

    private void ShowWaitingMessage(string text)
    {
        Visible = true;
        _cancelButton.Visible = false;
        _promptLabel.Text = text;
    }

    private void RenderPendingTargetChoice(PlayerViewState state, PendingTargetChoiceView tc)
    {
        Visible = true;
        _cancelButton.Visible = false;
        var cardHint = tc.EligibleCardIds.Count > 0 ? " (o haz clic en una criatura)" : string.Empty;
        _promptLabel.Text = $"{tc.SourceName}: {tc.PromptText}{cardHint}";

        foreach (var playerId in tc.EligiblePlayerIds)
        {
            var player = state.Players.FirstOrDefault(p => p.PlayerId == playerId);
            if (player is null) continue;
            var label = player.PlayerId == state.ViewerPlayerId ? $"Yo ({player.Name})" : player.Name;
            var capturedId = player.PlayerId;
            AddOptionButton(new PromptOption(label, () => new ResolveTargetChoiceAction(state.ViewerPlayerId, tc.ChoiceId, capturedId, TargetIsPlayer: true)));
        }

        if (tc.IsOptional)
            AddOptionButton(new PromptOption("No elegir", () => new ResolveTargetChoiceAction(state.ViewerPlayerId, tc.ChoiceId, null, TargetIsPlayer: true)));
    }

    private void AddOptionButton(PromptOption option)
    {
        var button = new Button { Text = option.Text, Disabled = option.Disabled };
        button.AddThemeFontSizeOverride("font_size", 12);
        if (option.AccentMana is ManaColor manaColor)
        {
            ApplyManaButtonStyle(button, manaColor);
        }

        Action handler = () => OptionTriggered?.Invoke(option.Execute());
        button.Pressed += handler;
        _optionsRow.AddChild(button);
        _dynamicButtons.Add((button, handler));
    }

    private static void ApplyManaButtonStyle(Button button, ManaColor color)
    {
        var palette = ManaVisualPalette.Get(color);
        button.AddThemeStyleboxOverride("normal", ManaVisualPalette.CreateButtonStyle(color));
        button.AddThemeStyleboxOverride("hover", ManaVisualPalette.CreateButtonStyle(color, hover: true));
        button.AddThemeStyleboxOverride("pressed", ManaVisualPalette.CreateButtonStyle(color));
        button.AddThemeColorOverride("font_color", palette.TextColor);
        button.AddThemeColorOverride("font_hover_color", palette.TextColor);
        button.AddThemeColorOverride("font_pressed_color", palette.TextColor);
    }

    private void ClearOptionButtons()
    {
        foreach (var (btn, handler) in _dynamicButtons)
        {
            if (!IsInstanceValid(btn)) continue;
            btn.Pressed -= handler;
            btn.QueueFree();
        }

        _dynamicButtons.Clear();
    }

    private void OnCancelPressed() => Cancelled?.Invoke();
}
