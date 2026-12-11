using MtgEngine.Core.Cards;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace MtgEngine.Tests.Cards;

public sealed class ContinuousEffectLinkCollectorTests
{
    [Fact]
    public void PlayerViewState_ShouldProjectStaticBuffAndAttachmentLinks()
    {
        var state = CreateTwoPlayerState();
        var creature = state.CreateCardInstance(Def("bear", "Grizzly Bears", ["Creature"], ["Bear"], power: "2", toughness: "2"), 0, Zone.Battlefield);
        var enemyCreature = state.CreateCardInstance(Def("ebear", "Runeclaw Bear", ["Creature"], ["Bear"], power: "2", toughness: "2"), 1, Zone.Battlefield);
        var uprising = state.CreateCardInstance(Def("up", "Garruk's Uprising", ["Enchantment"], []), 0, Zone.Battlefield);
        var boots = state.CreateCardInstance(Def("boots", "Swiftfoot Boots", ["Artifact"], ["Equipment"]), 0, Zone.Battlefield);
        boots.AttachedToId = creature.InstanceId;
        creature.Attachments.Add(boots.InstanceId);

        var view = PlayerViewStateBuilder.Build(state, viewerPlayerId: 0);
        var creatureView = Assert.Single(view.Battlefield, c => c.InstanceId == creature.InstanceId);
        var enemyView = Assert.Single(view.Battlefield, c => c.InstanceId == enemyCreature.InstanceId);

        Assert.Contains(uprising.InstanceId, creatureView.AffectedByContinuousEffectIds);
        Assert.Contains(boots.InstanceId, creatureView.AffectedByContinuousEffectIds);
        Assert.DoesNotContain(uprising.InstanceId, enemyView.AffectedByContinuousEffectIds);
        Assert.DoesNotContain(boots.InstanceId, enemyView.AffectedByContinuousEffectIds);
    }

    [Fact]
    public void PlayerViewState_ShouldProjectGlobalLandTypeGrantors()
    {
        var state = CreateTwoPlayerState();
        var urborg = state.CreateCardInstance(
            Def("urborg", "Urborg, Tomb of Yawgmoth", ["Land"], [], "Each land is a Swamp in addition to its other land types."),
            0, Zone.Battlefield);
        var forest = state.CreateCardInstance(Def("forest", "Forest", ["Land"], ["Forest"]), 1, Zone.Battlefield);

        var view = PlayerViewStateBuilder.Build(state, viewerPlayerId: 0);
        var forestView = Assert.Single(view.Battlefield, c => c.InstanceId == forest.InstanceId);
        var urborgView = Assert.Single(view.Battlefield, c => c.InstanceId == urborg.InstanceId);

        Assert.Contains(urborg.InstanceId, forestView.AffectedByContinuousEffectIds);
        Assert.DoesNotContain(urborg.InstanceId, urborgView.AffectedByContinuousEffectIds);
    }

    private static GameState CreateTwoPlayerState() => new([new PlayerState(0, "P0"), new PlayerState(1, "P1")])
    {
        CurrentPhase = TurnPhase.PrecombatMain,
        CurrentStep = TurnStep.Main1,
        ActivePlayerIndex = 0,
        PriorityPlayerIndex = 0
    };

    private static CardDefinition Def(
        string id,
        string name,
        string[] types,
        string[] subtypes,
        string oracleText = "",
        string? power = null,
        string? toughness = null) => new()
    {
        OracleId = id,
        ScryfallId = id,
        Name = name,
        TypeLine = subtypes.Length == 0 ? string.Join(" ", types) : $"{string.Join(" ", types)} — {string.Join(" ", subtypes)}",
        Types = types,
        Subtypes = subtypes,
        OracleText = oracleText,
        BasePower = power,
        BaseToughness = toughness
    };
}
