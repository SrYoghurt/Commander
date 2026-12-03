using MtgEngine.Core.Actions;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Tests.Support;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Engine;

public sealed class LandPlayTests
{
    [Fact]
    public void PlayLandTapAndPhaseChange_ShouldEnforceOneLandPerTurnAndEmptyManaPool()
    {
        var match = StandardMatch.Create();
        var engine = match.Engine;
        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.Main1);

        var forest1 = match.Player0Forests[0];
        var forest2 = match.Player0Forests[1];

        Run(engine, new PlayLandAction(0, forest1));
        Assert.Equal(Zone.Battlefield, engine.State.GetCard(forest1).CurrentZone);
        AssertRejected(engine, new PlayLandAction(0, forest2), ActionErrorCode.LandLimitReached);

        Run(engine, new TapPermanentForManaAction(0, forest1, ManaColor.Green));
        Assert.Equal(1, engine.State.Players[0].ManaPool.Green);
        AssertRejected(engine, new TapPermanentForManaAction(0, forest1, ManaColor.Green), ActionErrorCode.PermanentAlreadyTapped);

        // Cambiar de Main1 a BeginningOfCombat vacía el ManaPool
        AdvanceToStep(engine, TurnStep.BeginningOfCombat);
        Assert.Equal(0, engine.State.Players[0].ManaPool.Total);

        // No se puede jugar tierra en Combat ni una segunda tierra en Main2 tras haber jugado en Main1
        AssertRejected(engine, new PlayLandAction(0, forest2), ActionErrorCode.NotSorceryTiming);
        AdvanceToStep(engine, TurnStep.Main2);
        AssertRejected(engine, new PlayLandAction(0, forest2), ActionErrorCode.LandLimitReached);
    }

    [Fact]
    public void PlayLand_ShouldAllowOneLandInMain2IfNonePlayedInMain1()
    {
        var match = StandardMatch.Create();
        var engine = match.Engine;
        engine.StartMatch();

        AdvanceToStep(engine, TurnStep.Main2);
        Assert.Equal(1, engine.State.TurnNumber);

        Run(engine, new PlayLandAction(0, match.Player0Forests[0]));
        Assert.Equal(Zone.Battlefield, engine.State.GetCard(match.Player0Forests[0]).CurrentZone);
        AssertRejected(engine, new PlayLandAction(0, match.Player0Forests[1]), ActionErrorCode.LandLimitReached);
    }

    [Fact]
    public void PlayLand_ShouldRejectCardsOutsideHandAndNonLands()
    {
        var match = StandardMatch.Create();
        var engine = match.Engine;
        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.Main1);

        AssertRejected(engine, new PlayLandAction(0, match.Player0CreatureId), ActionErrorCode.InvalidLandPlay);
        AssertRejected(engine, new PlayLandAction(0, match.CommanderId), ActionErrorCode.CardNotAvailable);
        AssertRejected(engine, new CastSpellAction(0, match.Player0Forests[0]), ActionErrorCode.NotASpell);
    }
}
