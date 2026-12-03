using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Panel visual de la Pila LIFO: muestra cada hechizo/habilidad de arriba hacia abajo con miniatura.
/// </summary>
public partial class StackPanel : VBoxContainer
{
    private static readonly PackedScene EntryScene = GD.Load<PackedScene>("res://UI/Table/StackItemEntryView.tscn");
    private static readonly Color EmptyCountColor = new(0.56f, 0.62f, 0.72f);
    private static readonly Color ActiveCountColor = new(0.95f, 0.76f, 0.30f);

    private readonly List<StackItemEntryView> _entries = [];
    private Label _countLabel = null!;
    private PanelContainer _emptyPanel = null!;
    private ScrollContainer _scroll = null!;
    private VBoxContainer _itemsList = null!;

    public event Action<StackItemView>? ItemHovered;

    public override void _Ready()
    {
        _countLabel = GetNode<Label>("HeaderRow/CountLabel");
        _emptyPanel = GetNode<PanelContainer>("EmptyPanel");
        _scroll = GetNode<ScrollContainer>("StackScroll");
        _itemsList = GetNode<VBoxContainer>("StackScroll/ItemsList");
    }

    public override void _ExitTree() => ClearEntries();

    public void Render(PlayerViewState state, DeckCatalogService catalog)
    {
        ClearEntries();
        var count = state.Stack.Count;
        var hasItems = count > 0;
        _emptyPanel.Visible = !hasItems;
        _scroll.Visible = hasItems;

        _countLabel.Text = hasItems ? $"{count} en pila" : "Vacía";
        _countLabel.AddThemeColorOverride("font_color", hasItems ? ActiveCountColor : EmptyCountColor);
        if (!hasItems) return;

        var playerNames = state.Players.ToDictionary(p => p.PlayerId, p => p.Name);
        for (var i = count - 1; i >= 0; i--)
        {
            var item = state.Stack[i];
            var position = count - i;
            var entry = EntryScene.Instantiate<StackItemEntryView>();
            _itemsList.AddChild(entry);

            var controllerName = playerNames.GetValueOrDefault(item.ControllerId, $"J{item.ControllerId + 1}");
            entry.Bind(position, isTop: position == 1, item, controllerName, catalog);
            entry.Hovered += OnEntryHovered;
            _entries.Add(entry);
        }
    }

    private void ClearEntries()
    {
        foreach (var entry in _entries)
        {
            if (!IsInstanceValid(entry)) continue;
            entry.Hovered -= OnEntryHovered;
            entry.QueueFree();
        }

        _entries.Clear();
    }

    private void OnEntryHovered(StackItemView item) => ItemHovered?.Invoke(item);
}
