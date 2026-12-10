using System;
using System.Collections.Generic;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Actions;

namespace GodotClient.UI.Table;

public partial class CardActionPrompt : PanelContainer
{
    private readonly List<(Button Button, Action Handler)> _buttons = [];
    private Label _title = null!;
    private VBoxContainer _options = null!;
    private ScrollContainer _scroll = null!;
    private Button _closeButton = null!;
    private Control? _anchor;

    public event Action<PlayerAction?>? OptionTriggered;
    public event Action? Cancelled;

    public override void _Ready()
    {
        _title = GetNode<Label>("Margin/Content/Header/Title");
        _options = GetNode<VBoxContainer>("Margin/Content/OptionsScroll/Options");
        _scroll = GetNode<ScrollContainer>("Margin/Content/OptionsScroll");
        _closeButton = GetNode<Button>("Margin/Content/Header/CloseButton");
        _closeButton.Pressed += OnCancelled;
    }

    public override void _ExitTree()
    {
        _closeButton.Pressed -= OnCancelled;
        ClearButtons();
    }

    public void ShowFor(Control anchor, ActionPromptContent content)
    {
        _anchor = anchor;
        _title.Text = content.Title;
        ClearButtons();
        foreach (var option in content.Options)
        {
            Action handler = () => OptionTriggered?.Invoke(option.Execute());
            var button = PromptOptionButtonFactory.Create(option, handler);
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _options.AddChild(button);
            _buttons.Add((button, handler));
        }

        _scroll.CustomMinimumSize = new Vector2(0, Math.Clamp(content.Options.Count * 52, 48, 208));
        Visible = true;
        CallDeferred(nameof(PlaceNearAnchor));
    }

    public void HidePrompt()
    {
        Visible = false;
        _anchor = null;
        ClearButtons();
    }

    private void PlaceNearAnchor()
    {
        if (!Visible || !GodotObject.IsInstanceValid(_anchor)) return;
        var viewport = GetViewportRect().Size;
        var available = new Vector2(Math.Max(0, viewport.X - 16), Math.Max(0, viewport.Y - 16));
        Size = new Vector2(Math.Min(Math.Max(280, GetCombinedMinimumSize().X), available.X),
            Math.Min(Math.Max(100, GetCombinedMinimumSize().Y), available.Y));

        var anchorRect = _anchor!.GetGlobalRect();
        var globalPosition = new Vector2(anchorRect.Position.X, anchorRect.End.Y + 6);
        if (globalPosition.Y + Size.Y > viewport.Y) globalPosition.Y = anchorRect.Position.Y - Size.Y - 6;
        globalPosition.X = Math.Clamp(globalPosition.X, 8, Math.Max(8, viewport.X - Size.X - 8));
        globalPosition.Y = Math.Clamp(globalPosition.Y, 8, Math.Max(8, viewport.Y - Size.Y - 8));
        Position = GetGlobalTransformWithCanvas().AffineInverse() * globalPosition;
    }

    private void ClearButtons()
    {
        foreach (var (button, handler) in _buttons)
        {
            if (!GodotObject.IsInstanceValid(button)) continue;
            button.Pressed -= handler;
            button.QueueFree();
        }

        _buttons.Clear();
    }

    private void OnCancelled() => Cancelled?.Invoke();
}