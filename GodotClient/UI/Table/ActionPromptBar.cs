using System;
using System.Collections.Generic;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Mana;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Barra dinámica para elegir color de maná al girar permanentes multicolores o seleccionar objetivos de hechizos.
/// </summary>
public partial class ActionPromptBar : PanelContainer
{
    private readonly List<(Button Button, Action Handler)> _dynamicButtons = [];
    private Label _promptLabel = null!;
    private HFlowContainer _optionsRow = null!;
    private Button _cancelButton = null!;

    public event Action<ManaColor>? ManaColorSelected;
    public event Action<int>? TargetSelected;
    public event Action? Cancelled;

    public override void _Ready()
    {
        _promptLabel = GetNode<Label>("Margin/HBox/PromptLabel");
        _optionsRow = GetNode<HFlowContainer>("Margin/HBox/OptionsRow");
        _cancelButton = GetNode<Button>("Margin/HBox/CancelButton");
        _cancelButton.Pressed += OnCancelPressed;
    }

    public override void _ExitTree()
    {
        _cancelButton.Pressed -= OnCancelPressed;
        ClearOptionButtons();
    }

    public void UpdateState(PlayerViewState state, TableActionPromptState promptState)
    {
        ClearOptionButtons();
        Visible = promptState.HasPendingPrompt;
        if (!promptState.HasPendingPrompt)
        {
            return;
        }

        if (promptState.PendingManaSource is CardView manaCard)
        {
            RenderManaChoices(manaCard);
            return;
        }

        if (promptState.PendingSpellTarget is CardView spellCard)
        {
            RenderTargetChoices(state, spellCard);
        }
    }

    private void RenderManaChoices(CardView manaCard)
    {
        _promptLabel.Text = $"Elige maná para {manaCard.Name}:";
        foreach (var color in manaCard.AvailableTapManaColors)
        {
            var captured = color;
            AddOptionButton(FormatManaLabel(color), () => ManaColorSelected?.Invoke(captured));
        }
    }

    private void RenderTargetChoices(PlayerViewState state, CardView spellCard)
    {
        var kind = spellCard.RequiredTargetKind;
        _promptLabel.Text = BuildTargetPromptText(spellCard.Name, kind);

        if (kind is TargetKind.Player or TargetKind.CreatureOrPlayer)
        {
            foreach (var player in state.Players)
            {
                if (player.HasLost) continue;
                var label = player.PlayerId == state.ViewerPlayerId ? $"Yo ({player.Name})" : player.Name;
                var capturedId = player.PlayerId;
                AddOptionButton(label, () => TargetSelected?.Invoke(capturedId));
            }
        }

        if (kind == TargetKind.SpellOnStack)
        {
            foreach (var item in state.Stack)
            {
                var capturedId = item.StackItemId;
                AddOptionButton($"{item.CardName} (J{item.ControllerId + 1})", () => TargetSelected?.Invoke(capturedId));
            }
        }
    }

    private void AddOptionButton(string text, Action onPressed)
    {
        var button = new Button { Text = text };
        button.Pressed += onPressed;
        _optionsRow.AddChild(button);
        _dynamicButtons.Add((button, onPressed));
    }

    private void ClearOptionButtons()
    {
        foreach (var (btn, handler) in _dynamicButtons)
        {
            if (!IsInstanceValid(btn)) continue;
            btn.Pressed -= handler;
            btn.QueueFree();
        }

        _dynamicButtons.Clear();
    }

    private static string BuildTargetPromptText(string cardName, TargetKind kind) => kind switch
    {
        TargetKind.SpellOnStack => $"Elige hechizo en la pila para {cardName}:",
        TargetKind.Player => $"Elige jugador objetivo para {cardName}:",
        TargetKind.CreatureOrPlayer => $"Haz clic en una criatura o elige jugador para {cardName}:",
        _ => $"Haz clic en el permanente objetivo en mesa para {cardName}:"
    };

    private static string FormatManaLabel(ManaColor color) => color switch
    {
        ManaColor.White => "{W} Blanco",
        ManaColor.Blue => "{U} Azul",
        ManaColor.Black => "{B} Negro",
        ManaColor.Red => "{R} Rojo",
        ManaColor.Green => "{G} Verde",
        _ => "{C} Incoloro"
    };

    private void OnCancelPressed() => Cancelled?.Invoke();
}
