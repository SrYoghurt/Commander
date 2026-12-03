using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Tests.Effects;

public sealed class CardChoiceSpellsTests
{
    [Fact]
    public void LifeFromTheLoam_ShouldLetThePlayerChooseUpToThreeLands()
    {
        var state = CreateBaseState();
        var loamId = state.CreateCardInstance(Def("lfl", "Life from the Loam", "{1}{G}", ["Sorcery"]), 0, Zone.Hand).InstanceId;
        var lands = Enumerable.Range(0, 4)
            .Select(i => state.CreateCardInstance(Def($"land{i}", $"Forest {i}", string.Empty, ["Land"]), 0, Zone.Graveyard).InstanceId)
            .ToArray();
        var bearId = state.CreateCardInstance(Def("bear", "Grizzly Bears", "{1}{G}", ["Creature"]), 0, Zone.Graveyard).InstanceId;
        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        state.Players[0].ManaPool.Add(ManaColor.Green, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, loamId)).IsSuccess);
        PassRound(engine);

        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(4, choice.EligibleCardInstanceIds.Count);
        Assert.DoesNotContain(bearId, choice.EligibleCardInstanceIds);
        Assert.Equal(3, choice.MaxSelect);

        var result = engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [lands[3], lands[1]]));

        Assert.True(result.IsSuccess, result.ErrorReason);
        Assert.Equal(Zone.Hand, state.GetCard(lands[3]).CurrentZone);
        Assert.Equal(Zone.Hand, state.GetCard(lands[1]).CurrentZone);
        Assert.Equal(Zone.Graveyard, state.GetCard(lands[0]).CurrentZone);
        Assert.Equal(Zone.Graveyard, state.GetCard(lands[2]).CurrentZone);
    }

    [Fact]
    public void FranticSearch_ShouldLetThePlayerChooseWhichCardsToDiscard()
    {
        var state = CreateBaseState();
        var searchId = state.CreateCardInstance(Def("fs", "Frantic Search", "{2}{U}", ["Instant"]), 0, Zone.Hand).InstanceId;
        var keepers = Enumerable.Range(0, 3)
            .Select(i => state.CreateCardInstance(Def($"c{i}", $"Bear {i}", "{1}{G}", ["Creature"]), 0, Zone.Hand).InstanceId)
            .ToArray();
        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        state.Players[0].ManaPool.Add(ManaColor.Blue, 3);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, searchId)).IsSuccess);
        PassRound(engine);

        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(2, choice.MinSelect);
        Assert.Equal(2, choice.MaxSelect);
        Assert.Equal(state.Players[0].Hand.Count, choice.EligibleCardInstanceIds.Count);

        var result = engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [keepers[0], keepers[1]]));

        Assert.True(result.IsSuccess, result.ErrorReason);
        Assert.Equal(Zone.Graveyard, state.GetCard(keepers[0]).CurrentZone);
        Assert.Equal(Zone.Graveyard, state.GetCard(keepers[1]).CurrentZone);
        Assert.Equal(Zone.Hand, state.GetCard(keepers[2]).CurrentZone);
    }

    [Fact]
    public void FaithfulMending_ShouldGainLifeAndLetThePlayerChooseTheDiscards()
    {
        var state = CreateBaseState();
        var mendingId = state.CreateCardInstance(Def("fm", "Faithful Mending", "{1}{W}{U}", ["Instant"]), 0, Zone.Hand).InstanceId;
        var cardIds = Enumerable.Range(0, 2)
            .Select(i => state.CreateCardInstance(Def($"c{i}", $"Bear {i}", "{1}{G}", ["Creature"]), 0, Zone.Hand).InstanceId)
            .ToArray();
        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        state.Players[0].ManaPool.Add(ManaColor.White, 1);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);
        var lifeBefore = state.Players[0].Life;
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, mendingId)).IsSuccess);
        PassRound(engine);

        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(lifeBefore + 2, state.Players[0].Life);

        var result = engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, cardIds));

        Assert.True(result.IsSuccess, result.ErrorReason);
        Assert.All(cardIds, id => Assert.Equal(Zone.Graveyard, state.GetCard(id).CurrentZone));
    }

    [Fact]
    public void CorneredByBlackMages_ShouldLetTheTargetOpponentChooseTheSacrificedCreature()
    {
        var state = CreateBaseState();
        var cornered = state.CreateCardInstance(Def("cbm", "Cornered by Black Mages", "{2}{B}", ["Instant"]), 0, Zone.Hand).InstanceId;
        var kept = state.CreateCardInstance(Def("b1", "Bear One", "{1}{G}", ["Creature"]), 1, Zone.Battlefield).InstanceId;
        var sacrificed = state.CreateCardInstance(Def("b2", "Bear Two", "{1}{G}", ["Creature"]), 1, Zone.Battlefield).InstanceId;
        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        state.Players[0].ManaPool.Add(ManaColor.Black, 3);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, cornered, [1])).IsSuccess);
        PassRound(engine);

        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(1, choice.PlayerId);
        Assert.Equal(2, choice.EligibleCardInstanceIds.Count);

        var result = engine.ExecuteAction(new ResolveCardChoiceAction(1, choice.ChoiceId, [sacrificed]));

        Assert.True(result.IsSuccess, result.ErrorReason);
        Assert.Equal(Zone.Graveyard, state.GetCard(sacrificed).CurrentZone);
        Assert.Equal(Zone.Battlefield, state.GetCard(kept).CurrentZone);
        Assert.Contains(state.Battlefield, id => state.GetCard(id).Definition.Name == "Wizard" && state.GetCard(id).ControllerId == 0);
    }

    [Fact]
    public void CorneredByBlackMages_ShouldSacrificeWithoutPromptWhenTheOpponentHasOneCreature()
    {
        var state = CreateBaseState();
        var cornered = state.CreateCardInstance(Def("cbm", "Cornered by Black Mages", "{2}{B}", ["Instant"]), 0, Zone.Hand).InstanceId;
        var onlyCreature = state.CreateCardInstance(Def("b1", "Bear One", "{1}{G}", ["Creature"]), 1, Zone.Battlefield).InstanceId;
        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        state.Players[0].ManaPool.Add(ManaColor.Black, 3);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, cornered, [1])).IsSuccess);
        PassRound(engine);

        Assert.Empty(state.PendingCardChoices);
        Assert.Equal(Zone.Graveyard, state.GetCard(onlyCreature).CurrentZone);
    }

    private static GameState CreateBaseState()
    {
        var players = Enumerable.Range(0, 4).Select(i => new PlayerState(i, $"J{i + 1}")).ToList();
        var state = new GameState(players);
        var filler = Def("filler", "Island", string.Empty, ["Land"]);
        foreach (var p in players)
        {
            for (var i = 0; i < 10; i++)
            {
                state.CreateCardInstance(filler, p.PlayerId, Zone.Library);
            }
        }

        return state;
    }

    private static void AdvanceToMain1(GameEngine engine)
    {
        PassRound(engine);
        PassRound(engine);
    }

    private static void PassRound(GameEngine engine)
    {
        for (var i = 0; i < 4; i++)
        {
            var holderId = engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId;
            var res = engine.ExecuteAction(new PassPriorityAction(holderId));
            Assert.True(res.IsSuccess, res.ErrorReason);
        }
    }

    private static CardDefinition Def(string id, string name, string manaCost, string[] types)
    {
        var isCreature = types.Contains("Creature");
        return new CardDefinition
        {
            OracleId = id,
            ScryfallId = id,
            Name = name,
            ManaCost = manaCost,
            TypeLine = string.Join(" ", types),
            Types = types,
            Subtypes = [],
            Supertypes = [],
            Keywords = [],
            OracleText = string.Empty,
            BasePower = isCreature ? "2" : null,
            BaseToughness = isCreature ? "2" : null
        };
    }
}
