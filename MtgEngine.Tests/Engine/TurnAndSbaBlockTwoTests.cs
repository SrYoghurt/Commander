using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;
using static MtgEngine.Tests.Support.FourPlayerMatchHelper;

namespace MtgEngine.Tests.Engine;

public sealed class TurnAndSbaBlockTwoTests
{
    [Fact]
    public void StunCounters_ShouldPreventUntapAndRemoveOneStunCounterPerUntapStep()
    {
        var (engine, state) = CreateMain1();
        var baloth = state.CreateCardInstance(Def("bp", "Baloth Prime", ["Creature"], "5", "5"), 0, Zone.Battlefield);
        baloth.IsTapped = true;
        baloth.Counters[CounterType.Stun] = 2;

        // Siguiente turno de J0: quita 1 contador Stun y sigue girado
        AdvanceToNextOwnMain1(engine, 0);
        Assert.True(baloth.IsTapped);
        Assert.Equal(1, baloth.Counters.GetValueOrDefault(CounterType.Stun, 0));

        // Segundo turno propio de J0: quita el último Stun y sigue girado
        AdvanceToNextOwnMain1(engine, 0);
        Assert.True(baloth.IsTapped);
        Assert.Equal(0, baloth.Counters.GetValueOrDefault(CounterType.Stun, 0));

        // Tercer turno propio de J0: ya sin Stun, se endereza normalmente
        AdvanceToNextOwnMain1(engine, 0);
        Assert.False(baloth.IsTapped);
    }

    [Fact]
    public void CounterAnnihilation_ShouldCancelPlusOneAndMinusOneCountersDuringSba()
    {
        var (engine, state) = CreateMain1();
        var bear = state.CreateCardInstance(Def("br", "Grizzly Bears", ["Creature"], "2", "2"), 0, Zone.Battlefield);
        bear.Counters[CounterType.PlusOnePlusOne] = 3;
        bear.Counters[CounterType.MinusOneMinusOne] = 2;

        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);

