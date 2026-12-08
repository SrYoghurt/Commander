using MtgEngine.Core.Actions;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;
using MtgEngine.Tests.Support;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Effects;

public sealed class AlternativeConditionalCostTests
{
    [Fact]
    public void P25_MindbreakTrap_ShouldRequireThreeOpponentSpellsAndExileTarget()
    {
        var (engine, state) = FourPlayerMatchHelper.CreateMain1();
        var trap = state.CreateCardInstance(FourPlayerMatchHelper.Def("trap", "Mindbreak Trap", ["Instant"], manaCost: "{2}{U}{U}", mv: 4, colors: ["U"]), 0, Zone.Hand);
        var targetCard = state.CreateCardInstance(FourPlayerMatchHelper.Def("target", "Target Spell", ["Instant"], manaCost: "{U}", mv: 1, colors: ["U"]), 3, Zone.Stack);
        var target = new StackItem
        {
            StackItemId = 1001,
            SourceInstanceId = targetCard.InstanceId,
            ControllerId = 3,
            IsSpell = true
        };
        state.Stack.Add(target);
        state.Players[1].SpellsCastThisTurn = 2;
        state.Players[2].SpellsCastThisTurn = 1;
        var action = new CastSpellAction(0, trap.InstanceId, [target.StackItemId], CastOption: CastOptionKind.Alternative);

        AssertRejected(engine, action, ActionErrorCode.CastRestrictionNotMet);

        state.Players[1].SpellsCastThisTurn = 3;
        var events = Run(engine, action);
        Assert.Equal(0, state.Players[0].ManaPool.Total);
        Assert.Equal(Zone.Stack, targetCard.CurrentZone);

        PassUntil(engine, match => trap.CurrentZone == Zone.Graveyard, "resolución de Mindbreak Trap");

        Assert.Equal(Zone.Exile, targetCard.CurrentZone);
        Assert.Contains(events, item => item is SpellPutOnStackEvent put && put.CardInstanceId == trap.InstanceId && put.NoManaSpent);
    }

}