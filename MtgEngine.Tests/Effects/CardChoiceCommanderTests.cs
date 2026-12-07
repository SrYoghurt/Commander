using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Tests.Effects;

public sealed class CardChoiceCommanderTests
{
    [Fact]
    public void Korvold_ShouldLetThePlayerChooseAnotherPermanentAndNeverOfferItself()
    {
        var state = CreateBaseState();
        var korvold = AddKorvold(state);
        var kept = AddPermanent(state, "Sol Ring", ["Artifact"]);
        var sacrificed = AddPermanent(state, "Forest", ["Land"]);
        var engine = StartAtMain1(state);

        TriggerHandlers.ResolveKorvoldSacrificeOther(state, Item(state, korvold), new List<GameEvent>());

        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(2, choice.EligibleCardInstanceIds.Count);
        Assert.DoesNotContain(korvold, choice.EligibleCardInstanceIds);

        var result = engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [sacrificed]));

        Assert.True(result.IsSuccess, result.ErrorReason);
        Assert.Equal(Zone.Graveyard, state.GetCard(sacrificed).CurrentZone);
        Assert.Equal(Zone.Battlefield, state.GetCard(kept).CurrentZone);
        Assert.Equal(Zone.Battlefield, state.GetCard(korvold).CurrentZone);
    }

    [Fact]
    public void Korvold_ShouldSacrificeTheOnlyOtherPermanentWithoutPrompt()
    {
        var state = CreateBaseState();
        var korvold = AddKorvold(state);
        var onlyOther = AddPermanent(state, "Forest", ["Land"]);
        StartAtMain1(state);

        TriggerHandlers.ResolveKorvoldSacrificeOther(state, Item(state, korvold), new List<GameEvent>());

        Assert.Empty(state.PendingCardChoices);
        Assert.Equal(Zone.Graveyard, state.GetCard(onlyOther).CurrentZone);
        Assert.Equal(Zone.Battlefield, state.GetCard(korvold).CurrentZone);
    }

    [Fact]
    public void Korvold_ShouldSacrificeNothingWhenItIsTheOnlyPermanent()
    {
        var state = CreateBaseState();
        var korvold = AddKorvold(state);
        StartAtMain1(state);

        TriggerHandlers.ResolveKorvoldSacrificeOther(state, Item(state, korvold), new List<GameEvent>());

        Assert.Empty(state.PendingCardChoices);
        Assert.Equal(Zone.Battlefield, state.GetCard(korvold).CurrentZone);
    }

    [Fact]
    public void Korvold_ChosenSacrificeShouldStillTriggerHisCounterAndDraw()
    {
        var state = CreateBaseState();
        var korvold = AddKorvold(state);
        AddPermanent(state, "Sol Ring", ["Artifact"]);
        var sacrificed = AddPermanent(state, "Forest", ["Land"]);
        var engine = StartAtMain1(state);
        var handBefore = state.Players[0].Hand.Count;

        TriggerHandlers.ResolveKorvoldSacrificeOther(state, Item(state, korvold), new List<GameEvent>());
        var choice = Assert.Single(state.PendingCardChoices);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [sacrificed])).IsSuccess);
        PassRound(engine);

        Assert.Equal(1, state.GetCard(korvold).Counters.GetValueOrDefault(CounterType.PlusOnePlusOne, 0));
        Assert.Equal(handBefore + 1, state.Players[0].Hand.Count);
    }

    [Fact]
    public void Zethi_ShouldLetThePlayerChooseWhichInstantsToExileAndMarkThemWithKick()
    {
        var state = CreateBaseState();
        var zethi = AddPermanent(state, "Zethi, Arcane Blademaster", ["Creature"]);
        state.GetCard(zethi).KickedTimes = 2;
        var chosen = AddGraveyardCard(state, "Opt", "Instant");
        var left = AddGraveyardCard(state, "Brainstorm", "Instant");
        var sorcery = AddGraveyardCard(state, "Rampant Growth", "Sorcery");
        var engine = StartAtMain1(state);

        TriggerHandlers.ResolveZethiEtb(state, Item(state, zethi), new List<GameEvent>());

        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(2, choice.EligibleCardInstanceIds.Count);
        Assert.DoesNotContain(sorcery, choice.EligibleCardInstanceIds);
        Assert.Equal(0, choice.MinSelect);
        Assert.Equal(2, choice.MaxSelect);

        var result = engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [chosen]));

        Assert.True(result.IsSuccess, result.ErrorReason);
        Assert.Equal(Zone.Exile, state.GetCard(chosen).CurrentZone);
        Assert.Equal(1, state.GetCard(chosen).Counters.GetValueOrDefault(CounterType.Kick, 0));
        Assert.Equal(Zone.Graveyard, state.GetCard(left).CurrentZone);
    }

    [Fact]
    public void Zethi_ShouldAllowExilingNothing()
    {
        var state = CreateBaseState();
        var zethi = AddPermanent(state, "Zethi, Arcane Blademaster", ["Creature"]);
        state.GetCard(zethi).KickedTimes = 1;
        var instant = AddGraveyardCard(state, "Opt", "Instant");
        var engine = StartAtMain1(state);

        TriggerHandlers.ResolveZethiEtb(state, Item(state, zethi), new List<GameEvent>());
        var choice = Assert.Single(state.PendingCardChoices);

        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [])).IsSuccess);
        Assert.Equal(Zone.Graveyard, state.GetCard(instant).CurrentZone);
    }

    [Fact]
    public void Zethi_WithoutMultikicker_ShouldNotExileAnyInstantsOrOpenChoice()
    {
        var state = CreateBaseState();
        var zethi = AddPermanent(state, "Zethi, Arcane Blademaster", ["Creature"]);
        var instant = AddGraveyardCard(state, "Opt", "Instant");
        StartAtMain1(state);

        TriggerHandlers.ResolveZethiEtb(state, Item(state, zethi), new List<GameEvent>());

        Assert.Empty(state.PendingCardChoices);
        Assert.Equal(Zone.Graveyard, state.GetCard(instant).CurrentZone);
    }

    [Fact]
    public void Gitrog_ShouldLetThePlayerSacrificeTheChosenLandAndKeepTheMonster()
    {
        var state = CreateBaseState();
        var gitrog = AddPermanent(state, "The Gitrog Monster", ["Creature"]);
        var keptLand = AddPermanent(state, "Forest", ["Land"]);
        var sacrificedLand = AddPermanent(state, "Swamp", ["Land"]);
        var engine = new GameEngine(state);
        engine.StartMatch();

        // El disparo real de Upkeep se resuelve al pasar prioridad y abre la elección.
        PassRound(engine);
        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(0, choice.MinSelect);
        Assert.Equal(2, choice.EligibleCardInstanceIds.Count);

        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [sacrificedLand])).IsSuccess);

        Assert.Equal(Zone.Graveyard, state.GetCard(sacrificedLand).CurrentZone);
        Assert.Equal(Zone.Battlefield, state.GetCard(keptLand).CurrentZone);
        Assert.Equal(Zone.Battlefield, state.GetCard(gitrog).CurrentZone);
    }

    [Fact]
    public void Gitrog_ShouldBeSacrificedWhenThePlayerChoosesNoLand()
    {
        var state = CreateBaseState();
        var gitrog = AddPermanent(state, "The Gitrog Monster", ["Creature"]);
        var land = AddPermanent(state, "Forest", ["Land"]);
        var engine = new GameEngine(state);
        engine.StartMatch();

        PassRound(engine);
        var choice = Assert.Single(state.PendingCardChoices);

        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [])).IsSuccess);

        Assert.Equal(Zone.Graveyard, state.GetCard(gitrog).CurrentZone);
        Assert.Equal(Zone.Battlefield, state.GetCard(land).CurrentZone);
    }

    [Fact]
    public void Gitrog_ShouldBeSacrificedWithoutPromptWhenThePlayerControlsNoLands()
    {
        var state = CreateBaseState();
        var gitrog = AddPermanent(state, "The Gitrog Monster", ["Creature"]);
        var engine = new GameEngine(state);
        engine.StartMatch();

        PassRound(engine);

        Assert.Empty(state.PendingCardChoices);
        Assert.Equal(Zone.Graveyard, state.GetCard(gitrog).CurrentZone);
    }

    [Fact]
    public void NissaVitalForceMinusThree_ShouldOnlyOfferOwnPermanentCardsAndReturnTheChosenOne()
    {
        var state = CreateBaseState();
        var creature = AddGraveyardCard(state, "Grizzly Bears", "Creature");
        var land = AddGraveyardCard(state, "Forest", "Land");
        var instant = AddGraveyardCard(state, "Opt", "Instant");
        var opponentCreature = state.CreateCardInstance(Def("rival", "Rival Bear", ["Creature"]), 1, Zone.Graveyard).InstanceId;
        var engine = StartAtMain1(state);

        PlaneswalkerAndEquipHandlers.ResolveNissaVitalForceMinusThree(state, Item(state, 0), null, new List<GameEvent>());

        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(2, choice.EligibleCardInstanceIds.Count);
        Assert.DoesNotContain(instant, choice.EligibleCardInstanceIds);
        Assert.DoesNotContain(opponentCreature, choice.EligibleCardInstanceIds);

        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [creature])).IsSuccess);

        Assert.Equal(Zone.Hand, state.GetCard(creature).CurrentZone);
        Assert.Equal(Zone.Graveyard, state.GetCard(land).CurrentZone);
        Assert.Equal(Zone.Graveyard, state.GetCard(instant).CurrentZone);
    }

    [Fact]
    public void NissaVitalForceMinusThree_ShouldReturnTheOnlyPermanentCardWithoutPromptAndIgnoreNonPermanents()
    {
        var state = CreateBaseState();
        var instant = AddGraveyardCard(state, "Opt", "Instant");
        var onlyPermanent = AddGraveyardCard(state, "Sol Ring", "Artifact");
        StartAtMain1(state);

        PlaneswalkerAndEquipHandlers.ResolveNissaVitalForceMinusThree(state, Item(state, 0), null, new List<GameEvent>());

        Assert.Empty(state.PendingCardChoices);
        Assert.Equal(Zone.Hand, state.GetCard(onlyPermanent).CurrentZone);
        Assert.Equal(Zone.Graveyard, state.GetCard(instant).CurrentZone);
    }

    [Fact]
    public void Continuations_ShouldRegisterTheKickAndSacrificeSourceKeys()
    {
        Assert.Contains(CardChoiceContinuations.MarkKickCounters, CardChoiceContinuations.Keys);
        Assert.Contains(CardChoiceContinuations.SacrificeSourceUnlessChosen, CardChoiceContinuations.Keys);
    }

    private static StackItem Item(GameState state, int sourceId) => new()
    {
        StackItemId = state.AllocateStackItemId(),
        SourceInstanceId = sourceId,
        ControllerId = 0,
        DisplayLabel = "Prueba"
    };

    private static int AddKorvold(GameState state) =>
        state.CreateCardInstance(
            Def("korvold", "Korvold, Fae-Cursed King", ["Creature"], ["Legendary"]), 0, Zone.Battlefield).InstanceId;

    private static int AddPermanent(GameState state, string name, string[] types) =>
        state.CreateCardInstance(Def(name.ToLowerInvariant(), name, types), 0, Zone.Battlefield).InstanceId;

    private static int AddGraveyardCard(GameState state, string name, string type) =>
        state.CreateCardInstance(Def(name.ToLowerInvariant(), name, [type]), 0, Zone.Graveyard).InstanceId;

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
        var filler = Def("filler", "Wastes", ["Land"]);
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

    private static CardDefinition Def(string id, string name, string[] types, string[]? supertypes = null)
    {
        var isCreature = types.Contains("Creature");
        return new CardDefinition
        {
            OracleId = id,
            ScryfallId = id,
            Name = name,
            TypeLine = string.Join(" ", (supertypes ?? []).Concat(types)),
            Types = types,
            Subtypes = [],
            Supertypes = supertypes ?? [],
            Keywords = [],
            OracleText = string.Empty,
            BasePower = isCreature ? "4" : null,
            BaseToughness = isCreature ? "4" : null
        };
    }
}
