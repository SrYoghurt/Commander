using GodotClient.Services;
using MtgEngine.Core.Effects;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Tests.Services;

public sealed class TableTargetFilterTests
{
    [Fact]
    public void P21_OwnedPermanentTargetAcceptsOwnedPermanentsControlledByOpponents()
    {
        var ownedPermanent = new CardView
        {
            InstanceId = 1,
            Name = "Owned Permanent",
            TypeLine = "Artifact",
            OwnerId = 0,
            ControllerId = 1,
            CurrentZone = Zone.Battlefield
        };
        var opponentPermanent = ownedPermanent with { InstanceId = 2, OwnerId = 1, ControllerId = 1 };

        Assert.True(TableTargetFilter.IsCardValidTarget(ownedPermanent, TargetKind.OwnedPermanent, 0));
        Assert.False(TableTargetFilter.IsCardValidTarget(opponentPermanent, TargetKind.OwnedPermanent, 0));
    }
}