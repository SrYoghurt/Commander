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
    private static readonly PackedScene CardTileScene = GD.Load<PackedScene>("res://UI/Table/CardTileView.tscn");

    private readonly List<CardTileView> _activeTiles = [];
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
        var tags = BuildPlayerTags(player, state);
        _nameLabel.Text = $"{player.Name}{tags}";
        _lifeLabel.Text = player.HasLost ? "DERROTADO" : $"{player.Life} HP";
        _graveyardButton.Text = $"Cem ({player.Graveyard.Count})";
        _statsLabel.Text = $"Mano: {player.HandCount} | Bib: {player.LibraryCount} | Cem: {player.Graveyard.Count} | Ven: {player.PoisonCounters}";

        SelfModulate = state.PriorityPlayerId == player.PlayerId
            ? new Color(1.0f, 0.92f, 0.65f)
            : Colors.White;

        var visibleCards = player.CommandZone
            .Concat(state.Battlefield.Where(c => c.ControllerId == player.PlayerId)
                .OrderBy(c => c.TypeLine.Contains("Creature", StringComparison.OrdinalIgnoreCase) ? 0 : c.TypeLine.Contains("Land", StringComparison.OrdinalIgnoreCase) ? 2 : 1)
                .ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase));
        RebuildTiles(visibleCards, catalog, highlightedIds);
    }

    private void RebuildTiles(
        IEnumerable<CardView> cards,
        DeckCatalogService catalog,
        IReadOnlySet<int>? highlightedIds)
    {
        ClearTiles();
        foreach (var card in cards)
        {
            var tile = CardTileScene.Instantiate<CardTileView>();
            _cardsRow.AddChild(tile);
            tile.Bind(card, catalog, isCompact: true, isSelected: highlightedIds?.Contains(card.InstanceId) == true);
            tile.Hovered += OnTileHovered;
            tile.Clicked += OnTileClicked;
            _activeTiles.Add(tile);
        }
    }

    private void ClearTiles()
    {
        foreach (var tile in _activeTiles)
        {
            if (!IsInstanceValid(tile)) continue;
            tile.Hovered -= OnTileHovered;
            tile.Clicked -= OnTileClicked;
            tile.QueueFree();
        }

        _activeTiles.Clear();
    }

    private static string BuildPlayerTags(PlayerPublicView player, PlayerViewState state)
    {
        if (state.IsInMulliganPhase)
        {
            return player.HasKeptOpeningHand
                ? $" [MANO OK{(player.MulligansTaken > 0 ? $" M{player.MulligansTaken}" : "")}]"
                : $" [MULLIGAN{(player.MulligansTaken > 0 ? $" #{player.MulligansTaken}" : "")}]";
        }

        var active = state.ActivePlayerId == player.PlayerId ? " [ACT]" : string.Empty;
        var prio = state.PriorityPlayerId == player.PlayerId ? " [PRIO]" : string.Empty;
        return $"{active}{prio}";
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
    private void OnTileClicked(CardView card) => CardClicked?.Invoke(card);
}
