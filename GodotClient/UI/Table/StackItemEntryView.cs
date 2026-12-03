using System;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Tarjeta compacta de un elemento en la Pila LIFO: miniatura de carta, insignia de tipo,
/// habilidad/modo que entra a la pila y objetivos legibles.
/// </summary>
public partial class StackItemEntryView : PanelContainer
{
    private static readonly Color SpellAccent = new(0.94f, 0.74f, 0.28f);
    private static readonly Color TriggerAccent = new(0.32f, 0.82f, 0.96f);
    private static readonly Color ActivatedAccent = new(0.76f, 0.54f, 0.98f);
    private static readonly Color TopFill = new(0.14f, 0.17f, 0.24f, 0.98f);
    private static readonly Color NormalFill = new(0.09f, 0.11f, 0.16f, 0.95f);

    private TextureRect _artTexture = null!;
    private Label _orderLabel = null!;
    private Label _kindBadge = null!;
    private Label _controllerLabel = null!;
    private Label _cardNameLabel = null!;
    private RichTextLabel _abilityLabel = null!;
    private Label _targetsLabel = null!;
    private StackItemView? _item;
    private bool _nodesBound;

    public event Action<StackItemView>? Hovered;

    public override void _Ready()
    {
        EnsureBound();
        MouseEntered += OnMouseEntered;
    }

    public override void _ExitTree() => MouseEntered -= OnMouseEntered;

    public void Bind(int position, bool isTop, StackItemView item, string controllerName, DeckCatalogService catalog)
    {
        EnsureBound();
        _item = item;

        var accent = ResolveAccent(item);
        AddThemeStyleboxOverride("panel", BuildCardStyle(accent, isTop));

        _artTexture.Texture = catalog.LoadCardTexture(item.ImagePath);
        _orderLabel.Text = isTop ? $"#{position} TOPE" : $"#{position}";
        _orderLabel.AddThemeColorOverride("font_color", isTop ? accent : new Color(0.62f, 0.68f, 0.78f));

        _kindBadge.Text = ResolveKindLabel(item);
        _kindBadge.AddThemeColorOverride("font_color", accent);
        _controllerLabel.Text = controllerName;
        _cardNameLabel.Text = item.CardName;

        BindAbilityLine(item);
        BindTargetsLine(item);
        TooltipText = BuildTooltip(item, controllerName);
    }

    private void BindAbilityLine(StackItemView item)
    {
        var hasAbility = !string.IsNullOrWhiteSpace(item.AbilityText);
        _abilityLabel.Visible = hasAbility;
        if (!hasAbility) return;

        var hasManaFont = ResourceLoader.Exists(ManaSymbolFormatter.ManaFontResourcePath);
        _abilityLabel.Text = ManaSymbolFormatter.ToBbCode(item.AbilityText!, hasManaFont);
    }

    private void BindTargetsLine(StackItemView item)
    {
        var hasTargets = !string.IsNullOrWhiteSpace(item.TargetSummary);
        _targetsLabel.Visible = hasTargets;
        if (hasTargets) _targetsLabel.Text = $"→ {item.TargetSummary}";
    }

    private void EnsureBound()
    {
        if (_nodesBound) return;
        _artTexture = GetNode<TextureRect>("Margin/Row/ArtFrame/ArtTexture");
        _orderLabel = GetNode<Label>("Margin/Row/InfoVBox/MetaRow/OrderLabel");
        _kindBadge = GetNode<Label>("Margin/Row/InfoVBox/MetaRow/KindBadge");
        _controllerLabel = GetNode<Label>("Margin/Row/InfoVBox/MetaRow/ControllerLabel");
        _cardNameLabel = GetNode<Label>("Margin/Row/InfoVBox/CardNameLabel");
        _abilityLabel = GetNode<RichTextLabel>("Margin/Row/InfoVBox/AbilityRichLabel");
        _targetsLabel = GetNode<Label>("Margin/Row/InfoVBox/TargetsLabel");
        _nodesBound = true;
    }

    private static Color ResolveAccent(StackItemView item) =>
        item.IsSpell ? SpellAccent : (item.IsTriggeredAbility ? TriggerAccent : ActivatedAccent);

    private static string ResolveKindLabel(StackItemView item) =>
        item.IsSpell ? "HECHIZO" : (item.IsTriggeredAbility ? "DISPARADA" : "ACTIVADA");

    private static StyleBoxFlat BuildCardStyle(Color accent, bool isTop) => new()
    {
        BgColor = isTop ? TopFill : NormalFill,
        BorderColor = isTop ? accent : new Color(accent.R, accent.G, accent.B, 0.45f),
        BorderWidthLeft = 3,
        BorderWidthTop = 1,
        BorderWidthRight = 1,
        BorderWidthBottom = 1,
        CornerRadiusTopLeft = 6,
        CornerRadiusTopRight = 6,
        CornerRadiusBottomRight = 6,
        CornerRadiusBottomLeft = 6
    };

    private static string BuildTooltip(StackItemView item, string controllerName)
    {
        var header = $"{item.CardName} {item.ManaCost}".Trim();
        var ability = string.IsNullOrWhiteSpace(item.AbilityText) ? string.Empty : $"\nHabilidad: {item.AbilityText}";
        var targets = string.IsNullOrWhiteSpace(item.TargetSummary) ? string.Empty : $"\nObjetivos: {item.TargetSummary}";
        return $"{header} ({controllerName}){ability}{targets}";
    }

    private void OnMouseEntered()
    {
        if (_item is not null) Hovered?.Invoke(_item);
    }
}
