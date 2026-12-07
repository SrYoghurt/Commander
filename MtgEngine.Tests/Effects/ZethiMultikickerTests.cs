using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;
using static MtgEngine.Tests.Support.FourPlayerMatchHelper;

namespace MtgEngine.Tests.Effects;

public sealed class ZethiMultikickerTests
{
    [Fact]
    public void ZethiCastWithoutMultikicker_ShouldNotExileAnyInstantsFromGraveyard()
    {
        var (engine, state) = CreateMain1();
        var zethi = state.CreateCardInstance(CreateZethiDef(), 0, Zone.Hand);
        var i1 = state.CreateCardInstance(Def("i1", "Opt", ["Instant"]), 0, Zone.Graveyard);
        var i2 = state.CreateCardInstance(Def("i2", "Consider", ["Instant"]), 0, Zone.Graveyard);

        state.GetPlayer(0).ManaPool.Add(ManaColor.White, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Blue, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 1);

        var cast = engine.ExecuteAction(new CastSpellAction(0, zethi.InstanceId));
        Assert.True(cast.IsSuccess, cast.ErrorReason);
        PassRound(engine); // resuelve Zethi -> encola ETB
        PassRound(engine); // resuelve ETB con KickedTimes == 0 -> no abre elección

        Assert.Equal(Zone.Battlefield, zethi.CurrentZone);
        Assert.Equal(0, zethi.KickedTimes);
        Assert.Empty(state.PendingCardChoices);
        Assert.Equal(Zone.Graveyard, i1.CurrentZone);
        Assert.Equal(Zone.Graveyard, i2.CurrentZone);
    }

    [Fact]
    public void ZethiKickedOnce_ShouldCapExileChoiceToOneInstantEvenWithMultipleInGraveyard()
    {
        var (engine, state) = CreateMain1();
        var zethi = state.CreateCardInstance(CreateZethiDef(), 0, Zone.Hand);
        var i1 = state.CreateCardInstance(Def("i1", "Opt", ["Instant"]), 0, Zone.Graveyard).InstanceId;
        var i2 = state.CreateCardInstance(Def("i2", "Consider", ["Instant"]), 0, Zone.Graveyard).InstanceId;
        var i3 = state.CreateCardInstance(Def("i3", "Brainstorm", ["Instant"]), 0, Zone.Graveyard).InstanceId;

        state.GetPlayer(0).ManaPool.Add(ManaColor.White, 2);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Blue, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 1);

