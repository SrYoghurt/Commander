using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Diálogo modal interactivo para resolver tutores (búsqueda en biblioteca) y elecciones de cartas de una zona
/// pública (cementerio, mano, exilio o campo), siempre con filtro de opciones válidas.
/// </summary>
public partial class LibrarySearchDialog : PanelContainer
{
    private static readonly PackedScene CardTileScene = GD.Load<PackedScene>("res://UI/Table/CardTileView.tscn");

    private readonly List<int> _selectedIds = [];
    private readonly List<CardTileView> _tiles = [];
    private Label _titleLabel = null!;
    private Label _promptLabel = null!;
    private LineEdit _filterEdit = null!;
    private HFlowContainer _cardsGrid = null!;
    private CheckBox _shocklandCheck = null!;
    private Label _summaryLabel = null!;
    private Button _failToFindButton = null!;
    private Button _confirmButton = null!;
    private string _failToFindDefaultText = string.Empty;

    private int _viewerPlayerId;
    private (bool IsCardChoice, int Id)? _activeKey;
    private CardChoiceDialogModel? _search;
    private DeckCatalogService? _catalog;

    public event Action<CardView>? CardHovered;
    public event Action<PlayerAction>? SearchResolved;

    public override void _Ready()
    {
        const string vb = "Margin/VBox";
        _titleLabel = GetNode<Label>($"{vb}/TitleLabel"); _promptLabel = GetNode<Label>($"{vb}/PromptLabel");
        _filterEdit = GetNode<LineEdit>($"{vb}/FilterEdit"); _cardsGrid = GetNode<HFlowContainer>($"{vb}/CardsScroll/CardsGrid");
        _shocklandCheck = GetNode<CheckBox>($"{vb}/ShocklandCheck"); _summaryLabel = GetNode<Label>($"{vb}/ButtonsRow/SelectionSummaryLabel");
        _failToFindButton = GetNode<Button>($"{vb}/ButtonsRow/FailToFindButton"); _confirmButton = GetNode<Button>($"{vb}/ButtonsRow/ConfirmButton");
        _failToFindDefaultText = _failToFindButton.Text;
        BindEvents(true);
    }

    public override void _ExitTree() { BindEvents(false); ClearTiles(); }

    public void SyncState(PlayerViewState state, DeckCatalogService catalog)
    {
        _viewerPlayerId = state.ViewerPlayerId;
        _catalog = catalog;
        var next = CardChoiceDialogModel.FromViewState(state);
        if (next is null) { _activeKey = null; _search = null; _selectedIds.Clear(); Visible = false; ClearTiles(); return; }

        var isNew = _activeKey != next.Key;
        _search = next;
        _activeKey = next.Key;
        if (isNew) { _selectedIds.Clear(); _filterEdit.Text = string.Empty; _shocklandCheck.ButtonPressed = false; }

        Visible = true;
        _titleLabel.Text = $"{next.Heading} — {next.SourceName} ({next.Options.Count} opciones)";
        _promptLabel.Text = next.PromptText;
        RenderGrid();
        UpdateButtons();
    }

    private void RenderGrid()
    {
        ClearTiles();
        if (_search is null || _catalog is null) return;
        var query = _filterEdit.Text.Trim();
        var selectedSet = _selectedIds.ToHashSet();

        foreach (var card in _search.Options)
        {
            if (query.Length > 0
                && !card.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
                && !card.TypeLine.Contains(query, StringComparison.OrdinalIgnoreCase))
                continue;

            var tile = CardTileScene.Instantiate<CardTileView>();
            tile.Hovered += OnTileHovered;
            tile.Clicked += OnTileClicked;
            _cardsGrid.AddChild(tile);
            tile.Bind(card, _catalog, isCompact: false, isSelected: selectedSet.Contains(card.InstanceId));
            _tiles.Add(tile);
        }
    }

    private void OnTileClicked(CardView card)
    {
        if (_search is null) return;
        if (_selectedIds.Remove(card.InstanceId)) { RenderGrid(); UpdateButtons(); return; }
        if (_search.RequireDifferentNames && _search.HasSelectedSameName(_selectedIds, card.Name)) return;
        if (_search.MaxSelect == 1) _selectedIds.Clear();
        if (_selectedIds.Count < _search.MaxSelect) _selectedIds.Add(card.InstanceId);
        RenderGrid(); UpdateButtons();
    }

    private void UpdateButtons()
    {
        if (_search is null) return;
        var names = _selectedIds
            .Select((id, idx) => _search.FormatSelectedLabel(id, idx))
            .Where(n => !string.IsNullOrEmpty(n)).ToArray();
        _summaryLabel.Text = names.Length == 0
            ? $"Seleccionadas: 0 / {_search.MaxSelect}"
            : $"Seleccionadas ({names.Length}/{_search.MaxSelect}): {string.Join(", ", names)}";
        _summaryLabel.TooltipText = _summaryLabel.Text;
        var hasShock = _search.HasSelectedShockland(_selectedIds);
        _shocklandCheck.Visible = hasShock;
        if (!hasShock) _shocklandCheck.ButtonPressed = false;
        _failToFindButton.Text = _search.IsCardChoice ? "No elegir ninguna" : _failToFindDefaultText;
        _failToFindButton.Visible = _search.MinSelect == 0;
        _confirmButton.Disabled = _selectedIds.Count < _search.MinSelect || _selectedIds.Count > _search.MaxSelect;
    }

    private void ClearTiles()
    {
        foreach (var tile in _tiles)
        {
            if (!IsInstanceValid(tile)) continue;
            tile.Hovered -= OnTileHovered; tile.Clicked -= OnTileClicked; tile.QueueFree();
        }
        _tiles.Clear();
    }

    private void BindEvents(bool subscribe)
    {
        if (subscribe) { _filterEdit.TextChanged += OnFilterChanged; _failToFindButton.Pressed += OnFailToFind; _confirmButton.Pressed += OnConfirm; return; }
        _filterEdit.TextChanged -= OnFilterChanged; _failToFindButton.Pressed -= OnFailToFind; _confirmButton.Pressed -= OnConfirm;
    }

    private void OnFilterChanged(string _) => RenderGrid();
    private void OnTileHovered(CardView card) => CardHovered?.Invoke(card);
    private void OnFailToFind() { if (_search is not null) SearchResolved?.Invoke(_search.BuildResolveAction(_viewerPlayerId, [], false)); }
    private void OnConfirm() { if (_search is not null) SearchResolved?.Invoke(_search.BuildResolveAction(_viewerPlayerId, _selectedIds.ToArray(), _shocklandCheck.ButtonPressed)); }
}