        Assert.Equal(1, bear.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne, 0));
        Assert.Equal(0, bear.Counters.GetValueOrDefault(CounterType.MinusOneMinusOne, 0));
        Assert.Equal(3, CardCharacteristicEvaluator.GetEffectivePower(state, bear));
    }

    [Fact]
    public void DrawingFromEmptyLibrary_ShouldCausePlayerLossViaSba_UnlessReplacedByAbundance()
    {
        var (engine, state) = CreateMain1();
        state.GetPlayer(0).Library.Clear();
        state.GetPlayer(1).Library.Clear();
        state.CreateCardInstance(Def("ab", "Abundance", ["Enchantment"]), 1, Zone.Battlefield);
        state.GetPlayer(1).AbundancePreference = AbundanceDrawMode.Land;

        var events = new List<GameEvent>();
        ResourceEffectHandlers.DrawSingleCard(state, state.GetPlayer(1), events);
        ResourceEffectHandlers.DrawSingleCard(state, state.GetPlayer(0), events);

        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        Assert.True(state.GetPlayer(0).HasLost);
        Assert.False(state.GetPlayer(1).HasLost);
    }

    [Fact]
    public void LegendRule_ShouldPromptControllerToChooseWhichCopyToKeep()
    {
        var (engine, state) = CreateMain1();
        var first = state.CreateCardInstance(Def("l1", "Korvold, Fae-Cursed King", ["Creature"], "4", "4", supertypes: ["Legendary"]), 0, Zone.Battlefield);
        var second = state.CreateCardInstance(Def("l2", "Korvold, Fae-Cursed King", ["Creature"], "4", "4", supertypes: ["Legendary"]), 0, Zone.Battlefield);

        // SBA detecta duplicados legendarios y encola elección sin sacrificar automáticamente
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(1, choice.MinSelect);
        Assert.Equal(1, choice.MaxSelect);
        Assert.Equal([first.InstanceId, second.InstanceId], choice.EligibleCardInstanceIds.OrderBy(x => x).ToArray());

        // El jugador elige conservar la segunda copia -> la primera va al cementerio (sin disparar sacrificio)
        var res = engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [second.InstanceId]));
        Assert.True(res.IsSuccess, res.ErrorReason);
        Assert.Equal(Zone.Graveyard, first.CurrentZone);
        Assert.Equal(Zone.Battlefield, second.CurrentZone);
        Assert.DoesNotContain(res.Events, e => e is PermanentSacrificedEvent);
    }

    [Fact]
    public void Cleanup_ShouldPromptToDiscardDownToSeven_UnlessPlayerHasNoMaxHandSize()
    {
        var (engine, state) = CreateMain1();
        for (var i = 0; i < 9; i++)
            state.CreateCardInstance(Def($"c{i}", $"Card {i}", ["Instant"]), 0, Zone.Hand);

        var handCount = state.GetPlayer(0).Hand.Count;
        var expectedExcess = handCount - PlayerState.DefaultMaxHandSize;
        Assert.True(expectedExcess >= 2);

        // Avanzar hasta Cleanup del turno 1 de J0 -> se pausa antes de iniciar Turno 2
        Assert.True(engine.ExecuteAction(new EndTurnAction(0)).IsSuccess);
        while (state.PendingCardChoices.Count == 0 && state.TurnNumber == 1)
            Assert.True(engine.ExecuteAction(new PassPriorityAction(state.Players[state.PriorityPlayerIndex].PlayerId)).IsSuccess);

        Assert.Equal(1, state.TurnNumber);
        var cleanupChoice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(expectedExcess, cleanupChoice.MinSelect);
        Assert.Equal(expectedExcess, cleanupChoice.MaxSelect);

        var toDiscard = state.GetPlayer(0).Hand.Take(expectedExcess).ToArray();
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, cleanupChoice.ChoiceId, toDiscard)).IsSuccess);
        Assert.Equal(PlayerState.DefaultMaxHandSize, state.GetPlayer(0).Hand.Count);
        Assert.Equal(2, state.TurnNumber);
        Assert.Equal(1, state.Players[state.ActivePlayerIndex].PlayerId);

        // Con Reliquary Tower en mesa para J1 y 9 cartas en mano, Cleanup NO pide descarte
        state.CreateCardInstance(Def("rt", "Reliquary Tower", ["Land"]), 1, Zone.Battlefield);
        for (var i = 0; i < 9; i++)
            state.CreateCardInstance(Def($"j1c{i}", $"Card {i}", ["Instant"]), 1, Zone.Hand);
        var j1HandBefore = state.GetPlayer(1).Hand.Count;
        AdvanceToNextOwnMain1(engine, 2);
        Assert.Empty(state.PendingCardChoices);
        Assert.Equal(j1HandBefore + 1, state.GetPlayer(1).Hand.Count); // +1 del Draw del turno 2, sin descarte en Cleanup
    }

    private static void AdvanceToNextOwnMain1(GameEngine engine, int targetPlayerId)
    {
        var startTurn = engine.State.TurnNumber;
        for (var i = 0; i < 250; i++)
        {
            if (engine.State.TurnNumber > startTurn
                && engine.State.Players[engine.State.ActivePlayerIndex].PlayerId == targetPlayerId
                && engine.State.CurrentStep == TurnStep.Main1)
            {
                return;
            }

            if (engine.State.PendingCardChoices.Count > 0)
            {
                var c = engine.State.PendingCardChoices[0];
                var picks = c.EligibleCardInstanceIds.Take(c.MinSelect).ToArray();
                Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(c.PlayerId, c.ChoiceId, picks)).IsSuccess);
                continue;
            }

            var holderId = engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId;
            Assert.True(engine.ExecuteAction(new PassPriorityAction(holderId)).IsSuccess);
        }

        Assert.Fail($"No se alcanzó Main1 del jugador {targetPlayerId}.");
    }
}
