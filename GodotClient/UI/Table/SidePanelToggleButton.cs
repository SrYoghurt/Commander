using Godot;

namespace GodotClient.UI.Table;

/// <summary>
/// Botón lateral compacto que oculta o muestra un panel lateral de la mesa para ampliar la vista del tablero.
/// </summary>
public partial class SidePanelToggleButton : Button
{
    [Export]
    public NodePath TargetPanelPath { get; set; } = string.Empty;

    [Export]
    public bool CollapseLeft { get; set; } = true;

    [Export]
    public string PanelDisplayName { get; set; } = "Panel";

    private Control? _targetPanel;

    public override void _Ready()
    {
        ToggleMode = true;
        FocusMode = FocusModeEnum.None;
        _targetPanel = string.IsNullOrEmpty(TargetPanelPath.ToString())
            ? null
            : GetNodeOrNull<Control>(TargetPanelPath);
        Toggled += OnPanelToggled;
        SyncVisual(ButtonPressed);
    }

    public override void _ExitTree() => Toggled -= OnPanelToggled;

    private void OnPanelToggled(bool collapsed)
    {
        if (_targetPanel is not null && IsInstanceValid(_targetPanel))
        {
            _targetPanel.Visible = !collapsed;
        }

        SyncVisual(collapsed);
    }

    private void SyncVisual(bool collapsed)
    {
        Text = CollapseLeft
            ? (collapsed ? "▶" : "◀")
            : (collapsed ? "◀" : "▶");
        TooltipText = collapsed
            ? $"Mostrar {PanelDisplayName}"
            : $"Ocultar {PanelDisplayName}";
    }
}
