using System;
using System.Linq;
using Godot;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Modal flotante centrado para mover o dejar el comandante cuando cambia de zona.
/// </summary>
public partial class CommanderPromptBar : PanelContainer
{
    private Label _promptLabel = null!;
    private Button _moveCmdButton = null!;
    private Button _keepZoneButton = null!;
    private PendingCommanderReplacement? _pending;

    public event Action<int, int, bool>? ChoiceSelected;

    public override void _Ready()
    {
        _promptLabel = GetNode<Label>("Margin/VBox/PromptLabel");
        _moveCmdButton = GetNode<Button>("Margin/VBox/ButtonsRow/MoveCmdButton");
        _keepZoneButton = GetNode<Button>("Margin/VBox/ButtonsRow/KeepZoneButton");
        _moveCmdButton.Pressed += OnMovePressed;
        _keepZoneButton.Pressed += OnKeepPressed;
    }

    public override void _ExitTree()
    {
        _moveCmdButton.Pressed -= OnMovePressed;
        _keepZoneButton.Pressed -= OnKeepPressed;
    }

    public void UpdateState(PlayerViewState state)
    {
        _pending = state.PendingCommanderReplacements.FirstOrDefault();
        Visible = _pending is not null;
        if (_pending is not null)
        {
            _promptLabel.Text = $"Tu comandante (#{_pending.CardInstanceId}) fue a {_pending.FromZone}. ¿Mover a Command Zone?";
        }
    }

    private void OnMovePressed() => EmitChoice(true);
    private void OnKeepPressed() => EmitChoice(false);

    private void EmitChoice(bool moveToCommandZone)
    {
        if (_pending is not null)
        {
            ChoiceSelected?.Invoke(_pending.PlayerId, _pending.CardInstanceId, moveToCommandZone);
        }
    }
}
