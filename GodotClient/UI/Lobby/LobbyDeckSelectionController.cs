using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Lobby;
using MtgEngine.Core.Testing;

namespace GodotClient.UI.Lobby;

internal sealed class LobbyDeckSelectionController
{
    private const string SidebarPath = "Margin/RootVBox/ContentSplit/SidebarPanel/SidebarMargin/SidebarVBox";
    private readonly DeckCatalogService _catalogService;
    private readonly LobbyNetworkService _network;
    private readonly LineEdit _playerNameEdit;
    private readonly OptionButton _deckOption;
    private readonly Button _favoriteDeckButton;
    private readonly Button _reloadDecksButton;
    private readonly TextureRect _localCommanderTexture;
    private readonly Label _localValidationLabel;
    private readonly Button _readyButton;
    private readonly Action<string> _setStatusText;
    private readonly Action _updateStartButtons;
    private HashSet<string> _favoriteDecks;
    private IReadOnlyList<string> _orderedDecks = [];

    public LobbyDeckSelectionController(
        Control lobbyRoot,
        DeckCatalogService catalogService,
        LobbyNetworkService network,
        LineEdit playerNameEdit,
        Button readyButton,
        Action<string> setStatusText,
        Action updateStartButtons)
    {
        var sidebar = lobbyRoot.GetNode(SidebarPath);
        _catalogService = catalogService;
        _network = network;
        _playerNameEdit = playerNameEdit;
        _deckOption = sidebar.GetNode<OptionButton>("DeckRow/DeckOption");
        _favoriteDeckButton = sidebar.GetNode<Button>("DeckRow/FavoriteDeckButton");
        _reloadDecksButton = sidebar.GetNode<Button>("DeckRow/ReloadDecksButton");
        _localCommanderTexture = sidebar.GetNode<TextureRect>("PreviewRow/LocalCommanderTexture");
        _localValidationLabel = sidebar.GetNode<Label>("PreviewRow/ValidationScroll/LocalValidationLabel");
        _readyButton = readyButton;
        _setStatusText = setStatusText;
        _updateStartButtons = updateStartButtons;
        _favoriteDecks = FavoriteDecksService.LoadFromPath(FavoriteDecksService.GetDefaultPath());
    }

    public LobbyDeckSelection CurrentSelection { get; private set; } = new("Jugador", string.Empty, [], [], 0, false);

    public void BindEvents(bool subscribe)
    {
        if (subscribe)
        {
            _favoriteDeckButton.Pressed += OnFavoriteDeckPressed;
            _reloadDecksButton.Pressed += RefreshDecks;
            _deckOption.ItemSelected += OnDeckSelected;
            return;
        }

        _favoriteDeckButton.Pressed -= OnFavoriteDeckPressed;
        _reloadDecksButton.Pressed -= RefreshDecks;
        _deckOption.ItemSelected -= OnDeckSelected;
    }

    public void RefreshDecks()
    {
        var previous = GetSelectedDeckFileName();
        _deckOption.Clear();
        _orderedDecks = FavoriteDecksService.OrderDecksWithFavoritesFirst(_catalogService.GetAvailableDeckFiles(), _favoriteDecks);
        foreach (var deck in _orderedDecks) _deckOption.AddItem(FavoriteDecksService.FormatOptionLabel(deck, _favoriteDecks.Contains(deck)));
        if (_orderedDecks.Count == 0)
        {
            _localValidationLabel.Text = $"No hay archivos .txt en\n{_catalogService.DecksDirectory}";
            _readyButton.Disabled = true;
            _favoriteDeckButton.Disabled = true;
            _favoriteDeckButton.Text = "☆";
            return;
        }

        var (index, found) = FavoriteDecksService.ResolveSelectedIndex(_orderedDecks, previous);
        _deckOption.Select(index);
        if (!found) _setStatusText($"El mazo '{previous}' ya no existe; se seleccionó '{_orderedDecks[index]}'.");
        ValidateAndSyncDeck(_orderedDecks[index]);
    }

    public void UpdatePlayerName(string newName) =>
        _network.SendDeckSelection(CurrentSelection = CurrentSelection with { PlayerName = newName });

    private string? GetSelectedDeckFileName() =>
        _deckOption.Selected >= 0 && _deckOption.Selected < _orderedDecks.Count ? _orderedDecks[_deckOption.Selected] : null;

    private void OnFavoriteDeckPressed()
    {
        if (GetSelectedDeckFileName() is not { } deck) return;
        var (updated, isFav) = FavoriteDecksService.ToggleFavorite(_favoriteDecks, deck);
        _favoriteDecks = updated;
        FavoriteDecksService.SaveToPath(FavoriteDecksService.GetDefaultPath(), _favoriteDecks);
        RefreshDecks();
        _setStatusText(isFav ? $"Mazo '{deck}' guardado en favoritos." : $"Mazo '{deck}' quitado de favoritos.");
    }

    private void OnDeckSelected(long index)
    {
        if (index >= 0 && index < _orderedDecks.Count) ValidateAndSyncDeck(_orderedDecks[(int)index]);
    }

    private void ValidateAndSyncDeck(string deckFileName)
    {
        var result = _catalogService.ValidateDeckFile(deckFileName);
        UpdateLocalValidationPreview(result, _favoriteDecks.Contains(deckFileName));
        CurrentSelection = new LobbyDeckSelection(_playerNameEdit.Text, result.DeckName,
            result.Commanders.Select(c => c.Name).ToArray(), result.Commanders.Select(c => c.ImagePath).ToArray(),
            result.TotalMainAndCommanders, result.IsReady, MatchProtocolInfo.CurrentProtocolVersion, _catalogService.Catalog.Fingerprint);
        _readyButton.Disabled = !result.IsReady;
        _readyButton.TooltipText = result.IsReady ? "Indica que estás listo para iniciar." : "Mazo no listo: revisa la previsualización y los requisitos.";
        if (!result.IsReady) _readyButton.ButtonPressed = false;
        _network.SendDeckSelection(CurrentSelection);
        _updateStartButtons();
    }

    private void UpdateLocalValidationPreview(DeckValidationResult result, bool isFavorite)
    {
        _favoriteDeckButton.Disabled = false;
        _favoriteDeckButton.Text = isFavorite ? "★" : "☆";
        _favoriteDeckButton.TooltipText = isFavorite ? "Quitar este mazo de favoritos." : "Guardar este mazo en favoritos.";
        var commanderNames = result.Commanders.Count > 0 ? string.Join(" // ", result.Commanders.Select(c => c.Name)) : "Sin comandante";
        _localCommanderTexture.Texture = _catalogService.LoadCardTexture(result.Commanders.Count > 0 ? result.Commanders[0].ImagePath : string.Empty);
        var status = result.IsReady ? "OK para jugar" : "Incompleto";
        var legalityNote = result.CommanderLegalityWarnings.Count > 0 ? $"\nAvisos EDH: {result.CommanderLegalityWarnings.Count}" : string.Empty;
        _localValidationLabel.Text = $"Comandante:\n{commanderNames}\n\nCartas: {result.TotalMainAndCommanders}/100\nFaltan defs: {result.MissingDefinitions.Count}\nFaltan imgs: {result.MissingImages.Count}\nEstado: {status}{legalityNote}";
    }
}