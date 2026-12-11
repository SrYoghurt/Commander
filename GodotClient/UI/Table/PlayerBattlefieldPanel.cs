using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Organiza el campo de batalla propio por tipo; los atacantes permanecen en la fila de criaturas.
/// </summary>
public partial class PlayerBattlefieldPanel : VBoxContainer
{
    private CardRowContainer _creaturesRow = null!;
    private CardRowContainer _landsRow = null!;
    private CardRowContainer _supportRow = null!;

    public event Action<CardView>? CardHovered;
    public event Action<CardView>? CardUnhovered;
    public event Action<CardView>? CardClicked;

    public override void _Ready()
    {
        _creaturesRow = GetNode<CardRowContainer>("CreaturesLane/CreaturesRow");
        _landsRow = GetNode<CardRowContainer>("BottomSupportSplit/LandsLane/LandsRow");
        _supportRow = GetNode<CardRowContainer>("BottomSupportSplit/SupportLane/SupportRow");
        SubscribeRows(true);
    }

    public override void _ExitTree() => SubscribeRows(false);

    public void Render(PlayerViewState state, DeckCatalogService catalog, IReadOnlySet<int>? selectedIds)
    {
        var lanes = BattlefieldLayoutClassifier.Classify(state);
        var highlightedIds = selectedIds?.ToHashSet() ?? [];
        highlightedIds.UnionWith(state.Battlefield
            .Where(card => card.ControllerId == state.ViewerPlayerId && state.AttackerToDefender.ContainsKey(card.InstanceId))
            .Select(card => card.InstanceId));
        _creaturesRow.RenderBattlefieldGroups(lanes.Creatures, catalog, isCompact: true, selectedIds: highlightedIds);
        _landsRow.RenderBattlefieldGroups(lanes.Lands, catalog, isCompact: true, selectedIds: selectedIds);
        _supportRow.RenderBattlefieldGroups(lanes.Support, catalog, isCompact: true, selectedIds: selectedIds);
    }

    private void SubscribeRows(bool subscribe)
    {
        foreach (var row in new[] { _creaturesRow, _landsRow, _supportRow })
        {
            if (subscribe)
            {
                row.CardHovered += OnRowHovered;
                row.CardUnhovered += OnRowUnhovered;
                row.CardClicked += OnRowClicked;
            }
            else
            {
                row.CardHovered -= OnRowHovered;
                row.CardUnhovered -= OnRowUnhovered;
                row.CardClicked -= OnRowClicked;
            }
        }
    }

    private void OnRowHovered(CardView card) => CardHovered?.Invoke(card);
    private void OnRowUnhovered(CardView card) => CardUnhovered?.Invoke(card);
    private void OnRowClicked(CardView card) => CardClicked?.Invoke(card);
}
