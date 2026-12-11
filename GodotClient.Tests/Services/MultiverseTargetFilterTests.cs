using GodotClient.Services;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Tests.Services;

public sealed class MultiverseTargetFilterTests
{
    [Fact]
    public void P21_TableTargetFilter_ShouldSupportMultiversePlaneswalkerTargetKinds()
    {
        var coloredArtifact = View(1, "Colored Relic", "Artifact", controllerId: 1, colors: ["R"], manaValue: 2);
        var colorlessArtifact = View(2, "Sol Ring", "Artifact", controllerId: 1, colors: [], manaValue: 1);
        var cheapOpponentCreature = View(3, "Bear", "Creature — Bear", controllerId: 1, colors: ["G"], manaValue: 2);
        var expensiveOpponentCreature = View(4, "Dragon", "Creature — Dragon", controllerId: 1, colors: ["R"], manaValue: 5);
        var ownExpensiveCreature = View(5, "Own Angel", "Creature — Angel", controllerId: 0, colors: ["W"], manaValue: 4);
        var ownPlaneswalker = View(6, "Jace", "Legendary Planeswalker — Jace", controllerId: 0, colors: ["U"], manaValue: 4);

        Assert.True(TableTargetFilter.IsCardValidTarget(coloredArtifact, TargetKind.ColoredPermanent, 0));
        Assert.False(TableTargetFilter.IsCardValidTarget(colorlessArtifact, TargetKind.ColoredPermanent, 0));

        Assert.True(TableTargetFilter.IsCardValidTarget(expensiveOpponentCreature, TargetKind.OpponentCreatureWithManaValueThreeOrMore, 0));
        Assert.False(TableTargetFilter.IsCardValidTarget(cheapOpponentCreature, TargetKind.OpponentCreatureWithManaValueThreeOrMore, 0));
        Assert.False(TableTargetFilter.IsCardValidTarget(ownExpensiveCreature, TargetKind.OpponentCreatureWithManaValueThreeOrMore, 0));

        Assert.True(TableTargetFilter.IsCardValidTarget(colorlessArtifact, TargetKind.NoncreaturePermanent, 0));
        Assert.False(TableTargetFilter.IsCardValidTarget(expensiveOpponentCreature, TargetKind.NoncreaturePermanent, 0));

        Assert.True(TableTargetFilter.IsCardValidTarget(ownExpensiveCreature, TargetKind.ControlledCreatureOrPlaneswalker, 0));
        Assert.True(TableTargetFilter.IsCardValidTarget(ownPlaneswalker, TargetKind.ControlledCreatureOrPlaneswalker, 0));
        Assert.False(TableTargetFilter.IsCardValidTarget(expensiveOpponentCreature, TargetKind.ControlledCreatureOrPlaneswalker, 0));
        Assert.False(TableTargetFilter.IsCardValidTarget(coloredArtifact, TargetKind.ControlledCreatureOrPlaneswalker, 0));
    }

    [Fact]
    public void P21_PlayerViewStateBuilder_ShouldProjectManaValueIntoCardView()
    {
        var state = new GameState([new PlayerState(0, "J1"), new PlayerState(1, "J2")]);
        var card = state.CreateCardInstance(new CardDefinition
        {
            OracleId = "dragon",
            ScryfallId = "dragon",
            Name = "Shivan Dragon",
            ManaCost = "{4}{R}{R}",
            ManaValue = 6,
            TypeLine = "Creature — Dragon",
            Types = ["Creature"],
            Colors = ["R"],
            BasePower = "5",
            BaseToughness = "5"
        }, 1, Zone.Battlefield);

        var view = PlayerViewStateBuilder.Build(state, viewerPlayerId: 0, undoCount: 0);
        var projected = Assert.Single(view.Battlefield, item => item.InstanceId == card.InstanceId);

        Assert.Equal(6, projected.ManaValue);
        Assert.True(TableTargetFilter.IsCardValidTarget(projected, TargetKind.OpponentCreatureWithManaValueThreeOrMore, 0));
    }

    private static CardView View(int id, string name, string typeLine, int controllerId, string[] colors, decimal manaValue) => new()
    {
        InstanceId = id,
        Name = name,
        TypeLine = typeLine,
        OwnerId = controllerId,
        ControllerId = controllerId,
        CurrentZone = Zone.Battlefield,
        Colors = colors,
        ManaValue = manaValue
    };
}
