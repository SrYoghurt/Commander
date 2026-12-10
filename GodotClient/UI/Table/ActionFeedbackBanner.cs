using System;
using Godot;

namespace GodotClient.UI.Table;

public partial class ActionFeedbackBanner : Label
{
    private Timer _timer = null!;

    public event Action? Dismissed;

    public override void _Ready()
    {
        _timer = new Timer { OneShot = true, WaitTime = 6 };
        _timer.Timeout += OnTimeout;
        AddChild(_timer);
        Visible = false;
    }

    public override void _ExitTree() => _timer.Timeout -= OnTimeout;

    public void ShowMessage(string message)
    {
        Text = message;
        Visible = true;
        _timer.Start();
    }

    private void OnTimeout()
    {
        Visible = false;
        Dismissed?.Invoke();
    }
}