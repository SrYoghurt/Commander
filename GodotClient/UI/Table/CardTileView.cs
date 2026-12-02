using System;
using System.Linq;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Representación visual 2D compacta de una carta en mano, campo, pila o Command Zone.
/// </summary>
public partial class CardTileView : Control
{
    private static readonly Shader? PlayableGlowShader = ResourceLoader.Exists("res://Shaders/PlayableGlow.gdshader")
        ? GD.Load<Shader>("res://Shaders/PlayableGlow.gdshader") : null;
    private static readonly Shader? CommanderFoilShader = ResourceLoader.Exists("res://Shaders/CommanderFoil.gdshader")
        ? GD.Load<Shader>("res://Shaders/CommanderFoil.gdshader") : null;

    private PanelContainer _visualRoot = null!;
    private TextureRect _artTexture = null!;
    private Label _nameLabel = null!;
    private Label _badgeLabel = null!;
    private CardView? _card;
    private Tween? _tapTween;
    private bool _nodesBound;

    public event Action<CardView>? Hovered;
    public event Action<CardView>? Clicked;

    public override void _Ready()
    {
        EnsureBound();
        MouseEntered += OnMouseEntered;
        GuiInput += OnGuiInput;
    }

    public override void _ExitTree()
    {
        _tapTween?.Kill();
        MouseEntered -= OnMouseEntered;
        GuiInput -= OnGuiInput;
    }

    public void Bind(CardView card, DeckCatalogService catalog, bool isCompact = false, bool isSelected = false)
    {
        EnsureBound();
        _card = card;
        CustomMinimumSize = isCompact ? new Vector2(74, 102) : new Vector2(98, 136);
        _visualRoot.PivotOffset = CustomMinimumSize / 2f;
        _artTexture.Texture = catalog.LoadCardTexture(card.ImagePath);
        _nameLabel.Text = card.Name;
        _badgeLabel.Text = BuildBadgeText(card);

        var tint = card.IsTapped ? new Color(0.68f, 0.70f, 0.76f) : Colors.White;
        var targetModulate = isSelected ? new Color(1.0f, 0.85f, 0.35f) : tint;
        ApplyCardShader(card);
        ApplyTapVisual(card.InstanceId, card.IsTapped, targetModulate);
        TooltipText = $"{card.Name} {card.ManaCost}\n{card.TypeLine}\n{card.OracleText}";
    }

    private void ApplyCardShader(CardView card)
    {
        var shader = card.CanAffordWithAutoTap && card.CurrentZone is MtgEngine.Core.State.Zone.Hand or MtgEngine.Core.State.Zone.Command
            ? PlayableGlowShader
            : card.IsCommander ? CommanderFoilShader : null;
        _artTexture.Material = shader is null ? null : new ShaderMaterial { Shader = shader };
    }

    private void ApplyTapVisual(int instanceId, bool isTapped, Color targetModulate)
    {
        _tapTween?.Kill();
        var targetRot = isTapped ? 90f : 0f;
        var targetScale = isTapped ? new Vector2(0.84f, 0.84f) : Vector2.One;

        if (!CardTapAnimationTracker.ConsumeTransition(instanceId, isTapped))
        {
            _visualRoot.RotationDegrees = targetRot;
            _visualRoot.Scale = targetScale;
            _visualRoot.SelfModulate = targetModulate;
            return;
        }

        _visualRoot.RotationDegrees = isTapped ? 0f : 90f;
        _visualRoot.Scale = isTapped ? Vector2.One : new Vector2(0.84f, 0.84f);
        _tapTween = CreateTween().SetParallel().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        _tapTween.TweenProperty(_visualRoot, "rotation_degrees", targetRot, 0.22f);
        _tapTween.TweenProperty(_visualRoot, "scale", targetScale, 0.22f);
        _tapTween.TweenProperty(_visualRoot, "self_modulate", targetModulate, 0.22f);
    }

    private void EnsureBound()
    {
        if (_nodesBound)
        {
            return;
        }

        _visualRoot = GetNode<PanelContainer>("CardPanel");
        _artTexture = GetNode<TextureRect>("CardPanel/VBox/ArtTexture");
        _nameLabel = GetNode<Label>("CardPanel/VBox/NameLabel");
        _badgeLabel = GetNode<Label>("CardPanel/VBox/BadgeLabel");
        _nodesBound = true;
    }

    private static string BuildBadgeText(CardView card)
    {
        var tags = new System.Collections.Generic.List<string>();
        if (card.IsCommander) tags.Add("CMD");
        if (card.IsTapped) tags.Add("TAP");
        if (card.TypeLine.Contains("Creature", StringComparison.OrdinalIgnoreCase))
        {
            tags.Add($"{card.EffectivePower}/{card.EffectiveToughness}");
        }

        if (card.Counters.Count > 0)
        {
            tags.Add($"C:{card.Counters.Values.Sum()}");
        }

        return string.Join(" ", tags);
    }

    private void OnMouseEntered()
    {
        if (_card is not null)
        {
            Hovered?.Invoke(_card);
        }
    }

    private void OnGuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && _card is not null)
        {
            Clicked?.Invoke(_card);
        }
    }
}
