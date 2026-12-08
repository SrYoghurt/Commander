using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Visor siempre accesible de Cementerio y Exilio para los 4 jugadores, con zoom al pasar el mouse.
/// </summary>
public partial class ZoneBrowserDialog : PanelContainer
{
    private readonly List<(Button Button, Action Handler)> _tabButtons = [];
    private Label _titleLabel = null!;
    private Label _graveyardLabel = null!;
    private Label _exileLabel = null!;
    private HFlowContainer _playersTabRow = null!;
    private CardRowContainer _graveyardRow = null!;
    private CardRowContainer _exileRow = null!;
    private Button _closeButton = null!;

    private PlayerViewState? _state;
    private DeckCatalogService? _catalog;
    private int _selectedPlayerId;

    public event Action<CardView>? CardHovered;
    public event Action<CardView>? CardClicked;

    public override void _Ready()
    {
        const string vb = "Margin/VBox";
        _titleLabel = GetNode<Label>($"{vb}/HeaderRow/TitleLabel");
        _closeButton = GetNode<Button>($"{vb}/HeaderRow/CloseButton");
        _playersTabRow = GetNode<HFlowContainer>($"{vb}/PlayersTabRow");
        _graveyardLabel = GetNode<Label>($"{vb}/GraveyardLabel");
        _graveyardRow = GetNode<CardRowContainer>($"{vb}/GraveyardRow");
        _exileLabel = GetNode<Label>($"{vb}/ExileLabel");
        _exileRow = GetNode<CardRowContainer>($"{vb}/ExileRow");
        BindEvents(true);
    }

    public override void _ExitTree()
    {
        BindEvents(false);
        ClearTabs();
    }

    public void OpenForPlayer(int playerId, PlayerViewState state, DeckCatalogService catalog)
    {
        _selectedPlayerId = playerId;
        _state = state;
        _catalog = catalog;
        Visible = true;
        Render();
    }

    public void SyncState(PlayerViewState state, DeckCatalogService catalog)
    {
        _state = state;
        _catalog = catalog;
        if (Visible)
        {
            Render();
        }
    }

    private void Render()
    {
        if (_state is null || _catalog is null) return;
        var player = _state.Players.FirstOrDefault(p => p.PlayerId == _selectedPlayerId) ?? _state.Players[0];
        _selectedPlayerId = player.PlayerId;

        var isSelf = player.PlayerId == _state.ViewerPlayerId;
        _titleLabel.Text = isSelf ? $"Tu Cementerio y Exilio ({player.Name})" : $"Cementerio y Exilio de {player.Name}";
        _graveyardLabel.Text = $"Cementerio ({player.Graveyard.Count}) — orden de más reciente a más antiguo";
        _exileLabel.Text = $"Exilio ({player.Exile.Count})";

        RenderPlayerTabs(_state);
        _graveyardRow.RenderCards(player.Graveyard.Reverse(), _catalog);
        _exileRow.RenderCards(player.Exile.Reverse(), _catalog);
    }

    private void RenderPlayerTabs(PlayerViewState state)
    {
        ClearTabs();
        foreach (var p in state.Players)
        {
            var id = p.PlayerId;
            var tag = id == state.ViewerPlayerId ? "Yo" : p.Name;
            var btn = new Button
            {
                Text = $"{tag} (Cem: {p.Graveyard.Count} | Ex: {p.Exile.Count})",
                Disabled = id == _selectedPlayerId
            };
            Action handler = () => SelectPlayer(id);
            btn.Pressed += handler;
            _playersTabRow.AddChild(btn);
            _tabButtons.Add((btn, handler));
        }
    }

    private void SelectPlayer(int playerId)
    {
        _selectedPlayerId = playerId;
        Render();
    }

    private void ClearTabs()
    {
        foreach (var (btn, handler) in _tabButtons)
        {
            if (IsInstanceValid(btn)) { btn.Pressed -= handler; btn.QueueFree(); }
        }

        _tabButtons.Clear();
    }

    private void BindEvents(bool subscribe)
    {
        if (subscribe)
        {
            _closeButton.Pressed += OnClosePressed;
            _graveyardRow.CardHovered += OnRowHovered;
            _graveyardRow.CardClicked += OnRowClicked;
            _exileRow.CardHovered += OnRowHovered;
            _exileRow.CardClicked += OnRowClicked;
            return;
        }

        _closeButton.Pressed -= OnClosePressed;
        _graveyardRow.CardHovered -= OnRowHovered;
        _graveyardRow.CardClicked -= OnRowClicked;
        _exileRow.CardHovered -= OnRowHovered;
        _exileRow.CardClicked -= OnRowClicked;
    }

    private void OnClosePressed() => Visible = false;
    private void OnRowHovered(CardView card) => CardHovered?.Invoke(card);
    private void OnRowClicked(CardView card) => CardClicked?.Invoke(card);
}
