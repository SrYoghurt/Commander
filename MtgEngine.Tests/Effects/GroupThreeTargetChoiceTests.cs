using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.Networking;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;
using static MtgEngine.Tests.Support.FourPlayerMatchHelper;

namespace MtgEngine.Tests.Effects;

public sealed class GroupThreeTargetChoiceTests
{
    [Fact]
    public void BojukaBog_ShouldLetPlayerChooseTargetPlayerAndProjectViewPrivately()
    {
        var (engine, state) = CreateMain1();
        var bog = state.CreateCardInstance(Def("bog", "Bojuka Bog", ["Land"]), 0, Zone.Hand).InstanceId;
        var p1Gy = state.CreateCardInstance(Def("g1", "Card 1", ["Instant"]), 1, Zone.Graveyard).InstanceId;
        var p2Gy1 = state.CreateCardInstance(Def("g2", "Card 2", ["Instant"]), 2, Zone.Graveyard).InstanceId;
        var p2Gy2 = state.CreateCardInstance(Def("g3", "Card 3", ["Instant"]), 2, Zone.Graveyard).InstanceId;

        Assert.True(engine.ExecuteAction(new PlayLandAction(0, bog)).IsSuccess);
        PassRound(engine);

        var choice = Assert.Single(state.PendingTargetChoices);
        var decidingView = PlayerViewStateBuilder.Build(state, 0);
        var waitingView = PlayerViewStateBuilder.Build(state, 1);
        Assert.NotNull(decidingView.PendingTargetChoice);
        Assert.Null(waitingView.PendingTargetChoice);
        Assert.Equal("J1", waitingView.WaitingForTargetChoicePlayerName);

        // Elegir a P1 aunque P2 tenga más cartas en cementerio
        var action = new ResolveTargetChoiceAction(0, choice.ChoiceId, 1, TargetIsPlayer: true);
        var roundTrip = Assert.IsType<ResolveTargetChoiceAction>(
            MatchJsonSerializer.DeserializeAction(MatchJsonSerializer.SerializeAction(action)));
        Assert.True(engine.ExecuteAction(roundTrip).IsSuccess);

        Assert.Equal(Zone.Exile, state.GetCard(p1Gy).CurrentZone);
        Assert.Equal(Zone.Graveyard, state.GetCard(p2Gy1).CurrentZone);
        Assert.Equal(Zone.Graveyard, state.GetCard(p2Gy2).CurrentZone);
    }

    [Fact]
    public void Valakut_ShouldAllowTargetingCreatureOrDecliningOptionalTrigger()
    {
        var (engine, state) = CreateMain1();
        state.CreateCardInstance(Def("val", "Valakut, the Molten Pinnacle", ["Land"]), 0, Zone.Battlefield);
        for (var i = 0; i < 5; i++)
            state.CreateCardInstance(Def($"m{i}", "Mountain", ["Land"], subtypes: ["Mountain"]), 0, Zone.Battlefield);

        var m6 = state.CreateCardInstance(Def("m6", "Mountain", ["Land"], subtypes: ["Mountain"]), 0, Zone.Hand).InstanceId;
        var m7 = state.CreateCardInstance(Def("m7", "Mountain", ["Land"], subtypes: ["Mountain"]), 0, Zone.Hand).InstanceId;
        var rivalCreature = state.CreateCardInstance(Def("c1", "Centaur", ["Creature"], "3", "3"), 2, Zone.Battlefield).InstanceId;
        state.GetPlayer(0).BonusLandsThisTurn = 2;

        Assert.True(engine.ExecuteAction(new PlayLandAction(0, m6)).IsSuccess);
        PassRound(engine);
        var c1 = Assert.Single(state.PendingTargetChoices);
        Assert.True(c1.IsOptional);
        Assert.Contains(rivalCreature, c1.EligibleCardIds);
        Assert.True(engine.ExecuteAction(new ResolveTargetChoiceAction(0, c1.ChoiceId, rivalCreature, TargetIsPlayer: false)).IsSuccess);
        Assert.Equal(Zone.Graveyard, state.GetCard(rivalCreature).CurrentZone);

        // En la 7ª Mountain, el jugador decide no hacer daño ("you may")
        Assert.True(engine.ExecuteAction(new PlayLandAction(0, m7)).IsSuccess);
        PassRound(engine);
        var c2 = Assert.Single(state.PendingTargetChoices);
        Assert.True(engine.ExecuteAction(new ResolveTargetChoiceAction(0, c2.ChoiceId, null, TargetIsPlayer: true)).IsSuccess);
        Assert.All(state.Players, p => Assert.Equal(40, p.Life));
    }

