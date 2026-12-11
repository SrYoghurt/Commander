using System;
using System.Collections.Generic;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Contenedor horizontal reutilizable de <see cref="CardTileView"/> con limpieza segura de eventos.
/// </summary>
public partial class CardRowContainer : ScrollContainer
{
    private static readonly PackedScene CardTileScene = GD.Load<PackedScene>("res://UI/Table/CardTileView.tscn");

    private readonly List<CardTileView> _tiles = [];
    private readonly List<Control> _entries = [];
    private HBoxContainer _cardsBox = null!;

    [Export]
    public bool CenterContent { get; set; }

    public event Action<CardView>? CardHovered;
    public event Action<CardView>? CardUnhovered;
    public event Action<CardView>? CardClicked;

    public override void _Ready()
    {
        _cardsBox = GetNode<HBoxContainer>("CardsHBox");
        if (CenterContent)
        {
            _cardsBox.Alignment = BoxContainer.AlignmentMode.Center;
            _cardsBox.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        }
    }

    public override void _ExitTree() => ClearTiles();

    public void RenderCards(
        IEnumerable<CardView> cards,
        DeckCatalogService catalog,
        bool isCompact = false,
        IReadOnlySet<int>? selectedIds = null)
    {
        ClearTiles();
        foreach (var card in cards)
        {
            var tile = CardTileScene.Instantiate<CardTileView>();
            tile.Bind(card, catalog, isCompact, selectedIds?.Contains(card.InstanceId) == true);
            RegisterTile(tile);
            AddEntry(tile);
        }
    }

    public void RenderBattlefieldGroups(
        IEnumerable<BattlefieldCardGroup> groups,
        DeckCatalogService catalog,
        bool isCompact = false,
        IReadOnlySet<int>? selectedIds = null)
    {
        ClearTiles();
        foreach (var group in groups)
        {
            var entry = BattlefieldCardStackRenderer.CreateGroup(group, catalog, isCompact, selectedIds, RegisterTile);
            AddEntry(entry);
        }
    }

    public CardTileView? FindTile(int instanceId)
    {
        foreach (var tile in _tiles)
            if (IsInstanceValid(tile) && tile.BoundInstanceId == instanceId && tile.IsVisibleInTree()) return tile;
        return null;
    }

    private void RegisterTile(CardTileView tile)
    {
        tile.Hovered += OnTileHovered;
        tile.Unhovered += OnTileUnhovered;
        tile.Clicked += OnTileClicked;
        _tiles.Add(tile);
    }

    private void AddEntry(Control entry)
    {
        _cardsBox.AddChild(entry);
        _entries.Add(entry);
    }

    private void ClearTiles()
    {
        foreach (var tile in _tiles)
        {
            if (!IsInstanceValid(tile)) continue;
            tile.Hovered -= OnTileHovered;
            tile.Unhovered -= OnTileUnhovered;
            tile.Clicked -= OnTileClicked;
        }

        foreach (var entry in _entries)
        {
            if (IsInstanceValid(entry)) entry.QueueFree();
        }

        _tiles.Clear();
        _entries.Clear();
    }

    private void OnTileHovered(CardView card) => CardHovered?.Invoke(card);
    private void OnTileUnhovered(CardView card) => CardUnhovered?.Invoke(card);
    private void OnTileClicked(CardView card) => CardClicked?.Invoke(card);
}
