using System;
using System.Linq;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Representación visual 2D compacta de una carta en mano, campo, pila o Command Zone.
/// La fuerza/resistencia solo se muestra en el campo de batalla; en otras zonas se consulta en el inspector.
/// </summary>
public partial class CardTileView : Control
{
    private static readonly ShaderMaterial? PlayableGlowMaterial = CreateSharedMaterial("res://Shaders/PlayableGlow.gdshader");
    private static readonly ShaderMaterial? CommanderFoilMaterial = CreateSharedMaterial("res://Shaders/CommanderFoil.gdshader");

    private PanelContainer _visualRoot = null!;
    private TextureRect _artTexture = null!;
    private Label _badgeLabel = null!;
    private ColorRect _summoningSicknessPulse = null!;
    private ColorRect _activatedAbilityPulse = null!;
    private ColorRect _staticAbilityPulse = null!;
    private CardView? _card;
    private Tween? _tapTween;
    private Tween? _summoningSicknessTween;
    private Tween? _activatedAbilityTween;
    private Tween? _staticAbilityTween;
    private bool? _lastSummoningSicknessState;
    private bool? _lastActivatedAbilityState;
    private bool? _lastStaticAbilityState;
    private bool _nodesBound;

    public event Action<CardView>? Hovered;
    public event Action<CardView>? Clicked;
    public int? BoundInstanceId => _card?.InstanceId;

    public override void _Ready()
    {
        EnsureBound();
        if (_card is not null) ApplyStateIndicators(_card);
        MouseEntered += OnMouseEntered;
        GuiInput += OnGuiInput;
    }

    public override void _ExitTree()
    {
        _tapTween?.Kill();
        _summoningSicknessTween?.Kill();
        _activatedAbilityTween?.Kill();
        _staticAbilityTween?.Kill();
        _lastSummoningSicknessState = null;
        _lastActivatedAbilityState = null;
        _lastStaticAbilityState = null;
        MouseEntered -= OnMouseEntered;
        GuiInput -= OnGuiInput;
    }

    public void Bind(CardView card, DeckCatalogService catalog, bool isCompact = false, bool isSelected = false, bool isAttachment = false)
    {
        EnsureBound();
        _card = card;
        CustomMinimumSize = isAttachment ? new Vector2(48, 67) : isCompact ? new Vector2(72, 100) : new Vector2(94, 132);
        _visualRoot.PivotOffset = CustomMinimumSize / 2f;
        _artTexture.Texture = catalog.LoadCardTexture(card.ImagePath);
        var badgeText = BuildBadgeText(card);
        _badgeLabel.Text = badgeText;
        _badgeLabel.Visible = !string.IsNullOrEmpty(badgeText);
        ApplyStateIndicators(card);

        var tint = card.IsTapped ? new Color(0.68f, 0.70f, 0.76f) : Colors.White;
        var targetModulate = isSelected ? new Color(1.0f, 0.85f, 0.35f) : tint;
        ApplyCardShader(card);
        ApplyTapVisual(card.InstanceId, card.IsTapped, targetModulate);
        TooltipText = $"{card.Name} {card.ManaCost}\n{card.TypeLine}\n{card.OracleText}";
    }

    private void ApplyCardShader(CardView card)
    {
        _artTexture.Material = card.CanAffordWithAutoTap && card.CurrentZone is MtgEngine.Core.State.Zone.Hand or MtgEngine.Core.State.Zone.Command
            ? PlayableGlowMaterial
            : card.IsCommander ? CommanderFoilMaterial : null;
    }

    private static ShaderMaterial? CreateSharedMaterial(string shaderPath) =>
        ResourceLoader.Exists(shaderPath) ? new ShaderMaterial { Shader = GD.Load<Shader>(shaderPath) } : null;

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
        _badgeLabel = GetNode<Label>("CardPanel/VBox/BadgeLabel");
        _summoningSicknessPulse = GetNode<ColorRect>("CardPanel/SummoningSicknessPulse");
        _activatedAbilityPulse = GetNode<ColorRect>("CardPanel/ActivatedAbilityPulse");
        _staticAbilityPulse = GetNode<ColorRect>("CardPanel/StaticAbilityPulse");
        _nodesBound = true;
    }

    private void ApplyStateIndicators(CardView card)
    {
        var onBattlefield = card.CurrentZone == MtgEngine.Core.State.Zone.Battlefield;
        var hasSummoningSickness = onBattlefield && card.HasSummoningSickness;
        var hasActivatedAbilities = onBattlefield
            && (card.AvailableAbilities.Count > 0 || card.AvailableTapManaColors.Count > 0);
        UpdatePulse(_summoningSicknessPulse, ref _summoningSicknessTween, ref _lastSummoningSicknessState,
            hasSummoningSickness, new Color(0.2f, 0.82f, 1, 0.14f));
        UpdatePulse(_activatedAbilityPulse, ref _activatedAbilityTween, ref _lastActivatedAbilityState,
            hasActivatedAbilities, new Color(1, 0.58f, 0.12f, 0.14f));
        UpdatePulse(_staticAbilityPulse, ref _staticAbilityTween, ref _lastStaticAbilityState,
            onBattlefield && card.HasStaticAbilities, new Color(0.68f, 0.38f, 1, 0.14f));
    }

    private void UpdatePulse(ColorRect overlay, ref Tween? tween, ref bool? previousState, bool active, Color color)
    {
        overlay.Color = color;
        if (previousState == active && (!active || tween is not null && tween.IsRunning())) return;
        previousState = active;
        tween?.Kill();
        overlay.Visible = active;
        overlay.Modulate = new Color(1, 1, 1, 0.35f);
        if (!active || !IsInsideTree()) return;

        tween = CreateTween().SetLoops();
        tween.TweenProperty(overlay, "modulate:a", 1.0f, 0.7)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        tween.TweenProperty(overlay, "modulate:a", 0.35f, 0.7)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
    }

    private static string BuildBadgeText(CardView card)
    {
        var tags = new System.Collections.Generic.List<string>();
        if (card.IsCommander) tags.Add("CMD");
        var onBattlefield = card.CurrentZone == MtgEngine.Core.State.Zone.Battlefield;
        if (onBattlefield && card.TypeLine.Contains("Creature", StringComparison.OrdinalIgnoreCase))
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
