using System.Linq;
using GodotClient.Services;
using MtgEngine.Core.Actions;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Tests.Services;

public sealed class TableCombatSelectionAttackAllTests
{
    [Fact]
    public void GetEligibleAttackers_FiltersTappedSummoningSicknessDefenderAndNonCreatures()
    {
        var selection = new TableCombatSelection();
        var state = BuildCombatState(
            opponents: [new PlayerPublicView { PlayerId = 1, Name = "Bot 1", Life = 40 }],
            battlefield:
            [
                Creature(1, controllerId: 0),
                Creature(2, controllerId: 0, hasSummoningSickness: true, keywords: ["Haste"]),
                Creature(3, controllerId: 0, isTapped: true),
                Creature(4, controllerId: 0, hasSummoningSickness: true),
                Creature(5, controllerId: 0, keywords: ["Defender"]),
                Creature(6, controllerId: 1),
                new CardView { InstanceId = 7, Name = "Sol Ring", TypeLine = "Artifact", ControllerId = 0, CurrentZone = Zone.Battlefield }
            ]);

        var eligible = selection.GetEligibleAttackers(state);

        Assert.Equal([1, 2], eligible.Select(c => c.InstanceId).ToArray());
    }

    [Fact]
    public void TryBuildAttackAll_WithSingleOpponent_ReturnsImmediateDeclareAttackersAction()
    {
        var selection = new TableCombatSelection();
        var state = BuildCombatState(
            opponents: [new PlayerPublicView { PlayerId = 1, Name = "Bot 1", Life = 40 }],
            battlefield: [Creature(10, 0), Creature(11, 0)]);

        Assert.True(selection.TryBuildAttackAll(state, out var action, out var prompt));
        Assert.Null(prompt);
        var declare = Assert.IsType<DeclareAttackersAction>(action);
        Assert.Equal(2, declare.AttackerToDefenderMap.Count);
        Assert.Equal(1, declare.AttackerToDefenderMap[10]);
        Assert.Equal(1, declare.AttackerToDefenderMap[11]);
    }

    [Fact]
    public void TryBuildAttackAll_WithMultipleOpponents_ReturnsCenteredOpponentPrompt()
    {
        var selection = new TableCombatSelection();
        var state = BuildCombatState(
            opponents:
            [
                new PlayerPublicView { PlayerId = 1, Name = "Bot 1", Life = 35 },
                new PlayerPublicView { PlayerId = 2, Name = "Bot 2", Life = 28 },
                new PlayerPublicView { PlayerId = 3, Name = "Bot 3", Life = 0, HasLost = true }
            ],
            battlefield: [Creature(10, 0), Creature(11, 0)]);

        Assert.True(selection.TryBuildAttackAll(state, out var action, out var prompt));
        Assert.Null(action);
        Assert.NotNull(prompt);
        Assert.Contains("Atacar con todo", prompt!.Title);
        Assert.Equal(2, prompt.Options.Count);

        var chosen = Assert.IsType<DeclareAttackersAction>(prompt.Options[1].Execute());
        Assert.Equal(2, chosen.AttackerToDefenderMap[10]);
        Assert.Equal(2, chosen.AttackerToDefenderMap[11]);
    }

    private static CardView Creature(
        int id,
        int controllerId,
        bool isTapped = false,
        bool hasSummoningSickness = false,
        string[]? keywords = null) => new()
    {
        InstanceId = id,
        Name = $"Creature {id}",
        TypeLine = "Creature — Beast",
        ControllerId = controllerId,
        OwnerId = controllerId,
        CurrentZone = Zone.Battlefield,
        IsTapped = isTapped,
        HasSummoningSickness = hasSummoningSickness,
        Keywords = keywords ?? []
    };

    private static PlayerViewState BuildCombatState(PlayerPublicView[] opponents, CardView[] battlefield) => new()
    {
        ViewerPlayerId = 0,
        ActivePlayerId = 0,
        PriorityPlayerId = 0,
        CurrentPhase = TurnPhase.Combat,
        CurrentStep = TurnStep.DeclareAttackers,
        Battlefield = battlefield,
        ViewerManaPool = new ManaPoolView(0, 0, 0, 0, 0, 0, 0),
        Players = [new PlayerPublicView { PlayerId = 0, Name = "Jugador", Life = 40 }, .. opponents]
    };
}
