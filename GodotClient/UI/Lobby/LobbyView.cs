using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Lobby;

namespace GodotClient.UI.Lobby;

/// <summary>
/// Pantalla principal del Lobby multijugador: coordina conexión ENet, selección de mazo y asientos.
/// </summary>
public partial class LobbyView : Control
{
    private LobbyNetworkService _network = null!;
    private DeckCatalogService _catalogService = null!;
    private LobbyPlayerCard[] _seatCards = [];
    private LineEdit _playerNameEdit = null!;
    private LineEdit _ipEdit = null!;
    private SpinBox _portSpinBox = null!;
    private Button _hostButton = null!;
    private Button _joinButton = null!;
    private Button _disconnectButton = null!;
    private OptionButton _deckOption = null!;
    private Button _reloadDecksButton = null!;
    private TextureRect _localCommanderTexture = null!;
    private Label _localValidationLabel = null!;
    private Button _readyButton = null!;
    private Label _roomCountLabel = null!;
    private Label _statusLabel = null!;
    private LobbyDeckSelection _currentSelection = new("Jugador", string.Empty, [], [], 0, false);

    public override void _Ready()
    {
        _catalogService = new DeckCatalogService(new LocalDataPaths());
        BindUiNodes();
        BindEvents(true);
        RenderSeats([]);
        _ = InitializeCatalogAndDecksAsync();
    }

    public override void _ExitTree() => BindEvents(false);

    private void BindUiNodes()
    {
        _network = GetNode<LobbyNetworkService>("LobbyNetworkService");
        _playerNameEdit = GetNode<LineEdit>("Margin/RootVBox/ContentSplit/SidebarPanel/SidebarMargin/SidebarVBox/PlayerNameEdit");
        _ipEdit = GetNode<LineEdit>("Margin/RootVBox/ContentSplit/SidebarPanel/SidebarMargin/SidebarVBox/NetworkRow/IpEdit");
        _portSpinBox = GetNode<SpinBox>("Margin/RootVBox/ContentSplit/SidebarPanel/SidebarMargin/SidebarVBox/NetworkRow/PortSpinBox");
        _hostButton = GetNode<Button>("Margin/RootVBox/ContentSplit/SidebarPanel/SidebarMargin/SidebarVBox/ButtonsRow/HostButton");
        _joinButton = GetNode<Button>("Margin/RootVBox/ContentSplit/SidebarPanel/SidebarMargin/SidebarVBox/ButtonsRow/JoinButton");
        _disconnectButton = GetNode<Button>("Margin/RootVBox/ContentSplit/SidebarPanel/SidebarMargin/SidebarVBox/ButtonsRow/DisconnectButton");
        _deckOption = GetNode<OptionButton>("Margin/RootVBox/ContentSplit/SidebarPanel/SidebarMargin/SidebarVBox/DeckRow/DeckOption");
        _reloadDecksButton = GetNode<Button>("Margin/RootVBox/ContentSplit/SidebarPanel/SidebarMargin/SidebarVBox/DeckRow/ReloadDecksButton");
        _localCommanderTexture = GetNode<TextureRect>("Margin/RootVBox/ContentSplit/SidebarPanel/SidebarMargin/SidebarVBox/PreviewRow/LocalCommanderTexture");
        _localValidationLabel = GetNode<Label>("Margin/RootVBox/ContentSplit/SidebarPanel/SidebarMargin/SidebarVBox/PreviewRow/LocalValidationLabel");
        _readyButton = GetNode<Button>("Margin/RootVBox/ContentSplit/SidebarPanel/SidebarMargin/SidebarVBox/ReadyButton");
        _roomCountLabel = GetNode<Label>("Margin/RootVBox/TopBar/RoomCountLabel");
        _statusLabel = GetNode<Label>("Margin/RootVBox/StatusLabel");
        _seatCards = Enumerable.Range(0, 4)
            .Select(i => GetNode<LobbyPlayerCard>($"Margin/RootVBox/ContentSplit/SeatsGrid/Seat{i}"))
            .ToArray();
    }

