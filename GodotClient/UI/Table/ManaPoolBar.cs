using System.Collections.Generic;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Mana;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Muestra la reserva de maná del jugador como píldoras/orbes de color MTG en vez de letras crudas (W/U/B/R/G/C).
/// </summary>
public partial class ManaPoolBar : HBoxContainer
{
    private static readonly ManaColor[] OrderedColors =
    [
        ManaColor.White,
        ManaColor.Blue,
        ManaColor.Black,
        ManaColor.Red,
        ManaColor.Green,
        ManaColor.Colorless
    ];

    private readonly Dictionary<ManaColor, (PanelContainer Pill, Panel Orb, Label Count)> _slots = [];
    private bool _built;

    public override void _Ready() => EnsureBuilt();

    public void UpdatePool(ManaPoolView pool)
    {
        EnsureBuilt();
        ApplySlot(ManaColor.White, pool.White);
        ApplySlot(ManaColor.Blue, pool.Blue);
        ApplySlot(ManaColor.Black, pool.Black);
        ApplySlot(ManaColor.Red, pool.Red);
        ApplySlot(ManaColor.Green, pool.Green);
        ApplySlot(ManaColor.Colorless, pool.Colorless);
    }

    private void EnsureBuilt()
    {
        if (_built) return;
        AddThemeConstantOverride("separation", 4);
        TooltipText = "Reserva de maná. Pulsa Z para deshacer la última acción de maná.";
        foreach (var color in OrderedColors)
        {
            var pill = new PanelContainer { TooltipText = $"Maná {ManaVisualPalette.Get(color).DisplayName}: 0" };
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 4);
            var orb = new Panel { CustomMinimumSize = new Vector2(11, 11), SizeFlagsVertical = SizeFlags.ShrinkCenter };
            var count = new Label { Text = "0", VerticalAlignment = VerticalAlignment.Center };
            count.AddThemeFontSizeOverride("font_size", 12);

            row.AddChild(orb);
            row.AddChild(count);
            pill.AddChild(row);
            AddChild(pill);
            _slots[color] = (pill, orb, count);
            ApplySlot(color, 0);
        }

        _built = true;
    }

    private void ApplySlot(ManaColor color, int amount)
    {
        var (pill, orb, count) = _slots[color];
        var isActive = amount > 0;
        var palette = ManaVisualPalette.Get(color);

        pill.AddThemeStyleboxOverride("panel", ManaVisualPalette.CreatePillStyle(color, isActive));
        orb.AddThemeStyleboxOverride("panel", ManaVisualPalette.CreateOrbStyle(color, isActive));
        count.Text = amount.ToString();
        count.AddThemeColorOverride("font_color", isActive ? palette.TextColor : new Color(0.55f, 0.60f, 0.68f));
        pill.TooltipText = $"Maná {palette.DisplayName}: {amount}. Pulsa Z para deshacer la última acción de maná.";
    }
}
