using GodotClient.Services;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Tests.Services;

public sealed class ContinuousEffectLinkResolverTests
{
    [Fact]
    public void Resolve_WhenHoveringStaticSource_ReturnsAllAffectedBattlefieldPermanents()
    {
        var uprising = BattlefieldCard(10, "Garruk's Uprising");
        var bear = BattlefieldCard(11, "Grizzly Bears") with { AffectedByContinuousEffectIds = [10] };
        var elf = BattlefieldCard(12, "Llanowar Elves") with { AffectedByContinuousEffectIds = [10] };
        var state = BuildState(uprising, bear, elf);

        var links = ContinuousEffectLinkResolver.Resolve(state, uprising);

        Assert.True(links.HasLinks);
        Assert.Equal([11, 12], links.OutgoingTargetIds);
        Assert.Empty(links.IncomingSourceIds);
        Assert.Contains("Efecto continuo sobre: Grizzly Bears, Llanowar Elves",
            ContinuousEffectLinkResolver.BuildInspectorSummary(state, uprising));
    }

    [Fact]
    public void Resolve_WhenHoveringAffectedCreature_ReturnsIncomingSources()
    {
        var uprising = BattlefieldCard(10, "Garruk's Uprising");
        var boots = BattlefieldCard(15, "Swiftfoot Boots") with { AttachedToId = 11 };
        var bear = BattlefieldCard(11, "Grizzly Bears") with { AffectedByContinuousEffectIds = [10, 15] };
        var state = BuildState(uprising, boots, bear);

        var links = ContinuousEffectLinkResolver.Resolve(state, bear);

        Assert.Equal([10, 15], links.IncomingSourceIds);
        Assert.Empty(links.OutgoingTargetIds);
        Assert.Contains("Afectado por: Garruk's Uprising, Swiftfoot Boots",
            ContinuousEffectLinkResolver.BuildInspectorSummary(state, bear));
    }

    [Fact]
    public void Resolve_WhenCardNotOnBattlefield_ReturnsNoLinks()
    {
        var handCard = new CardView
        {
            InstanceId = 20,
            Name = "Garruk's Uprising",
            CurrentZone = Zone.Hand,
            AffectedByContinuousEffectIds = [10]
        };
        var state = BuildState(BattlefieldCard(10, "Asceticism"));

        var links = ContinuousEffectLinkResolver.Resolve(state, handCard);

        Assert.False(links.HasLinks);
    }

    private static CardView BattlefieldCard(int id, string name) => new()
    {
        InstanceId = id,
        Name = name,
        CurrentZone = Zone.Battlefield
    };

    private static PlayerViewState BuildState(params CardView[] battlefield) => new()
    {
        ViewerPlayerId = 0,
        ActivePlayerId = 0,
        PriorityPlayerId = 0,
        Battlefield = battlefield,
        ViewerManaPool = new ManaPoolView(0, 0, 0, 0, 0, 0, 0),
        Players = [new PlayerPublicView { PlayerId = 0, Name = "Local", MaxLandsPerTurn = 1 }]
    };
}
