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
    private const int MaxOptionChars = 54;
    private readonly List<(Button Button, Action Handler)> _dynamicButtons = [];
    private Label _promptLabel = null!;
    private ScrollContainer _optionsScroll = null!;
    private HFlowContainer _optionsRow = null!;
    private Button _cancelButton = null!;

    public event Action<PlayerAction?>? OptionTriggered;
    public event Action? Cancelled;

    public override void _Ready()
    {
        _promptLabel = GetNode<Label>("Margin/VBox/HeaderRow/PromptLabel");
        _optionsScroll = GetNode<ScrollContainer>("Margin/VBox/OptionsScroll");
        _optionsRow = GetNode<HFlowContainer>("Margin/VBox/OptionsScroll/OptionsRow");
        _cancelButton = GetNode<Button>("Margin/VBox/HeaderRow/CancelButton");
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
        if (state.PendingOptionChoice is { } optionChoice)
        {
            ShowPromptContent(PendingOptionPromptBuilder.Build(state, optionChoice), allowCancel: false);
            return;
        }
        if (!string.IsNullOrWhiteSpace(state.WaitingForOptionChoicePlayerName))
        {
            ShowWaitingMessage($"Esperando a que {state.WaitingForOptionChoicePlayerName} elija una opción...");
            return;
        }
        if (state.PendingTargetChoice is { } targetChoice)
        {
            ShowPromptContent(PendingTargetPromptBuilder.Build(state, targetChoice), allowCancel: false);
            return;
        }
        if (!string.IsNullOrWhiteSpace(state.WaitingForTargetChoicePlayerName))
        {
            ShowWaitingMessage($"Esperando a que {state.WaitingForTargetChoicePlayerName} elija un objetivo...");
            return;
        }

        Visible = ps.HasPendingPrompt;
        if (!ps.HasPendingPrompt) return;
        ShowPromptContent(ActionPromptOptionBuilder.Build(state, ps), allowCancel: true);
    }

    private void ShowWaitingMessage(string text)
    {
        Visible = true;
        _cancelButton.Visible = false;
        _promptLabel.Text = text;
        _optionsScroll.Visible = false;
    }

    private void ShowPromptContent(ActionPromptContent content, bool allowCancel)
    {
        Visible = true;
        _cancelButton.Visible = allowCancel;
        _promptLabel.Text = content.Title;
        foreach (var option in content.Options) AddOptionButton(option);

        var count = content.Options.Count;
        _optionsScroll.Visible = count > 0;
        _optionsScroll.ScrollVertical = 0;
        if (count > 0) _optionsScroll.CustomMinimumSize = new Vector2(0, count > 4 ? 50 : 28);
    }

    private void AddOptionButton(PromptOption option)
    {
        var displayText = option.Text.Length > MaxOptionChars ? $"{option.Text[..(MaxOptionChars - 1)]}…" : option.Text;
        var button = new Button { Text = displayText, TooltipText = option.Text, Disabled = option.Disabled };
        button.AddThemeFontSizeOverride("font_size", 11);
        if (option.AccentMana is ManaColor manaColor) ApplyManaButtonStyle(button, manaColor);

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
