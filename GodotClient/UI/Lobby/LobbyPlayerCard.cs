using Godot;
using GodotClient.Services;
using MtgEngine.Core.Lobby;

namespace GodotClient.UI.Lobby;

/// <summary>
/// Tarjeta visual de un asiento del Lobby que muestra jugador, mazo y retrato del comandante.
/// </summary>
public partial class LobbyPlayerCard : PanelContainer
{
    private Label _seatLabel = null!;
    private Label _playerNameLabel = null!;
    private TextureRect _commanderTexture = null!;
    private Label _placeholderLabel = null!;
    private Label _commanderNameLabel = null!;
    private Label _deckStatusLabel = null!;

    public override void _Ready()
    {
        _seatLabel = GetNode<Label>("Margin/VBox/HeaderRow/SeatLabel");
        _playerNameLabel = GetNode<Label>("Margin/VBox/HeaderRow/ReadyBadgeLabel");
        _commanderTexture = GetNode<TextureRect>("Margin/VBox/BodyRow/CommanderFrame/CommanderTexture");
        _placeholderLabel = GetNode<Label>("Margin/VBox/BodyRow/CommanderFrame/PlaceholderLabel");
        _commanderNameLabel = GetNode<Label>("Margin/VBox/BodyRow/InfoBox/CommanderNameLabel");
        _deckStatusLabel = GetNode<Label>("Margin/VBox/BodyRow/InfoBox/DeckStatusLabel");
    }

    /// <summary>
    /// Muestra el asiento como vacío esperando conexión.
    /// </summary>
    public void BindEmpty(int seatIndex)
    {
        _seatLabel.Text = $"Asiento {seatIndex + 1}";
        _playerNameLabel.Text = "Libre";
        _commanderTexture.Texture = null;
        _placeholderLabel.Visible = true;
        _placeholderLabel.Text = "Esperando\njugador...";
        _commanderNameLabel.Text = "Sin comandante";
        _deckStatusLabel.Text = "Conecta por Tailscale o LAN para unirte.";
    }

    /// <summary>
    /// Actualiza la tarjeta con los datos sincronizados del jugador y la textura local de su comandante.
    /// </summary>
    public void BindPlayer(LobbyPlayerInfo player, DeckCatalogService catalogService)
    {
        var hostTag = player.IsHost ? " (Host)" : string.Empty;
        _seatLabel.Text = $"Asiento {player.SeatIndex + 1}{hostTag} — {player.PlayerName}";
        _playerNameLabel.Text = !player.IsVersionCompatible
            ? "INCOMPATIBLE"
            : player.IsReadyToPlay ? "LISTO" : "Preparando";

        var commanderTitle = player.CommanderNames.Count > 0
            ? string.Join(" // ", player.CommanderNames)
            : "Sin comandante";
        _commanderNameLabel.Text = commanderTitle;

        var deckTitle = string.IsNullOrWhiteSpace(player.DeckName) ? "Sin mazo" : player.DeckName;
        var cacheState = !player.IsVersionCompatible
            ? player.CompatibilityWarning
            : player.CardsReady ? "Caché OK" : "Revisar cartas";
        _deckStatusLabel.Text = $"{deckTitle}\n{player.TotalCards} cartas • {cacheState}";

        BindCommanderPortrait(player, catalogService);
    }

    private void BindCommanderPortrait(LobbyPlayerInfo player, DeckCatalogService catalogService)
    {
        var imagePath = player.CommanderImagePaths.Count > 0 ? player.CommanderImagePaths[0] : string.Empty;
        var texture = catalogService.LoadCardTexture(imagePath);
        _commanderTexture.Texture = texture;
        _placeholderLabel.Visible = texture is null;
        _placeholderLabel.Text = string.IsNullOrWhiteSpace(imagePath)
            ? "Sin comandante"
            : "Imagen no\nencontrada";
    }
}
