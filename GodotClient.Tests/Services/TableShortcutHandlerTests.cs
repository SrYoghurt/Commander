using Godot;
using GodotClient.Services;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Mana;
using MtgEngine.Core.Views;

namespace GodotClient.Tests.Services;

public sealed class TableShortcutHandlerTests
{
    [Fact]
    public void P27_F6_ShouldToggleAutoPassOn()
    {
        var action = TableShortcutHandler.TryBuildActionForKey(
            Key.F6, pressed: true, echo: false, hasModifiers: false, true, State(), false);

        var toggle = Assert.IsType<ToggleAutoPassTurnAction>(action);
        Assert.Equal(0, toggle.PlayerId);
        Assert.True(toggle.Enabled);
    }

    [Fact]
    public void P27_F6_ShouldToggleAutoPassOffEvenWithoutPriority()
    {
        var state = State() with
        {
            PriorityPlayerId = 1,
            Players = [new PlayerPublicView { PlayerId = 0, Name = "Player One", AutoPassTurn = true }]
        };

        var action = TableShortcutHandler.TryBuildActionForKey(
            Key.F6, pressed: true, echo: false, hasModifiers: false, true, state, false);

        var toggle = Assert.IsType<ToggleAutoPassTurnAction>(action);
        Assert.False(toggle.Enabled);
    }

    [Fact]
    public void P27_F6_ShouldRemainAvailableDuringAnOptionChoice()
    {
        var state = State() with
        {
            PendingOptionChoice = new PendingOptionChoiceView(1, "Test source", "Choose", ["First", "Second"])
        };

        var action = TableShortcutHandler.TryBuildActionForKey(
            Key.F6, pressed: true, echo: false, hasModifiers: false, true, state, false);

        Assert.IsType<ToggleAutoPassTurnAction>(action);
    }

    [Fact]
    public void P27_Space_ShouldNotPassPriorityWhileOptionChoiceIsPending()
    {
        var state = State() with
        {
            PendingOptionChoice = new PendingOptionChoiceView(1, "Test source", "Choose", ["First", "Second"])
        };

        var action = TableShortcutHandler.TryBuildActionForKey(
            Key.Space, pressed: true, echo: false, hasModifiers: false, true, state, false);

        Assert.Null(action);
    }

    private static PlayerViewState State() => new()
    {
        ViewerPlayerId = 0,
        PriorityPlayerId = 0,
        ViewerManaPool = new ManaPoolView(0, 0, 0, 0, 0, 0, 0),
        Players = [new PlayerPublicView { PlayerId = 0, Name = "Player One" }]
    };
}