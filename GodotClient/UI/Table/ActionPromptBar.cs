using System;
using System.Collections.Generic;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Modal flotante centrado para elecciones pendientes del motor (opciones, objetivos, esperas y avisos).
/// </summary>
public partial class ActionPromptBar : PanelContainer
{
    private readonly List<(Button Button, Action Handler)> _dynamicButtons = [];
    private Label _promptLabel = null!;
    private ScrollContainer _optionsScroll = null!;
    private HFlowContainer _optionsRow = null!;
    private Button _cancelButton = null!;
    private ActionFeedbackBanner _feedbackBanner = null!;
    private bool _hasActivePrompt;

    public event Action<PlayerAction?>? OptionTriggered;
    public event Action? Cancelled;

    public override void _Ready()
    {
        _promptLabel = GetNode<Label>("Margin/VBox/HeaderRow/PromptLabel");
        _optionsScroll = GetNode<ScrollContainer>("Margin/VBox/OptionsScroll");
        _optionsRow = GetNode<HFlowContainer>("Margin/VBox/OptionsScroll/OptionsRow");
        _cancelButton = GetNode<Button>("Margin/VBox/HeaderRow/CancelButton");
        _feedbackBanner = GetNode<ActionFeedbackBanner>("Margin/VBox/FeedbackBanner");
        _cancelButton.Pressed += OnCancelPressed;
        _feedbackBanner.Dismissed += OnFeedbackDismissed;
    }

    public override void _ExitTree()
    {
        _cancelButton.Pressed -= OnCancelPressed;
        _feedbackBanner.Dismissed -= OnFeedbackDismissed;
        ClearOptionButtons();
    }

    public void ShowFeedback(string message)
    {
        if (!_hasActivePrompt) HidePromptControls();
        _feedbackBanner.ShowMessage(message);
        Visible = true;
    }

    public void UpdateState(PlayerViewState state, TableActionPromptState ps, bool suppressCardPrompt = false)
    {
        ClearOptionButtons();
        _hasActivePrompt = state.PendingLibrarySearch is not null || !string.IsNullOrWhiteSpace(state.WaitingForLibrarySearchPlayerName)
            || state.PendingCardChoice is not null || !string.IsNullOrWhiteSpace(state.WaitingForCardChoicePlayerName)
            || state.PendingOptionChoice is not null || !string.IsNullOrWhiteSpace(state.WaitingForOptionChoicePlayerName)
            || state.PendingTargetChoice is not null || !string.IsNullOrWhiteSpace(state.WaitingForTargetChoicePlayerName)
            || ps.HasPendingPrompt && !suppressCardPrompt;

        if (state.PendingLibrarySearch is null && !string.IsNullOrWhiteSpace(state.WaitingForLibrarySearchPlayerName))
        { ShowWaitingMessage($"Esperando a que {state.WaitingForLibrarySearchPlayerName} busque en su biblioteca..."); return; }
        if (state.PendingCardChoice is null && !string.IsNullOrWhiteSpace(state.WaitingForCardChoicePlayerName))
        { ShowWaitingMessage($"Esperando a que {state.WaitingForCardChoicePlayerName} elija cartas..."); return; }
        if (state.PendingOptionChoice is { } optionChoice)
        { ShowPromptContent(PendingOptionPromptBuilder.Build(state, optionChoice), allowCancel: false); return; }
        if (!string.IsNullOrWhiteSpace(state.WaitingForOptionChoicePlayerName))
        { ShowWaitingMessage($"Esperando a que {state.WaitingForOptionChoicePlayerName} elija una opción..."); return; }
        if (state.PendingTargetChoice is { } targetChoice)
        { ShowPromptContent(PendingTargetPromptBuilder.Build(state, targetChoice), allowCancel: false); return; }
        if (!string.IsNullOrWhiteSpace(state.WaitingForTargetChoicePlayerName))
        { ShowWaitingMessage($"Esperando a que {state.WaitingForTargetChoicePlayerName} elija un objetivo..."); return; }

        Visible = _hasActivePrompt || _feedbackBanner.Visible;
        if (!ps.HasPendingPrompt || suppressCardPrompt)
        {
            if (!_hasActivePrompt) HidePromptControls();
            return;
        }
        ShowPromptContent(ActionPromptOptionBuilder.Build(state, ps), allowCancel: true);
    }

    private void HidePromptControls()
    {
        _promptLabel.Visible = false;
        _cancelButton.Visible = false;
        _optionsScroll.Visible = false;
    }

    private void ShowWaitingMessage(string text)
    {
        Visible = true;
        _promptLabel.Visible = true;
        _cancelButton.Visible = false;
        _promptLabel.Text = text;
        _optionsScroll.Visible = false;
    }

    private void ShowPromptContent(ActionPromptContent content, bool allowCancel)
    {
        Visible = true;
        _promptLabel.Visible = true;
        _cancelButton.Visible = allowCancel;
        _promptLabel.Text = content.Title;
        foreach (var option in content.Options) AddOptionButton(option);

        var count = content.Options.Count;
        _optionsScroll.Visible = count > 0;
        _optionsScroll.ScrollVertical = 0;
        if (count > 0) _optionsScroll.CustomMinimumSize = new Vector2(0, count > 4 ? 120 : 62);
    }

    private void AddOptionButton(PromptOption option)
    {
        Action handler = () => OptionTriggered?.Invoke(option.Execute());
        var button = PromptOptionButtonFactory.Create(option, handler);
        _optionsRow.AddChild(button);
        _dynamicButtons.Add((button, handler));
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

    private void OnFeedbackDismissed()
    {
        if (!_hasActivePrompt) Visible = false;
    }
}
