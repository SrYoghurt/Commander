using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Panel compacto para cada uno de los 3 oponentes con campo, Command Zone y botón de inspección rápida.
/// </summary>
public partial class OpponentBoardPanel : PanelContainer
{
    private readonly List<CardTileView> _activeTiles = [];
    private readonly List<Control> _cardEntries = [];
    private Label _nameLabel = null!;
    private Label _lifeLabel = null!;
    private Label _statsLabel = null!;
    private Button _graveyardButton = null!;
    private Button _inspectButton = null!;
    private HBoxContainer _cardsRow = null!;
    private PlayerPublicView? _player;

    public event Action<PlayerPublicView>? InspectRequested;
    public event Action<PlayerPublicView>? GraveyardRequested;
    public event Action<CardView>? CardHovered;
    public event Action<CardView>? CardUnhovered;
    public event Action<CardView>? CardClicked;

    public override void _Ready()
    {
        _nameLabel = GetNode<Label>("Margin/VBox/HeaderRow/NameLabel");
        _lifeLabel = GetNode<Label>("Margin/VBox/HeaderRow/LifeLabel");
        _statsLabel = GetNode<Label>("Margin/VBox/StatsLabel");
        _graveyardButton = GetNode<Button>("Margin/VBox/HeaderRow/GraveyardButton");
        _inspectButton = GetNode<Button>("Margin/VBox/HeaderRow/InspectButton");
        _cardsRow = GetNode<HBoxContainer>("Margin/VBox/BoardScroll/CardsRow");
        _graveyardButton.Pressed += OnGraveyardPressed;
        _inspectButton.Pressed += OnInspectPressed;
    }

    public override void _ExitTree()
    {
        _graveyardButton.Pressed -= OnGraveyardPressed;
        _inspectButton.Pressed -= OnInspectPressed;
        ClearTiles();
    }

    public void Bind(
        PlayerPublicView player,
        PlayerViewState state,
        DeckCatalogService catalog,
        IReadOnlySet<int>? highlightedIds = null)
    {
        _player = player;
        var tags = OpponentPlayerTagBuilder.Build(player, state);
        _nameLabel.Text = $"{player.Name}{tags}";
        _nameLabel.TooltipText = _nameLabel.Text;
        _lifeLabel.Text = player.HasLost ? "DERROT." : $"{player.Life} HP";
        _graveyardButton.Text = $"Cem ({player.Graveyard.Count})";
        var poison = player.PoisonCounters > 0 ? $" | Ven: {player.PoisonCounters}" : string.Empty;
        _statsLabel.Text = $"Mano: {player.HandCount} | Bib: {player.LibraryCount} | Cem: {player.Graveyard.Count}{poison}";
        _statsLabel.TooltipText = $"Mano: {player.HandCount} | Biblioteca: {player.LibraryCount} | Cementerio: {player.Graveyard.Count} | Veneno: {player.PoisonCounters}";

        SelfModulate = state.PriorityPlayerId == player.PlayerId
            ? new Color(1.0f, 0.92f, 0.65f)
            : Colors.White;

        var battlefieldGroups = BattlefieldLayoutClassifier.ClassifyForController(state, player.PlayerId);
        RebuildTiles(player.CommandZone, battlefieldGroups, catalog, highlightedIds);
    }

    private void RebuildTiles(
        IEnumerable<CardView> commandZoneCards,
        IEnumerable<BattlefieldCardGroup> battlefieldGroups,
        DeckCatalogService catalog,
        IReadOnlySet<int>? highlightedIds)
    {
        ClearTiles();
        foreach (var card in commandZoneCards)
        {
            var tile = BattlefieldCardStackRenderer.CreateTile(
                card,
                catalog,
                isCompact: true,
                isSelected: highlightedIds?.Contains(card.InstanceId) == true,
                RegisterTile);
            AddCardEntry(tile);
        }

        foreach (var group in battlefieldGroups)
        {
            var entry = BattlefieldCardStackRenderer.CreateGroup(group, catalog, isCompact: true, highlightedIds, RegisterTile);
            AddCardEntry(entry);
        }
    }

    private void RegisterTile(CardTileView tile)
    {
        tile.Hovered += OnTileHovered;
        tile.Unhovered += OnTileUnhovered;
        tile.Clicked += OnTileClicked;
        _activeTiles.Add(tile);
    }

    private void AddCardEntry(Control entry)
    {
        _cardsRow.AddChild(entry);
        _cardEntries.Add(entry);
    }

    private void ClearTiles()
    {
        foreach (var tile in _activeTiles)
        {
            if (!IsInstanceValid(tile)) continue;
            tile.Hovered -= OnTileHovered;
            tile.Unhovered -= OnTileUnhovered;
            tile.Clicked -= OnTileClicked;
        }

        foreach (var entry in _cardEntries)
        {
            if (IsInstanceValid(entry)) entry.QueueFree();
        }

        _activeTiles.Clear();
        _cardEntries.Clear();
    }

    private void OnGraveyardPressed()
    {
        if (_player is not null) GraveyardRequested?.Invoke(_player);
    }

    private void OnInspectPressed()
    {
        if (_player is not null) InspectRequested?.Invoke(_player);
    }

    private void OnTileHovered(CardView card) => CardHovered?.Invoke(card);
    private void OnTileUnhovered(CardView card) => CardUnhovered?.Invoke(card);
    private void OnTileClicked(CardView card) => CardClicked?.Invoke(card);
}
