using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Lobby;
using MtgEngine.Core.Testing;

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
    private Button _startMatchButton = null!;
    private Label _startMatchReasonLabel = null!;
    private OptionButton _soloCountOption = null!;
    private Button _soloTestButton = null!;
    private OptionButton _rigOption = null!;
    private Button _launchRigButton = null!;
    private Button _optionsButton = null!;
    private Label _roomCountLabel = null!;
    private Label _statusLabel = null!;
    private LobbyDeckSelection _currentSelection = new("Jugador", string.Empty, [], [], 0, false);

    public event Action<bool, int, IReadOnlyList<LobbyPlayerInfo>, DeckCatalogService>? StartMatchRequested;
    public event Action<string, IReadOnlyList<LobbyPlayerInfo>, DeckCatalogService>? StartRigRequested;
    public event Action? OptionsRequested;

    public DeckCatalogService CatalogService => _catalogService;

    public void ReturnFromMatch()
    {
        if (_network.IsSessionActive && !_network.IsHost) { _network.Disconnect(); return; }
        if (_network.IsSessionActive) { _network.SetReady(false); _readyButton.SetPressedNoSignal(false); }
    }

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
        const string sb = "Margin/RootVBox/ContentSplit/SidebarPanel/SidebarMargin/SidebarVBox";
        _network = GetNode<LobbyNetworkService>("LobbyNetworkService");
        _playerNameEdit = GetNode<LineEdit>($"{sb}/PlayerNameEdit");
        _ipEdit = GetNode<LineEdit>($"{sb}/NetworkRow/IpEdit");
        _portSpinBox = GetNode<SpinBox>($"{sb}/NetworkRow/PortSpinBox");
        _hostButton = GetNode<Button>($"{sb}/ButtonsRow/HostButton");
        _joinButton = GetNode<Button>($"{sb}/ButtonsRow/JoinButton");
        _disconnectButton = GetNode<Button>($"{sb}/ButtonsRow/DisconnectButton");
        _deckOption = GetNode<OptionButton>($"{sb}/DeckRow/DeckOption");
        _reloadDecksButton = GetNode<Button>($"{sb}/DeckRow/ReloadDecksButton");
        _localCommanderTexture = GetNode<TextureRect>($"{sb}/PreviewRow/LocalCommanderTexture");
        _localValidationLabel = GetNode<Label>($"{sb}/PreviewRow/ValidationScroll/LocalValidationLabel");
        _readyButton = GetNode<Button>($"{sb}/ReadyButton");
        _startMatchButton = GetNode<Button>($"{sb}/StartMatchRow/StartMatchButton");
        _startMatchReasonLabel = GetNode<Label>($"{sb}/StartMatchReasonLabel");
        _soloCountOption = GetNode<OptionButton>($"{sb}/StartMatchRow/SoloCountOption");
        _soloTestButton = GetNode<Button>($"{sb}/StartMatchRow/SoloTestButton");
        _rigOption = GetNode<OptionButton>($"{sb}/RigRow/RigOption");
        _launchRigButton = GetNode<Button>($"{sb}/RigRow/LaunchRigButton");
        foreach (var rig in DebugRigCatalog.All) _rigOption.AddItem(rig.DisplayName);
        _roomCountLabel = GetNode<Label>("Margin/RootVBox/TopBar/RoomCountLabel");
        _optionsButton = GetNode<Button>("Margin/RootVBox/TopBar/OptionsButton");
        _statusLabel = GetNode<Label>("Margin/RootVBox/StatusLabel");
        _seatCards = Enumerable.Range(0, 4).Select(i => GetNode<LobbyPlayerCard>($"Margin/RootVBox/ContentSplit/SeatsGrid/Seat{i}")).ToArray();
    }

    private void BindEvents(bool subscribe)
    {
        if (subscribe)
        {
            _hostButton.Pressed += OnHostPressed; _joinButton.Pressed += OnJoinPressed; _disconnectButton.Pressed += OnDisconnectPressed;
            _reloadDecksButton.Pressed += RefreshDecks; _deckOption.ItemSelected += OnDeckSelected;
            _playerNameEdit.TextChanged += OnPlayerNameChanged; _readyButton.Toggled += OnReadyToggled;
            _startMatchButton.Pressed += OnStartMatchPressed; _soloTestButton.Pressed += OnSoloTestPressed; _launchRigButton.Pressed += OnLaunchRigPressed; _optionsButton.Pressed += OnOptionsPressed;
            _network.LobbyPlayersChanged += RenderSeats; _network.StatusMessageLogged += SetStatusText; _network.ConnectionStateChanged += UpdateConnectionButtons;
            return;
        }
        _hostButton.Pressed -= OnHostPressed; _joinButton.Pressed -= OnJoinPressed; _disconnectButton.Pressed -= OnDisconnectPressed;
        _reloadDecksButton.Pressed -= RefreshDecks; _deckOption.ItemSelected -= OnDeckSelected;
        _playerNameEdit.TextChanged -= OnPlayerNameChanged; _readyButton.Toggled -= OnReadyToggled;
        _startMatchButton.Pressed -= OnStartMatchPressed; _soloTestButton.Pressed -= OnSoloTestPressed; _launchRigButton.Pressed -= OnLaunchRigPressed; _optionsButton.Pressed -= OnOptionsPressed;
        _network.LobbyPlayersChanged -= RenderSeats; _network.StatusMessageLogged -= SetStatusText; _network.ConnectionStateChanged -= UpdateConnectionButtons;
    }

    private async System.Threading.Tasks.Task InitializeCatalogAndDecksAsync()
    {
        var count = await _catalogService.LoadCatalogAsync();
        SetStatusText($"Catálogo cargado: {count} cartas (v{MatchProtocolInfo.CurrentProtocolVersion} • #{_catalogService.Catalog.Fingerprint}).");
        RefreshDecks();
    }

    private void RefreshDecks()
    {
        var previous = _deckOption.Selected >= 0 ? _deckOption.GetItemText(_deckOption.Selected) : null;
        _deckOption.Clear();
        var decks = _catalogService.GetAvailableDeckFiles();
        foreach (var deck in decks) _deckOption.AddItem(deck);
        if (decks.Count == 0)
        {
            _localValidationLabel.Text = $"No hay archivos .txt en\n{_catalogService.DecksDirectory}";
            _readyButton.Disabled = true;
            return;
        }

        var index = 0;
        var found = previous is null;
        for (var i = 0; i < decks.Count; i++)
        {
            if (decks[i] != previous) continue;
            index = i;
            found = true;
            break;
        }

        _deckOption.Select(index);
        if (!found) SetStatusText($"El mazo '{previous}' ya no existe; se seleccionó '{decks[index]}'.");
        ValidateAndSyncDeck(decks[index]);
    }

    private void ValidateAndSyncDeck(string deckFileName)
    {
        var result = _catalogService.ValidateDeckFile(deckFileName);
        UpdateLocalValidationPreview(result);

        _currentSelection = new LobbyDeckSelection(_playerNameEdit.Text, result.DeckName,
            result.Commanders.Select(c => c.Name).ToArray(), result.Commanders.Select(c => c.ImagePath).ToArray(),
            result.TotalMainAndCommanders, result.IsReady,
            MatchProtocolInfo.CurrentProtocolVersion, _catalogService.Catalog.Fingerprint);

        _readyButton.Disabled = !result.IsReady;
        _readyButton.TooltipText = result.IsReady ? "Indica que estás listo para iniciar." : "Mazo no listo: revisa la previsualización y los requisitos.";
        if (!result.IsReady) _readyButton.ButtonPressed = false;
        _network.SendDeckSelection(_currentSelection);
        UpdateStartButtons(_network.CurrentPlayers);
    }

    private void UpdateLocalValidationPreview(DeckValidationResult result)
    {
        var cmdrNames = result.Commanders.Count > 0 ? string.Join(" // ", result.Commanders.Select(c => c.Name)) : "Sin comandante";
        var imagePath = result.Commanders.Count > 0 ? result.Commanders[0].ImagePath : string.Empty;
        _localCommanderTexture.Texture = _catalogService.LoadCardTexture(imagePath);
        var status = result.IsReady ? "OK para jugar" : "Incompleto";
        var legNote = result.CommanderLegalityWarnings.Count > 0 ? $"\nAvisos EDH: {result.CommanderLegalityWarnings.Count}" : string.Empty;
        _localValidationLabel.Text = $"Comandante:\n{cmdrNames}\n\nCartas: {result.TotalMainAndCommanders}/100\nFaltan defs: {result.MissingDefinitions.Count}\nFaltan imgs: {result.MissingImages.Count}\nEstado: {status}{legNote}";
    }

    private void RenderSeats(IReadOnlyList<LobbyPlayerInfo> players)
    {
        _roomCountLabel.Text = $"{players.Count} / {LobbyRoomState.MaxPlayers} jugadores (mín. {LobbyRoomState.MinPlayers})";
        var bySeat = players.ToDictionary(p => p.SeatIndex);
        for (var seat = 0; seat < _seatCards.Length; seat++)
        {
            if (bySeat.TryGetValue(seat, out var player)) _seatCards[seat].BindPlayer(player, _catalogService);
            else _seatCards[seat].BindEmpty(seat);
        }

        UpdateStartButtons(players);
    }

    private void UpdateConnectionButtons(bool connected)
    {
        _disconnectButton.Disabled = !connected;
        if (!connected) _readyButton.ButtonPressed = false;
        UpdateStartButtons(_network.CurrentPlayers);
    }

    private void UpdateStartButtons(IReadOnlyList<LobbyPlayerInfo> players)
    {
        var isHost = _network.IsHost;
        _startMatchButton.Text = players.Count >= LobbyRoomState.MinPlayers ? $"Iniciar Partida ({players.Count}P)" : "Iniciar Partida (2-4P)";
        var disabledReason = LobbyStartRequirementBuilder.Build(_network.IsSessionActive, isHost, players);
        _startMatchButton.Disabled = !string.IsNullOrEmpty(disabledReason);
        _startMatchReasonLabel.Text = disabledReason;
        _startMatchReasonLabel.Visible = !string.IsNullOrEmpty(disabledReason);
        _startMatchButton.TooltipText = string.IsNullOrEmpty(disabledReason) ? "Todos los jugadores están listos." : disabledReason;
        _soloTestButton.Disabled = !(_currentSelection.CardsReady && (!isHost || players.Count >= 1));
        _soloTestButton.TooltipText = _soloTestButton.Disabled ? "Corrige el mazo seleccionado antes de iniciar la prueba." : "Probar el mazo seleccionado contra bots.";
        _launchRigButton.Disabled = _network.IsSessionActive && !isHost;
        _launchRigButton.TooltipText = _launchRigButton.Disabled ? "Solo el anfitrión puede iniciar un rig durante una sala activa." : "Iniciar el rig de prueba seleccionado.";
    }

    private int SelectedSoloPlayerCount => _soloCountOption.Selected >= 0 ? _soloCountOption.GetSelectedId() : LobbyRoomState.MaxPlayers;
    private void OnHostPressed() => _network.HostRoom(_playerNameEdit.Text, (int)_portSpinBox.Value, _currentSelection);
    private void OnJoinPressed() => _network.JoinRoom(_playerNameEdit.Text, _ipEdit.Text.Trim(), (int)_portSpinBox.Value, _currentSelection);
    private void OnDisconnectPressed() { _network.Disconnect(); SetStatusText("Desconectado de la sala."); }
    private void OnDeckSelected(long index) => ValidateAndSyncDeck(_deckOption.GetItemText((int)index));
    private void OnPlayerNameChanged(string newName) => _network.SendDeckSelection(_currentSelection = _currentSelection with { PlayerName = newName });
    private void OnReadyToggled(bool pressed) => _network.SetReady(pressed);
    private void OnStartMatchPressed() => StartMatchRequested?.Invoke(false, _network.CurrentPlayers.Count, _network.CurrentPlayers, _catalogService);
    private void OnSoloTestPressed() => StartMatchRequested?.Invoke(true, SelectedSoloPlayerCount, MatchLaunchBuilder.EnsureHostPlayerList(_network.IsHost, _network.CurrentPlayers, _currentSelection), _catalogService);
    private void OnLaunchRigPressed() { var idx = Math.Clamp(_rigOption.Selected, 0, DebugRigCatalog.All.Count - 1); StartRigRequested?.Invoke(DebugRigCatalog.All[idx].Id, MatchLaunchBuilder.EnsureHostPlayerList(_network.IsHost, _network.CurrentPlayers, _currentSelection), _catalogService); }
    private void OnOptionsPressed() => OptionsRequested?.Invoke();
    private void SetStatusText(string message) => _statusLabel.Text = message;
}