    [Fact]
    public void Omnath_ShouldRequireValidTarget_RespectHexproof_AndDamageChosenOpponent()
    {
        var (engine, state) = CreateMain1();
        state.CreateCardInstance(Def("omn", "Omnath, Locus of Rage", ["Creature"], "5", "5", subtypes: ["Elemental"]), 0, Zone.Battlefield);
        var elem = state.CreateCardInstance(Def("el", "Elemental", ["Creature"], "5", "5", subtypes: ["Elemental"]), 0, Zone.Battlefield).InstanceId;
        var hexCreature = state.CreateCardInstance(Def("hex", "Troll", ["Creature"], "3", "3", keywords: ["Hexproof"]), 1, Zone.Battlefield).InstanceId;
        var bolt = state.CreateCardInstance(Def("term", "Terminate", ["Instant"], manaCost: "{B}{R}", mv: 2), 0, Zone.Hand).InstanceId;
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Red, 1);

        Assert.True(engine.ExecuteAction(new CastSpellAction(0, bolt, TargetIds: [elem])).IsSuccess);
        PassRound(engine); // Terminate mata al Elemental -> trigger de Omnath
        PassRound(engine); // Resuelve trigger de Omnath -> abre elección obligatoria

        var choice = Assert.Single(state.PendingTargetChoices);
        Assert.False(choice.IsOptional);
        Assert.DoesNotContain(hexCreature, choice.EligibleCardIds);

        var declined = engine.ExecuteAction(new ResolveTargetChoiceAction(0, choice.ChoiceId, null, TargetIsPlayer: true));
        Assert.False(declined.IsSuccess);
        Assert.Equal(ActionErrorCode.InvalidTargetChoice, declined.ErrorCode);

        Assert.True(engine.ExecuteAction(new ResolveTargetChoiceAction(0, choice.ChoiceId, 3, TargetIsPlayer: true)).IsSuccess);
        Assert.Equal(37, state.GetPlayer(3).Life);
        Assert.Equal(40, state.GetPlayer(1).Life);
    }

    [Fact]
    public void MayhemDevil_ShouldLetPlayerPingACreature_SupportUndo_AndClearOnConcede()
    {
        var (engine, state) = CreateMain1();
        state.CreateCardInstance(Def("md", "Mayhem Devil", ["Creature"], "3", "3", subtypes: ["Devil"]), 0, Zone.Battlefield);
        ResourceEffectHandlers.CreateToken(state, 0, "Treasure", 0, 0, [], "Artifact Token — Treasure");
        var treasure = state.Battlefield.First(id => state.GetCard(id).Definition.Name == "Treasure");
        var elf = state.CreateCardInstance(Def("elf", "Llanowar Elves", ["Creature"], "1", "1"), 2, Zone.Battlefield).InstanceId;

        var sacRes = engine.ExecuteAction(new ActivateAbilityAction(0, treasure, 0, ManaChoice: ManaColor.Red));
        Assert.True(sacRes.IsSuccess, sacRes.ErrorReason);
        PassRound(engine); // Resuelve trigger de Mayhem Devil

        var choice = Assert.Single(state.PendingTargetChoices);
        Assert.True(engine.ExecuteAction(new ResolveTargetChoiceAction(0, choice.ChoiceId, elf, TargetIsPlayer: false)).IsSuccess);
        Assert.Equal(Zone.Graveyard, state.GetCard(elf).CurrentZone);

        // Undo restaura la elección pendiente y el elfo vivo
        Assert.True(engine.UndoLastAction());
        Assert.Single(engine.State.PendingTargetChoices);
        Assert.Equal(Zone.Battlefield, engine.State.GetCard(elf).CurrentZone);

        // Conceder limpia elecciones de objetivo pendientes sin dejar softlock
        Assert.True(engine.ExecuteAction(new ConcedeAction(0)).IsSuccess);
        Assert.Empty(engine.State.PendingTargetChoices);
    }
}
