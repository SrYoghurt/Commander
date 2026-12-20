using System;
using System.Linq;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Controles de Sandbox dentro de Modo Árbitro (solo Host): maná WUBRGC, enderezar,
/// Auto-Pass del Dummy y spawner rápido de cartas por nombre desde el catálogo local.
/// </summary>
public partial class SandboxToolsPanel : VBoxContainer
{
    private static readonly (string Label, Zone Zone)[] Zones =
    [
        ("Mano", Zone.Hand),
        ("Campo", Zone.Battlefield),
        ("Cementerio", Zone.Graveyard),
        ("Exilio", Zone.Exile),
        ("Command", Zone.Command),
        ("Tope bib.", Zone.Library)
    ];

    private Button _addManaButton = null!;
    private Button _untapButton = null!;
    private Button _autoPassToggle = null!;
    private LineEdit _cardInput = null!;
    private OptionButton _zoneOption = null!;
    private Button _spawnButton = null!;
    private Label _matchHint = null!;

    private DeckCatalogService? _catalog;
    private PlayerViewState? _lastState;
    private Func<int> _targetPlayerIdProvider = () => 0;
    private bool _syncingToggle;

    public event Action<PlayerAction>? ActionRequested;
    public event Action<string>? WarningRaised;

    public override void _Ready()
    {
        _addManaButton = GetNode<Button>("QuickRow/AddManaButton");
        _untapButton = GetNode<Button>("QuickRow/UntapButton");
        _autoPassToggle = GetNode<Button>("AutoPassToggle");
        _cardInput = GetNode<LineEdit>("SpawnRow/CardInput");
        _zoneOption = GetNode<OptionButton>("SpawnControls/ZoneOption");
        _spawnButton = GetNode<Button>("SpawnControls/SpawnButton");
        _matchHint = GetNode<Label>("MatchHintLabel");

        _zoneOption.Clear();
        for (var i = 0; i < Zones.Length; i++)
            _zoneOption.AddItem(Zones[i].Label, i);

        BindEvents(true);
    }

    public override void _ExitTree() => BindEvents(false);

    public void Configure(Func<int> targetPlayerIdProvider) =>
        _targetPlayerIdProvider = targetPlayerIdProvider ?? (() => 0);

    public void UpdateState(PlayerViewState state, DeckCatalogService catalog)
    {
        _catalog = catalog;
        _lastState = state;
        RefreshAutoPassButton();
    }

    public void RefreshAutoPassButton()
    {
        if (_lastState is null) return;
        var targetId = _targetPlayerIdProvider();
        var player = _lastState.Players.FirstOrDefault(p => p.PlayerId == targetId);
        if (player is null) return;

        _syncingToggle = true;
        _autoPassToggle.ButtonPressed = player.AutoPassTurn;
        _autoPassToggle.Text = $"Auto-Pass ({player.Name}): {(player.AutoPassTurn ? "ON" : "OFF")}";
        _syncingToggle = false;
    }

    private void BindEvents(bool subscribe)
    {
        if (subscribe)
        {
            _addManaButton.Pressed += OnAddManaPressed;
            _untapButton.Pressed += OnUntapPressed;
            _autoPassToggle.Toggled += OnAutoPassToggled;
            _cardInput.TextChanged += OnCardTextChanged;
            _cardInput.TextSubmitted += OnCardSubmitted;
            _spawnButton.Pressed += OnSpawnPressed;
            return;
        }

        _addManaButton.Pressed -= OnAddManaPressed;
        _untapButton.Pressed -= OnUntapPressed;
        _autoPassToggle.Toggled -= OnAutoPassToggled;
        _cardInput.TextChanged -= OnCardTextChanged;
        _cardInput.TextSubmitted -= OnCardSubmitted;
        _spawnButton.Pressed -= OnSpawnPressed;
    }

    private void OnAddManaPressed() =>
        ActionRequested?.Invoke(new RefereeAddManaAction(0, _targetPlayerIdProvider(), 10));

    private void OnUntapPressed() =>
        ActionRequested?.Invoke(new RefereeUntapAllAction(0, _targetPlayerIdProvider(), ClearSummoningSickness: true));

    private void OnAutoPassToggled(bool enabled)
    {
        if (_syncingToggle) return;
        ActionRequested?.Invoke(new RefereeSetAutoPassAction(0, _targetPlayerIdProvider(), enabled));
    }

    private void OnCardTextChanged(string text)
    {
        var found = FindBestMatch(text);
        _matchHint.Text = string.IsNullOrWhiteSpace(text)
            ? string.Empty
            : found is not null ? $"→ {found.Name}" : "Sin coincidencia en catálogo";
    }

    private void OnCardSubmitted(string _) => OnSpawnPressed();

    private void OnSpawnPressed()
    {
        var query = _cardInput.Text.Trim();
        if (string.IsNullOrWhiteSpace(query)) return;

        var found = FindBestMatch(query);
        if (found is null)
        {
            WarningRaised?.Invoke($"Sandbox: carta no encontrada '{query}'.");
            return;
        }

        var zoneIdx = Math.Clamp(_zoneOption.GetSelectedId(), 0, Zones.Length - 1);
        ActionRequested?.Invoke(new RefereeSpawnCardAction(0, _targetPlayerIdProvider(), found.Name, Zones[zoneIdx].Zone));
        _cardInput.Text = string.Empty;
        _matchHint.Text = string.Empty;
    }

    private CardDefinition? FindBestMatch(string rawQuery)
    {
        var catalog = _catalog?.Catalog;
        if (catalog is null || string.IsNullOrWhiteSpace(rawQuery)) return null;
        if (catalog.TryGetByName(rawQuery, out var exact)) return exact;

        var folded = CardNameNormalizer.Fold(rawQuery);
        if (folded.Length < 2) return null;
        return catalog.Cards.FirstOrDefault(c => CardNameNormalizer.Fold(c.Name).Contains(folded, StringComparison.Ordinal));
    }
}
