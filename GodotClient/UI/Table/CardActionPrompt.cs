using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Actions;

namespace GodotClient.UI.Table;

/// <summary>
/// Ventana modal flotante fija al centro de la pantalla para prompts de cartas, maná, habilidades y combate.
/// </summary>
public partial class CardActionPrompt : PanelContainer
{
    private readonly List<(Button Button, Action Handler)> _buttons = [];
    private Label _title = null!;
    private VBoxContainer _options = null!;
    private ScrollContainer _scroll = null!;
    private Button _closeButton = null!;
    private Tween? _openTween;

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
        _openTween?.Kill();
        _closeButton.Pressed -= OnCancelled;
        ClearButtons();
    }

    public void ShowFor(Control? _, ActionPromptContent content, bool allowCancel = true) =>
        ShowPrompt(content, allowCancel);

    public void ShowPrompt(ActionPromptContent content, bool allowCancel = true)
    {
        _title.Text = content.Title;
        _closeButton.Visible = allowCancel;
        ClearButtons();

        var manaOptions = content.Options.Where(o => o.ManaSymbolOnly).ToArray();
        var standardOptions = content.Options.Where(o => !o.ManaSymbolOnly).ToArray();
        if (manaOptions.Length > 0) AddManaMedallionRow(manaOptions);
        foreach (var option in standardOptions) AddStandardOption(option);

        var rowHeight = manaOptions.Length > 0 ? 74 : 0;
        _scroll.CustomMinimumSize = new Vector2(0, Math.Clamp(rowHeight + standardOptions.Length * 54, 58, 250));
        Visible = true;
        PlayOpenAnimation();
    }

    public void HidePrompt()
    {
        _openTween?.Kill();
        Visible = false;
        ClearButtons();
    }

    private void AddManaMedallionRow(PromptOption[] manaOptions)
    {
        var tray = new PanelContainer();
        tray.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.06f, 0.07f, 0.10f, 0.90f),
            BorderColor = new Color(0.65f, 0.74f, 0.88f, 0.45f),
            BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1,
            CornerRadiusTopLeft = 10, CornerRadiusTopRight = 10, CornerRadiusBottomLeft = 10, CornerRadiusBottomRight = 10,
            ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 8, ContentMarginBottom = 8
        });

        var flow = new HFlowContainer { Alignment = FlowContainer.AlignmentMode.Center, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        flow.AddThemeConstantOverride("h_separation", 12);
        flow.AddThemeConstantOverride("v_separation", 8);
        foreach (var option in manaOptions)
        {
            Action handler = () => OptionTriggered?.Invoke(option.Execute());
            var button = PromptOptionButtonFactory.Create(option, handler);
            flow.AddChild(button);
            _buttons.Add((button, handler));
        }

        tray.AddChild(flow);
        _options.AddChild(tray);
    }

    private void AddStandardOption(PromptOption option)
    {
        Action handler = () => OptionTriggered?.Invoke(option.Execute());
        var button = PromptOptionButtonFactory.Create(option, handler);
        button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _options.AddChild(button);
        _buttons.Add((button, handler));
    }

    private void PlayOpenAnimation()
    {
        if (!IsInsideTree()) return;
        _openTween?.Kill();
        PivotOffset = Size * 0.5f;
        Modulate = new Color(1, 1, 1, 0f);
        Scale = new Vector2(0.94f, 0.94f);
        _openTween = CreateTween().SetParallel().SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        _openTween.TweenProperty(this, "modulate:a", 1.0f, 0.12f);
        _openTween.TweenProperty(this, "scale", Vector2.One, 0.14f);
    }

    private void ClearButtons()
    {
        foreach (var (button, handler) in _buttons)
            if (GodotObject.IsInstanceValid(button)) button.Pressed -= handler;
        foreach (var child in _options.GetChildren())
            if (GodotObject.IsInstanceValid(child)) child.QueueFree();
        _buttons.Clear();
    }

    private void OnCancelled() => Cancelled?.Invoke();
}
