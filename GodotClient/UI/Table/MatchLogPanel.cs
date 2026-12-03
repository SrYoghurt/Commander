using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Events;

namespace GodotClient.UI.Table;

/// <summary>
/// Panel compacto y minimizable para el registro de eventos y avisos de la partida.
/// </summary>
public partial class MatchLogPanel : PanelContainer
{
    private static readonly Color InfoBadgeColor = new(0.95f, 0.76f, 0.30f);
    private static readonly Color WarningBadgeColor = new(1.0f, 0.55f, 0.25f);

    private Label _unreadLabel = null!;
    private Button _toggleButton = null!;
    private RichTextLabel _logText = null!;
    private bool _isMinimized;
    private int _unreadCount;
    private bool _hasUnreadWarning;

    public override void _Ready()
    {
        _unreadLabel = GetNode<Label>("Margin/VBox/HeaderRow/UnreadLabel");
        _toggleButton = GetNode<Button>("Margin/VBox/HeaderRow/ToggleButton");
        _logText = GetNode<RichTextLabel>("Margin/VBox/LogRichText");
        _toggleButton.Toggled += OnMinimizeToggled;
        RefreshCollapsedUi();
    }

    public override void _ExitTree() => _toggleButton.Toggled -= OnMinimizeToggled;

    public void Clear()
    {
        _logText.Clear();
        ResetUnread();
    }

    public void AppendEvents(IReadOnlyList<GameEvent> events)
    {
        if (events.OfType<RefereeOverrideAppliedEvent>()
            .Any(ro => ro.Description.Contains("reiniciada", StringComparison.OrdinalIgnoreCase)))
        {
            Clear();
        }

        var lines = GameEventBurstLimiter.BuildLogLines(events, GameEventBurstLimiter.FormatEvent);
        foreach (var line in lines)
        {
            _logText.AppendText($"• {line}\n");
        }

        if (_isMinimized && lines.Count > 0)
        {
            _unreadCount += lines.Count;
            RefreshUnreadBadge();
        }
    }

    public void AppendWarning(string text)
    {
        _logText.AppendText($"[color=orange]⚠ {text}[/color]\n");
        if (!_isMinimized) return;

        _unreadCount++;
        _hasUnreadWarning = true;
        RefreshUnreadBadge();
    }

    private void OnMinimizeToggled(bool minimized)
    {
        _isMinimized = minimized;
        if (!minimized) ResetUnread();
        RefreshCollapsedUi();
    }

    private void RefreshCollapsedUi()
    {
        _logText.Visible = !_isMinimized;
        _toggleButton.Text = _isMinimized ? "▸ Expandir" : "▾ Minimizar";
        RefreshUnreadBadge();
    }

    private void ResetUnread()
    {
        _unreadCount = 0;
        _hasUnreadWarning = false;
        RefreshUnreadBadge();
    }

    private void RefreshUnreadBadge()
    {
        _unreadLabel.Visible = _isMinimized && _unreadCount > 0;
        if (!_unreadLabel.Visible) return;

        _unreadLabel.Text = _hasUnreadWarning ? $"⚠ +{_unreadCount}" : $"+{_unreadCount}";
        _unreadLabel.AddThemeColorOverride("font_color", _hasUnreadWarning ? WarningBadgeColor : InfoBadgeColor);
    }
}
