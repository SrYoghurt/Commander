using System;
using System.Linq;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Representación visual 2D compacta de una carta en mano, campo, pila o Command Zone.
/// </summary>
public partial class CardTileView : PanelContainer
{
    private TextureRect _artTexture = null!;
    private Label _nameLabel = null!;
    private Label _badgeLabel = null!;
    private CardView? _card;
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
        MouseEntered -= OnMouseEntered;
        GuiInput -= OnGuiInput;
    }

    public void Bind(CardView card, DeckCatalogService catalog, bool isCompact = false, bool isSelected = false)
    {
        EnsureBound();
        _card = card;
        CustomMinimumSize = isCompact ? new Vector2(74, 102) : new Vector2(98, 136);
        _artTexture.Texture = catalog.LoadCardTexture(card.ImagePath);
        _nameLabel.Text = card.Name;
        _badgeLabel.Text = BuildBadgeText(card);

        var tint = card.IsTapped ? new Color(0.68f, 0.70f, 0.76f) : Colors.White;
        SelfModulate = isSelected ? new Color(1.0f, 0.85f, 0.35f) : tint;
        TooltipText = $"{card.Name} {card.ManaCost}\n{card.TypeLine}\n{card.OracleText}";
    }

    private void EnsureBound()
    {
        if (_nodesBound)
        {
            return;
        }

        _artTexture = GetNode<TextureRect>("VBox/ArtTexture");
        _nameLabel = GetNode<Label>("VBox/NameLabel");
        _badgeLabel = GetNode<Label>("VBox/BadgeLabel");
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