        var cast = engine.ExecuteAction(new CastSpellAction(0, zethi.InstanceId, CastOption: CastOptionKind.Kicker, KickerCount: 1));
        Assert.True(cast.IsSuccess, cast.ErrorReason);
        PassRound(engine);
        PassRound(engine);

        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(0, choice.MinSelect);
        Assert.Equal(1, choice.MaxSelect);
        Assert.False(engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [i1, i2])).IsSuccess);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [i1])).IsSuccess);

        Assert.Equal(Zone.Exile, state.GetCard(i1).CurrentZone);
        Assert.Equal(1, state.GetCard(i1).Counters.GetValueOrDefault(CounterType.Kick, 0));
        Assert.Equal(Zone.Graveyard, state.GetCard(i2).CurrentZone);
        Assert.Equal(Zone.Graveyard, state.GetCard(i3).CurrentZone);
    }

    [Fact]
    public void ZethiRemovedBeforeEtbResolves_ShouldStillUseLastKnownKickedTimes()
    {
        var (engine, state) = CreateMain1();
        var zethi = state.CreateCardInstance(CreateZethiDef(), 0, Zone.Hand);
        var i1 = state.CreateCardInstance(Def("i1", "Opt", ["Instant"]), 0, Zone.Graveyard).InstanceId;
        var i2 = state.CreateCardInstance(Def("i2", "Consider", ["Instant"]), 0, Zone.Graveyard).InstanceId;
        var terminate = state.CreateCardInstance(Def("tr", "Terminate", ["Instant"], manaCost: "{B}{R}", mv: 2), 1, Zone.Hand);

        state.GetPlayer(0).ManaPool.Add(ManaColor.White, 3);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Blue, 2);
        state.GetPlayer(1).ManaPool.Add(ManaColor.Black, 1);
        state.GetPlayer(1).ManaPool.Add(ManaColor.Red, 1);

        var cast = engine.ExecuteAction(new CastSpellAction(0, zethi.InstanceId, CastOption: CastOptionKind.Kicker, KickerCount: 2));
        Assert.True(cast.IsSuccess, cast.ErrorReason);
        PassRound(engine); // resuelve Zethi -> encola trigger ETB en la pila

        // J0 pasa prioridad; J1 destruye a Zethi antes de que resuelva el trigger ETB
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        var kill = engine.ExecuteAction(new CastSpellAction(1, terminate.InstanceId, [zethi.InstanceId]));
        Assert.True(kill.IsSuccess, kill.ErrorReason);
        PassRound(engine); // resuelve Terminate -> Zethi muere y resetea KickedTimes
        Assert.Equal(Zone.Graveyard, zethi.CurrentZone);
        Assert.Equal(0, zethi.KickedTimes);

        PassRound(engine); // resuelve trigger ETB usando LKI (TriggerValue == 2)
        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(2, choice.MaxSelect);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [i1, i2])).IsSuccess);
        Assert.Equal(Zone.Exile, state.GetCard(i1).CurrentZone);
        Assert.Equal(Zone.Exile, state.GetCard(i2).CurrentZone);
    }

    [Fact]
    public void ZethiInCommandZone_ShouldProjectMultikickerMetadataAndRespectCommanderTax()
    {
        var (engine, state) = CreateMain1();
        var zethi = state.CreateCardInstance(CreateZethiDef(), 0, Zone.Command, isCommander: true);
        state.GetPlayer(0).CommanderIds.Add(zethi.InstanceId);
        state.GetPlayer(0).IncrementCommanderCastCount(zethi.InstanceId); // +2 Commander Tax -> coste base efectivo {3}{W}{U}
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 3);
        state.GetPlayer(0).ManaPool.Add(ManaColor.White, 2);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Blue, 2); // 3C + 2W + 2U = base {3}{W}{U} + 2x {W/U}

        var view = PlayerViewStateBuilder.Build(state, 0);
        var zethiView = Assert.Single(view.Players[0].CommandZone);

        Assert.True(zethiView.HasKicker);
        Assert.True(zethiView.IsMultikicker);
        Assert.Equal("{W/U}", zethiView.KickerCostText);
        Assert.Equal(2, zethiView.MaxAffordableKicker);

        // Sin maná híbrido sobrante (solo incoloro extra), MaxAffordableKicker debe ser 0
        state.GetPlayer(0).ManaPool.Empty();
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 6);
        state.GetPlayer(0).ManaPool.Add(ManaColor.White, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Blue, 1);
        var noHybridView = PlayerViewStateBuilder.Build(state, 0);
        Assert.Equal(0, Assert.Single(noHybridView.Players[0].CommandZone).MaxAffordableKicker);

        // Con 1W + 1U adicionales sí permite lanzar Zethi con Multikicker x2 desde Command Zone
        state.GetPlayer(0).ManaPool.Add(ManaColor.White, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Blue, 1);
        var cast = engine.ExecuteAction(new CastSpellAction(0, zethi.InstanceId, CastOption: CastOptionKind.Kicker, KickerCount: 2));
        Assert.True(cast.IsSuccess, cast.ErrorReason);
    }

    private static CardDefinition CreateZethiDef() =>
        Def("zethi", "Zethi, Arcane Blademaster", ["Creature"], "3", "3", supertypes: ["Legendary"], manaCost: "{1}{W}{U}", mv: 3) with
        {
            Keywords = ["Multikicker"],
            OracleText = "Multikicker {W/U}\nWhen Zethi, Arcane Blademaster enters, exile up to X target instant cards from your graveyard, where X is the number of times Zethi was kicked. Put a kick counter on each of them."
        };
}
