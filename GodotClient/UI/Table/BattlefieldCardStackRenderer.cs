using System;
using System.Collections.Generic;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

internal static class BattlefieldCardStackRenderer
{
    private static readonly PackedScene CardTileScene = GD.Load<PackedScene>("res://UI/Table/CardTileView.tscn");

    public static Control CreateGroup(
        BattlefieldCardGroup group,
        DeckCatalogService catalog,
        bool isCompact,
        IReadOnlySet<int>? selectedIds,
        Action<CardTileView> registerTile,
        bool isAttachment = false)
    {
        if (group.Attachments.Count == 0)
            return CreateTile(group.Card, catalog, isCompact, selectedIds?.Contains(group.Card.InstanceId) == true, registerTile, isAttachment);

        var stack = new VBoxContainer();
        stack.AddThemeConstantOverride("separation", 1);
        stack.AddChild(CreateTile(group.Card, catalog, isCompact, selectedIds?.Contains(group.Card.InstanceId) == true, registerTile, isAttachment));

        var attachmentsRow = new HBoxContainer();
        attachmentsRow.AddThemeConstantOverride("separation", 2);
        foreach (var attachment in group.Attachments)
        {
            attachmentsRow.AddChild(CreateGroup(attachment, catalog, isCompact, selectedIds, registerTile, isAttachment: true));
        }

        stack.AddChild(attachmentsRow);
        return stack;
    }

    public static CardTileView CreateTile(
        CardView card,
        DeckCatalogService catalog,
        bool isCompact,
        bool isSelected,
        Action<CardTileView> registerTile,
        bool isAttachment = false)
    {
        var tile = CardTileScene.Instantiate<CardTileView>();
        tile.Bind(card, catalog, isCompact, isSelected, isAttachment);
        registerTile(tile);
        return tile;
    }
}