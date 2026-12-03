using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Tests.Effects;

public sealed class CardChoiceContinuationTests
{
    [Fact]
    public void TimeWipe_ShouldLetThePlayerChooseTheCreatureBeforeDestroyingEveryCreature()
    {
        var state = CreateBaseState();
        var wipeId = AddSpell(state, "Time Wipe", "{2}{W}{W}{U}", "Sorcery");
        var saved = AddCreature(state, "Bear One", 0);
        var lost = AddCreature(state, "Bear Two", 0);
        var rival = AddCreature(state, "Rival Bear", 1);
        var engine = StartAtMain1(state);

        state.Players[0].ManaPool.Add(ManaColor.White, 2);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, wipeId)).IsSuccess);
        PassRound(engine);

        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(2, choice.EligibleCardInstanceIds.Count);
        Assert.DoesNotContain(rival, choice.EligibleCardInstanceIds);
        Assert.Equal(Zone.Battlefield, state.GetCard(lost).CurrentZone);
        Assert.Equal(Zone.Battlefield, state.GetCard(rival).CurrentZone);

        var result = engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [saved]));

        Assert.True(result.IsSuccess, result.ErrorReason);
        Assert.Equal(Zone.Hand, state.GetCard(saved).CurrentZone);
        Assert.Equal(Zone.Graveyard, state.GetCard(lost).CurrentZone);
        Assert.Equal(Zone.Graveyard, state.GetCard(rival).CurrentZone);
    }

    [Fact]
    public void TimeWipe_ShouldReturnTheOnlyCreatureWithoutPromptAndStillDestroyTheRest()
    {
        var state = CreateBaseState();
        var wipeId = AddSpell(state, "Time Wipe", "{2}{W}{W}{U}", "Sorcery");
        var mine = AddCreature(state, "Bear One", 0);
        var rival = AddCreature(state, "Rival Bear", 1);
        var engine = StartAtMain1(state);

        state.Players[0].ManaPool.Add(ManaColor.White, 2);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, wipeId)).IsSuccess);
        PassRound(engine);

        Assert.Empty(state.PendingCardChoices);
        Assert.Equal(Zone.Hand, state.GetCard(mine).CurrentZone);
        Assert.Equal(Zone.Graveyard, state.GetCard(rival).CurrentZone);
    }

    [Fact]
    public void TimeWipe_ShouldStillDestroyCreaturesWhenThePlayerControlsNone()
    {
        var state = CreateBaseState();
        var wipeId = AddSpell(state, "Time Wipe", "{2}{W}{W}{U}", "Sorcery");
        var rival = AddCreature(state, "Rival Bear", 1);
        var engine = StartAtMain1(state);

        state.Players[0].ManaPool.Add(ManaColor.White, 2);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, wipeId)).IsSuccess);
        PassRound(engine);

        Assert.Empty(state.PendingCardChoices);
        Assert.Equal(Zone.Graveyard, state.GetCard(rival).CurrentZone);
    }

    [Fact]
    public void RoilingRegrowth_ShouldLetThePlayerSacrificeALandAndThenSearchForBasicLands()
    {
        var state = CreateBaseState();
        var spellId = AddSpell(state, "Roiling Regrowth", "{2}{G}", "Instant");
        var lands = AddForests(state, 3, Zone.Battlefield);
        AddLibraryForests(state, 3);
        var engine = StartAtMain1(state);

        state.Players[0].ManaPool.Add(ManaColor.Green, 3);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, spellId)).IsSuccess);
        PassRound(engine);

        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(3, choice.EligibleCardInstanceIds.Count);
        Assert.Equal(1, choice.MinSelect);
        Assert.Equal(1, choice.MaxSelect);
        Assert.Empty(state.PendingLibrarySearches);

        var sacrifice = engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [lands[1]]));

        Assert.True(sacrifice.IsSuccess, sacrifice.ErrorReason);
        Assert.Equal(Zone.Graveyard, state.GetCard(lands[1]).CurrentZone);
        var search = Assert.Single(state.PendingLibrarySearches);
        Assert.Equal(0, search.PlayerId);
        Assert.Equal("Roiling Regrowth", search.SourceName);

        var picked = search.EligibleCardInstanceIds.Take(2).ToArray();
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, search.SearchId, picked)).IsSuccess);
        Assert.All(picked, id =>
        {
            Assert.Equal(Zone.Battlefield, state.GetCard(id).CurrentZone);
            Assert.True(state.GetCard(id).IsTapped);
        });
    }

    [Fact]
    public void RoilingRegrowth_ShouldStillSearchWhenThePlayerControlsNoLands()
    {
        var state = CreateBaseState();
        var spellId = AddSpell(state, "Roiling Regrowth", "{2}{G}", "Instant");
        AddLibraryForests(state, 3);
        var engine = StartAtMain1(state);

        state.Players[0].ManaPool.Add(ManaColor.Green, 3);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, spellId)).IsSuccess);
        PassRound(engine);

        Assert.Empty(state.PendingCardChoices);
        Assert.Single(state.PendingLibrarySearches);
    }

    [Fact]
    public void PlanarEngineering_ShouldLetThePlayerChooseTwoLandsAndThenSearch()
    {
        var state = CreateBaseState();
        var spellId = AddSpell(state, "Planar Engineering", "{3}{G}", "Sorcery");
        var lands = AddForests(state, 3, Zone.Battlefield);
        AddLibraryForests(state, 4);
        var engine = StartAtMain1(state);

        state.Players[0].ManaPool.Add(ManaColor.Green, 4);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, spellId)).IsSuccess);
        PassRound(engine);

        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(3, choice.EligibleCardInstanceIds.Count);
        Assert.Equal(2, choice.MinSelect);
        Assert.Equal(2, choice.MaxSelect);

        var sacrifice = engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [lands[0], lands[2]]));

        Assert.True(sacrifice.IsSuccess, sacrifice.ErrorReason);
        Assert.Equal(Zone.Graveyard, state.GetCard(lands[0]).CurrentZone);
        Assert.Equal(Zone.Graveyard, state.GetCard(lands[2]).CurrentZone);
        Assert.Equal(Zone.Battlefield, state.GetCard(lands[1]).CurrentZone);
        var search = Assert.Single(state.PendingLibrarySearches);
        Assert.Equal("Planar Engineering", search.SourceName);
    }

    [Fact]
    public void PlanarEngineering_ShouldSacrificeTheOnlyLandWithoutPromptAndStillSearch()
    {
        var state = CreateBaseState();
        var spellId = AddSpell(state, "Planar Engineering", "{3}{G}", "Sorcery");
        var lands = AddForests(state, 1, Zone.Battlefield);
        AddLibraryForests(state, 4);
        var engine = StartAtMain1(state);

        state.Players[0].ManaPool.Add(ManaColor.Green, 4);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, spellId)).IsSuccess);
        PassRound(engine);

        Assert.Empty(state.PendingCardChoices);
        Assert.Equal(Zone.Graveyard, state.GetCard(lands[0]).CurrentZone);
        Assert.Single(state.PendingLibrarySearches);
    }

    [Fact]
    public void Undo_ShouldRestoreThePendingChoiceTogetherWithItsContinuation()
    {
        var state = CreateBaseState();
        var wipeId = AddSpell(state, "Time Wipe", "{2}{W}{W}{U}", "Sorcery");
        var first = AddCreature(state, "Bear One", 0);
        AddCreature(state, "Bear Two", 0);
        var rival = AddCreature(state, "Rival Bear", 1);
        var engine = StartAtMain1(state);

        state.Players[0].ManaPool.Add(ManaColor.White, 2);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, wipeId)).IsSuccess);
        PassRound(engine);
        var choice = Assert.Single(state.PendingCardChoices);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [first])).IsSuccess);
        Assert.Equal(Zone.Graveyard, state.GetCard(rival).CurrentZone);

        Assert.True(engine.UndoLastAction());

        var restored = Assert.Single(engine.State.PendingCardChoices);
        Assert.Equal(CardChoiceContinuations.DestroyAllCreatures, restored.Then!.Key);
        Assert.Equal(Zone.Battlefield, engine.State.GetCard(rival).CurrentZone);
    }

    [Fact]
    public void Continuations_ShouldExposeTheRegisteredKeysAndRejectUnknownOnes()
    {
        Assert.Contains(CardChoiceContinuations.DestroyAllCreatures, CardChoiceContinuations.Keys);
        Assert.Contains(CardChoiceContinuations.RampLandSearch, CardChoiceContinuations.Keys);

        var state = CreateBaseState();
        var unknown = new CardChoiceContinuation("clave_inexistente", 0, []);

        Assert.Throws<InvalidOperationException>(
            () => CardChoiceContinuations.Run(unknown, state, "Prueba", [], new List<GameEvent>()));
    }

    private static int AddSpell(GameState state, string name, string manaCost, string type) =>
        state.CreateCardInstance(Def(name.ToLowerInvariant(), name, manaCost, [type], [], null), 0, Zone.Hand).InstanceId;

    private static int AddCreature(GameState state, string name, int ownerId) =>
        state.CreateCardInstance(Def(name.ToLowerInvariant(), name, "{1}{G}", ["Creature"], ["Bear"], "2"), ownerId, Zone.Battlefield).InstanceId;

    private static int[] AddForests(GameState state, int count, Zone zone) =>
        Enumerable.Range(0, count).Select(i => state.CreateCardInstance(Forest(i), 0, zone).InstanceId).ToArray();

    private static void AddLibraryForests(GameState state, int count)
    {
        AddForests(state, count, Zone.Library);
        state.CreateCardInstance(Def("top", "Wastes", string.Empty, ["Land"], [], null), 0, Zone.Library); // se roba en el Draw del turno 1
    }

    private static CardDefinition Forest(int index) =>
        Def($"forest{index}", "Forest", string.Empty, ["Land"], ["Forest"], null, ["Basic"]);

    private static GameEngine StartAtMain1(GameState state)
    {
        var engine = new GameEngine(state);
        engine.StartMatch();
        PassRound(engine);
        PassRound(engine);
        return engine;
    }

    private static GameState CreateBaseState()
    {
        var players = Enumerable.Range(0, 4).Select(i => new PlayerState(i, $"J{i + 1}")).ToList();
        var state = new GameState(players);
        var filler = Def("filler", "Wastes", string.Empty, ["Land"], [], null);
        foreach (var p in players)
        {
            for (var i = 0; i < 10; i++)
            {
                state.CreateCardInstance(filler, p.PlayerId, Zone.Library);
            }
        }

        return state;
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

    private static CardDefinition Def(
        string id, string name, string manaCost, string[] types, string[] subtypes, string? toughness,
        string[]? supertypes = null) => new()
    {
        OracleId = id,
        ScryfallId = id,
        Name = name,
        ManaCost = manaCost,
        TypeLine = string.Join(" ", (supertypes ?? []).Concat(types)),
        Types = types,
        Subtypes = subtypes,
        Supertypes = supertypes ?? [],
        Keywords = [],
        OracleText = string.Empty,
        BasePower = toughness,
        BaseToughness = toughness
    };
}
