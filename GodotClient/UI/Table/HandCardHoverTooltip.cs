using System.Threading.Tasks;
using Godot;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

public partial class HandCardHoverTooltip : PanelContainer
{
    private const float TooltipWidth = 300f;
    private const float TooltipGap = 8f;
    private const float ViewportMargin = 8f;
    private const double HideDelaySeconds = 0.18;

    private readonly Label _label = new();
    private int? _cardInstanceId;
    private int _hideRequest;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;
        CustomMinimumSize = new Vector2(TooltipWidth, 0);

        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.035f, 0.045f, 0.065f, 0.98f),
            BorderWidthLeft = 2,
            BorderWidthTop = 2,
            BorderWidthRight = 2,
            BorderWidthBottom = 2,
            BorderColor = new Color(0.72f, 0.75f, 0.79f, 0.98f),
            CornerRadiusTopLeft = 5,
            CornerRadiusTopRight = 5,
            CornerRadiusBottomLeft = 5,
            CornerRadiusBottomRight = 5,
            ContentMarginLeft = 2,
            ContentMarginTop = 2,
            ContentMarginRight = 2,
            ContentMarginBottom = 2
        };
        AddThemeStyleboxOverride("panel", style);

        var margin = new MarginContainer();
        foreach (var side in new[] { "left", "top", "right", "bottom" })
            margin.AddThemeConstantOverride($"margin_{side}", 8);

        _label.CustomMinimumSize = new Vector2(TooltipWidth - 28, 0);
        _label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _label.MouseFilter = MouseFilterEnum.Ignore;
        _label.AddThemeColorOverride("font_color", new Color(0.94f, 0.96f, 1.0f));
        _label.AddThemeFontSizeOverride("font_size", 13);
        margin.AddChild(_label);
        AddChild(margin);

        MouseEntered += OnMouseEntered;
        MouseExited += ScheduleHide;
    }

    public override void _ExitTree()
    {
        MouseEntered -= OnMouseEntered;
        MouseExited -= ScheduleHide;
    }

    public void ShowFor(CardView card, CardTileView tile, Control coordinateRoot)
    {
        if (!Services.GameSettingsService.Current.ShowCardTooltips)
        {
            Visible = false;
            return;
        }
        _hideRequest++;
        _cardInstanceId = card.InstanceId;
        _label.Text = $"{card.Name} {card.ManaCost}\n{card.TypeLine}\n{card.OracleText}";
        Visible = true;
        ResetSize();
        Size = new Vector2(TooltipWidth, Mathf.Max(GetCombinedMinimumSize().Y, 48f));

        var rootTransform = coordinateRoot.GetGlobalTransformWithCanvas().AffineInverse();
        var anchor = rootTransform * tile.GetGlobalTransformWithCanvas().Origin;
        var maxX = Mathf.Max(ViewportMargin, coordinateRoot.Size.X - Size.X - ViewportMargin);
        var x = Mathf.Clamp(anchor.X + tile.Size.X / 2f - Size.X / 2f, ViewportMargin, maxX);
        var y = Mathf.Max(ViewportMargin, anchor.Y - Size.Y - TooltipGap);
        Position = new Vector2(x, y);
    }

    public void HideFor(int cardInstanceId)
    {
        if (_cardInstanceId == cardInstanceId) ScheduleHide();
    }

    public void Dismiss()
    {
        _hideRequest++;
        Visible = false;
        _cardInstanceId = null;
    }

    private void OnMouseEntered() => _hideRequest++;

    private void ScheduleHide()
    {
        var request = ++_hideRequest;
        if (IsInsideTree()) _ = HideAfterDelay(request);
    }

    private async Task HideAfterDelay(int request)
    {
        await ToSignal(GetTree().CreateTimer(HideDelaySeconds), SceneTreeTimer.SignalName.Timeout);
        if (!GodotObject.IsInstanceValid(this) || !IsInsideTree() || request != _hideRequest || GetGlobalRect().HasPoint(GetGlobalMousePosition())) return;
        Dismiss();
    }
}