    private void BindEvents(bool subscribe)
    {
        if (subscribe)
        {
            _hostButton.Pressed += OnHostPressed;
            _joinButton.Pressed += OnJoinPressed;
            _disconnectButton.Pressed += OnDisconnectPressed;
            _reloadDecksButton.Pressed += RefreshDecks;
            _deckOption.ItemSelected += OnDeckSelected;
            _playerNameEdit.TextChanged += OnPlayerNameChanged;
            _readyButton.Toggled += OnReadyToggled;
            _network.LobbyPlayersChanged += RenderSeats;
            _network.StatusMessageLogged += SetStatusText;
            _network.ConnectionStateChanged += UpdateConnectionButtons;
            return;
        }

        _hostButton.Pressed -= OnHostPressed;
        _joinButton.Pressed -= OnJoinPressed;
        _disconnectButton.Pressed -= OnDisconnectPressed;
        _reloadDecksButton.Pressed -= RefreshDecks;
        _deckOption.ItemSelected -= OnDeckSelected;
        _playerNameEdit.TextChanged -= OnPlayerNameChanged;
        _readyButton.Toggled -= OnReadyToggled;
        _network.LobbyPlayersChanged -= RenderSeats;
        _network.StatusMessageLogged -= SetStatusText;
        _network.ConnectionStateChanged -= UpdateConnectionButtons;
    }

    private async System.Threading.Tasks.Task InitializeCatalogAndDecksAsync()
    {
        var count = await _catalogService.LoadCatalogAsync();
        SetStatusText($"Catálogo local cargado: {count} cartas.");
        RefreshDecks();
    }

    private void RefreshDecks()
    {
        _deckOption.Clear();
        var decks = _catalogService.GetAvailableDeckFiles();
        foreach (var deck in decks)
        {
            _deckOption.AddItem(deck);
        }

        if (decks.Count == 0)
        {
            _localValidationLabel.Text = $"No hay archivos .txt en\n{_catalogService.DecksDirectory}";
            _readyButton.Disabled = true;
            return;
        }

        _deckOption.Select(0);
        ValidateAndSyncDeck(decks[0]);
    }

    private void ValidateAndSyncDeck(string deckFileName)
    {
        var result = _catalogService.ValidateDeckFile(deckFileName);
        UpdateLocalValidationPreview(result);

        _currentSelection = new LobbyDeckSelection(
            _playerNameEdit.Text,
            result.DeckName,
            result.Commanders.Select(c => c.Name).ToArray(),
            result.Commanders.Select(c => c.ImagePath).ToArray(),
            result.TotalMainAndCommanders,
            result.IsReady);

        _readyButton.Disabled = !result.IsReady;
        if (!result.IsReady && _readyButton.ButtonPressed)
        {
            _readyButton.ButtonPressed = false;
        }

        _network.SendDeckSelection(_currentSelection);
    }

    private void UpdateLocalValidationPreview(DeckValidationResult result)
    {
        var cmdrNames = result.Commanders.Count > 0 ? string.Join(" // ", result.Commanders.Select(c => c.Name)) : "Sin comandante";
        var imagePath = result.Commanders.Count > 0 ? result.Commanders[0].ImagePath : string.Empty;
        _localCommanderTexture.Texture = _catalogService.LoadCardTexture(imagePath);

        var status = result.IsReady ? "OK para jugar" : "Incompleto";
        _localValidationLabel.Text = $"Comandante:\n{cmdrNames}\n\nCartas: {result.TotalMainAndCommanders}/100\nFaltan defs: {result.MissingDefinitions.Count}\nFaltan imgs: {result.MissingImages.Count}\nEstado: {status}";
    }

    private void RenderSeats(IReadOnlyList<LobbyPlayerInfo> players)
    {
        _roomCountLabel.Text = $"{players.Count} / {LobbyRoomState.MaxPlayers} jugadores";
        var bySeat = players.ToDictionary(p => p.SeatIndex);
        for (var seat = 0; seat < _seatCards.Length; seat++)
        {
            if (bySeat.TryGetValue(seat, out var player))
            {
                _seatCards[seat].BindPlayer(player, _catalogService);
                continue;
            }

            _seatCards[seat].BindEmpty(seat);
        }
    }

    private void UpdateConnectionButtons(bool connected)
    {
        _disconnectButton.Disabled = !connected;
        if (!connected)
        {
            _readyButton.ButtonPressed = false;
        }
    }

    private void OnHostPressed() => _network.HostRoom(_playerNameEdit.Text, (int)_portSpinBox.Value, _currentSelection);
    private void OnJoinPressed() => _network.JoinRoom(_playerNameEdit.Text, _ipEdit.Text.Trim(), (int)_portSpinBox.Value, _currentSelection);
    private void OnDisconnectPressed() { _network.Disconnect(); SetStatusText("Desconectado de la sala."); }
    private void OnDeckSelected(long index) => ValidateAndSyncDeck(_deckOption.GetItemText((int)index));
    private void OnPlayerNameChanged(string newName)
    {
        _currentSelection = _currentSelection with { PlayerName = newName };
        _network.SendDeckSelection(_currentSelection);
    }
    private void OnReadyToggled(bool pressed) => _network.SetReady(pressed);
    private void SetStatusText(string message) => _statusLabel.Text = message;
}
