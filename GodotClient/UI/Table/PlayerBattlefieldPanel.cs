using System;
using System.Collections.Generic;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Organiza el campo de batalla propio por tipo y estado: atacantes arriba, criaturas al medio, tierras abajo a la izquierda y encantamientos/artefactos abajo a la derecha.
/// </summary>
public partial class PlayerBattlefieldPanel : VBoxContainer
{
    private PanelContainer _attackersLane = null!;
    private CardRowContainer _attackersRow = null!;
    private CardRowContainer _creaturesRow = null!;
    private CardRowContainer _landsRow = null!;
    private CardRowContainer _supportRow = null!;

    public event Action<CardView>? CardHovered;
    public event Action<CardView>? CardClicked;

    public override void _Ready()
    {
        _attackersLane = GetNode<PanelContainer>("AttackersLane");
        _attackersRow = GetNode<CardRowContainer>("AttackersLane/VBox/AttackersRow");
        _creaturesRow = GetNode<CardRowContainer>("CreaturesLane/VBox/CreaturesRow");
        _landsRow = GetNode<CardRowContainer>("BottomSupportSplit/LandsLane/VBox/LandsRow");
        _supportRow = GetNode<CardRowContainer>("BottomSupportSplit/SupportLane/VBox/SupportRow");
        SubscribeRows(true);
    }

    public override void _ExitTree() => SubscribeRows(false);

    public void Render(PlayerViewState state, DeckCatalogService catalog, IReadOnlySet<int>? selectedIds)
    {
        var lanes = BattlefieldLayoutClassifier.Classify(state, selectedIds);
        _attackersLane.Visible = lanes.Attackers.Count > 0;
        _attackersRow.RenderCards(lanes.Attackers, catalog, isCompact: true, selectedIds: selectedIds);
        _creaturesRow.RenderCards(lanes.Creatures, catalog, isCompact: true, selectedIds: selectedIds);
        _landsRow.RenderCards(lanes.Lands, catalog, isCompact: true, selectedIds: selectedIds);
        _supportRow.RenderCards(lanes.Support, catalog, isCompact: true, selectedIds: selectedIds);
    }

    private void SubscribeRows(bool subscribe)
    {
        foreach (var row in new[] { _attackersRow, _creaturesRow, _landsRow, _supportRow })
        {
            if (subscribe)
            {
                row.CardHovered += OnRowHovered;
                row.CardClicked += OnRowClicked;
            }
            else
            {
                row.CardHovered -= OnRowHovered;
                row.CardClicked -= OnRowClicked;
            }
        }
    }

    private void OnRowHovered(CardView card) => CardHovered?.Invoke(card);
    private void OnRowClicked(CardView card) => CardClicked?.Invoke(card);
}
