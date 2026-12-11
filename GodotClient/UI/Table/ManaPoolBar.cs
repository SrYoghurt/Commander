using System.Collections.Generic;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Mana;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Muestra la reserva de maná del jugador con símbolos oficiales de WotC (SVG) y pulso sutil al ganar maná.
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

    private sealed record ManaSlot(PanelContainer Pill, TextureRect? SymbolIcon, Panel? FallbackOrb, Label Count);

    private readonly Dictionary<ManaColor, ManaSlot> _slots = [];
    private readonly Dictionary<ManaColor, int> _previousAmounts = [];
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

            TextureRect? icon = null;
            Panel? fallbackOrb = null;
            var texture = ManaSymbolIconCatalog.LoadManaTexture(color);
            if (texture is not null)
            {
                icon = new TextureRect
                {
                    Texture = texture,
                    CustomMinimumSize = new Vector2(15, 15),
                    SizeFlagsVertical = SizeFlags.ShrinkCenter,
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                    TextureFilter = TextureFilterEnum.LinearWithMipmaps
                };
                row.AddChild(icon);
            }
            else
            {
                fallbackOrb = new Panel { CustomMinimumSize = new Vector2(11, 11), SizeFlagsVertical = SizeFlags.ShrinkCenter };
                row.AddChild(fallbackOrb);
            }

            var count = new Label { Text = "0", VerticalAlignment = VerticalAlignment.Center };
            count.AddThemeFontSizeOverride("font_size", 12);
            row.AddChild(count);
            pill.AddChild(row);
            AddChild(pill);
            _slots[color] = new(pill, icon, fallbackOrb, count);
            _previousAmounts[color] = 0;
            ApplySlot(color, 0);
        }

        _built = true;
    }

    private void ApplySlot(ManaColor color, int amount)
    {
        var slot = _slots[color];
        var isActive = amount > 0;
        var palette = ManaVisualPalette.Get(color);

        slot.Pill.AddThemeStyleboxOverride("panel", ManaVisualPalette.CreatePillStyle(color, isActive));
        if (slot.SymbolIcon is not null) slot.SymbolIcon.Modulate = isActive ? Colors.White : new Color(0.75f, 0.78f, 0.84f, 0.42f);
        slot.FallbackOrb?.AddThemeStyleboxOverride("panel", ManaVisualPalette.CreateOrbStyle(color, isActive));
        slot.Count.Text = amount.ToString();
        slot.Count.AddThemeColorOverride("font_color", isActive ? palette.TextColor : new Color(0.55f, 0.60f, 0.68f));
        slot.Pill.TooltipText = $"Maná {palette.DisplayName}: {amount}. Pulsa Z para deshacer la última acción de maná.";

        if (_previousAmounts.TryGetValue(color, out var previous) && amount > previous && IsInsideTree())
            PlayGainPop(slot.Pill);
        _previousAmounts[color] = amount;
    }

    private void PlayGainPop(PanelContainer pill)
    {
        pill.PivotOffset = pill.Size * 0.5f;
        var tween = pill.CreateTween().SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(pill, "scale", new Vector2(1.18f, 1.18f), 0.10f);
        tween.TweenProperty(pill, "scale", Vector2.One, 0.14f);
    }
}
