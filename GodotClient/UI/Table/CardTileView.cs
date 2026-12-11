using System;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Representación visual 2D compacta de una carta en mano, campo, pila o Command Zone.
/// </summary>
public partial class CardTileView : Control
{
    private PanelContainer _visualRoot = null!;
    private TextureRect _artTexture = null!;
    private Label _badgeLabel = null!;
    private ColorRect _summoningSicknessPulse = null!;
    private ColorRect _activatedAbilityPulse = null!;
    private ColorRect _staticAbilityPulse = null!;
    private CardView? _card;
    private Color _baseModulate = Colors.White;
    private Tween? _tapTween, _summoningSicknessTween, _activatedAbilityTween, _staticAbilityTween;
    private bool? _lastSummoningSicknessState, _lastActivatedAbilityState, _lastStaticAbilityState;
    private bool _nodesBound;

    public event Action<CardView>? Hovered;
    public event Action<CardView>? Unhovered;
    public event Action<CardView>? Clicked;
    public int? BoundInstanceId => _card?.InstanceId;

    public override void _Ready()
    {
        EnsureBound();
        if (_card is not null) ApplyStateIndicators(_card);
        MouseEntered += OnMouseEntered;
        MouseExited += OnMouseExited;
        GuiInput += OnGuiInput;
    }

    public override void _ExitTree()
    {
        _tapTween?.Kill();
        _summoningSicknessTween?.Kill();
        _activatedAbilityTween?.Kill();
        _staticAbilityTween?.Kill();
        _lastSummoningSicknessState = _lastActivatedAbilityState = _lastStaticAbilityState = null;
        MouseEntered -= OnMouseEntered;
        MouseExited -= OnMouseExited;
        GuiInput -= OnGuiInput;
    }

    public void Bind(CardView card, DeckCatalogService catalog, bool isCompact = false, bool isSelected = false, bool isAttachment = false)
    {
        EnsureBound();
        _card = card;
        CustomMinimumSize = isAttachment ? new Vector2(48, 67) : isCompact ? new Vector2(72, 100) : new Vector2(94, 132);
        _visualRoot.PivotOffset = CustomMinimumSize / 2f;
        _artTexture.Texture = catalog.LoadCardTexture(card.ImagePath);
        var badgeText = CardTileShaderCatalog.BuildBadgeText(card);
        _badgeLabel.Text = badgeText;
        _badgeLabel.Visible = !string.IsNullOrEmpty(badgeText);
        ApplyStateIndicators(card);

        var tint = card.IsTapped ? new Color(0.68f, 0.70f, 0.76f) : Colors.White;
        _baseModulate = isSelected ? new Color(1.0f, 0.85f, 0.35f) : tint;
        _artTexture.Material = CardTileShaderCatalog.GetArtMaterial(card);
        ApplyTapVisual(card.InstanceId, card.IsTapped, _baseModulate);
        TooltipText = card.CurrentZone == Zone.Hand
            ? string.Empty
            : $"{card.Name} {card.ManaCost}\n{card.TypeLine}\n{card.OracleText}";
    }

    public override GodotObject _MakeCustomTooltip(string forText)
    {
        var label = new Label
        {
            Text = forText,
            CustomMinimumSize = new Vector2(252, 0),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = MouseFilterEnum.Ignore
        };
        var margin = new MarginContainer();
        foreach (var side in new[] { "left", "top", "right", "bottom" })
            margin.AddThemeConstantOverride($"margin_{side}", 8);
        margin.AddChild(label);

        var tooltip = new PanelContainer
        {
            CustomMinimumSize = new Vector2(300, 0),
            MouseFilter = MouseFilterEnum.Ignore
        };
        tooltip.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.035f, 0.045f, 0.065f, 0.98f),
            BorderWidthLeft = 2,
            BorderWidthTop = 2,
            BorderWidthRight = 2,
            BorderWidthBottom = 2,
            BorderColor = new Color(0.72f, 0.75f, 0.79f, 0.98f),
            CornerRadiusTopLeft = 5,
            CornerRadiusTopRight = 5,
            CornerRadiusBottomLeft = 5,
            CornerRadiusBottomRight = 5
        });
        tooltip.AddChild(margin);
        return tooltip;
    }

    public void SetContinuousLinkHighlight(bool active, bool isSource)
    {
        if (!_nodesBound) return;
        _visualRoot.SelfModulate = !active ? _baseModulate
            : isSource ? new Color(0.88f, 0.74f, 1.0f) : new Color(0.76f, 0.95f, 1.0f);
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
        if (_nodesBound) return;
        _visualRoot = GetNode<PanelContainer>("CardPanel");
        _artTexture = GetNode<TextureRect>("CardPanel/VBox/ArtTexture");
        _badgeLabel = GetNode<Label>("CardPanel/VBox/BadgeLabel");
        _summoningSicknessPulse = GetNode<ColorRect>("CardPanel/SummoningSicknessPulse");
        _activatedAbilityPulse = GetNode<ColorRect>("CardPanel/ActivatedAbilityPulse");
        _staticAbilityPulse = GetNode<ColorRect>("CardPanel/StaticAbilityPulse");
        CardTileShaderCatalog.AttachOverlayMaterials(_summoningSicknessPulse, _activatedAbilityPulse, _staticAbilityPulse);
        _nodesBound = true;
    }

    private void ApplyStateIndicators(CardView card)
    {
        var onBattlefield = card.CurrentZone == Zone.Battlefield;
        var hasSummoningSickness = onBattlefield && card.HasSummoningSickness;
        var hasActivatedAbilities = onBattlefield
            && (card.AvailableAbilities.Count > 0 || card.AvailableTapManaColors.Count > 0);
        UpdatePulse(_summoningSicknessPulse, ref _summoningSicknessTween, ref _lastSummoningSicknessState,
            hasSummoningSickness, new Color(0.32f, 0.86f, 1.0f, 0.90f));
        UpdatePulse(_activatedAbilityPulse, ref _activatedAbilityTween, ref _lastActivatedAbilityState,
            hasActivatedAbilities, CardTileShaderCatalog.GetActivatedAbilityColor(card));
        UpdatePulse(_staticAbilityPulse, ref _staticAbilityTween, ref _lastStaticAbilityState,
            onBattlefield && card.HasStaticAbilities, new Color(0.72f, 0.44f, 1.0f, 0.85f));
    }

    private void UpdatePulse(ColorRect overlay, ref Tween? tween, ref bool? previousState, bool active, Color color)
    {
        overlay.Color = color;
        if (previousState == active && (!active || tween is not null && tween.IsRunning())) return;
        previousState = active;
        tween?.Kill();
        overlay.Visible = active;
        overlay.Modulate = new Color(1, 1, 1, 0.65f);
        if (!active || !IsInsideTree()) return;

        tween = CreateTween().SetLoops();
        tween.TweenProperty(overlay, "modulate:a", 1.0f, 0.85).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        tween.TweenProperty(overlay, "modulate:a", 0.65f, 0.85).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
    }

    private void OnMouseEntered() { if (_card is not null) Hovered?.Invoke(_card); }
    private void OnMouseExited() { if (_card is not null) Unhovered?.Invoke(_card); }

    private void OnGuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && _card is not null)
            Clicked?.Invoke(_card);
    }
}
