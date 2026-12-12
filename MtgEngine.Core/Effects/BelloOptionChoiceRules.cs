using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Continuaciones de OptionChoice para cartas del mazo Bello (P-21):
/// Muerra, Glorious Sunrise, Kindred Charge y Sylvan Library.
/// </summary>
internal static class BelloOptionChoiceRules
{
    public const string MuerraMana = "bello_muerra_mana";
    public const string GloriousSunrise = "bello_glorious_sunrise";
    public const string KindredCharge = "bello_kindred_charge";
    public const string SylvanLibraryDraw = "bello_sylvan_library_draw";

    public static bool TryResolve(
        GameState state,
        OptionChoiceContinuation continuation,
        IReadOnlyList<string> options,
        int selectedOptionIndex,
        List<GameEvent> events)
    {
        if (continuation.Key == MuerraMana) { ResolveMuerraMana(state, continuation, selectedOptionIndex, events); return true; }
        if (continuation.Key == GloriousSunrise) { ResolveGloriousSunrise(state, continuation, selectedOptionIndex, events); return true; }
        if (continuation.Key == KindredCharge) { ResolveKindredCharge(state, continuation, options, selectedOptionIndex, events); return true; }
        if (continuation.Key == SylvanLibraryDraw) { ResolveSylvanLibraryDraw(state, continuation, selectedOptionIndex, events); return true; }
        return false;
    }

    public static void QueueMuerraManaChoice(GameState state, int controllerId, int remaining, List<GameEvent> events)
    {
        if (remaining <= 0) return;
        OptionChoiceManager.Queue(
            state, controllerId, "Muerra, Trash Tactician",
            $"Muerra: elige {{R}} o {{G}} (restan {remaining} Raccoon(s))",
            ["Añadir {R}", "Añadir {G}"],
            new OptionChoiceContinuation(MuerraMana, controllerId, [remaining]), events);
    }

    private static void ResolveMuerraMana(
        GameState state, OptionChoiceContinuation continuation, int selectedOptionIndex, List<GameEvent> events)
    {
        var color = selectedOptionIndex == 0 ? ManaColor.Red : ManaColor.Green;
        ResourceEffectHandlers.AddMana(state, continuation.ControllerId, color, 1, events);
        var remaining = continuation.Args.Count > 0 ? continuation.Args[0] - 1 : 0;
        if (remaining > 0) QueueMuerraManaChoice(state, continuation.ControllerId, remaining, events);
    }

    private static void ResolveGloriousSunrise(
        GameState state, OptionChoiceContinuation continuation, int selectedOptionIndex, List<GameEvent> events)
    {
        var controllerId = continuation.ControllerId;
        var sourceId = continuation.Args.Count > 0 ? continuation.Args[0] : -1;
        switch (selectedOptionIndex)
        {
            case 0:
                foreach (var id in state.Battlefield)
                {
                    var creature = state.GetCard(id);
                    if (creature.ControllerId != controllerId || !CardCharacteristicEvaluator.IsCreature(state, creature)) continue;
                    creature.UntilEndOfTurnPowerBonus++;
                    creature.UntilEndOfTurnToughnessBonus++;
                    creature.UntilEndOfTurnKeywords.Add("Trample");
                }
                break;
            case 1:
                TargetChoiceManager.Queue(
                    state, controllerId, sourceId, "Glorious Sunrise",
                    "Elige una tierra objetivo que gana \"{T}: Add {G}{G}{G}\" hasta el final del turno",
                    TargetKind.Land, TargetChoiceEffectKind.GrantTripleGreenMana, 0, isOptional: false, events);
                break;
            case 2:
                var hasPowerThree = state.Battlefield.Any(id =>
                {
                    var card = state.GetCard(id);
                    return card.ControllerId == controllerId
                        && CardCharacteristicEvaluator.IsCreature(state, card)
                        && CardCharacteristicEvaluator.GetEffectivePower(state, card) >= 3;
                });
                if (hasPowerThree) ResourceEffectHandlers.DrawCards(state, controllerId, 1, 0, events);
                break;
            case 3:
                ResourceEffectHandlers.AdjustLife(state, state.GetPlayer(controllerId), 3, events);
                break;
        }
    }

    private static void ResolveKindredCharge(
        GameState state, OptionChoiceContinuation continuation, IReadOnlyList<string> options, int selectedOptionIndex, List<GameEvent> events)
    {
        if (selectedOptionIndex < 0 || selectedOptionIndex >= options.Count) return;
        var chosenType = options[selectedOptionIndex];
        var controllerId = continuation.ControllerId;
        var sourceId = continuation.Args.Count > 0 ? continuation.Args[0] : -1;

        var matchingCreatures = state.Battlefield
            .Select(state.GetCard)
            .Where(card => card.ControllerId == controllerId
                && CardCharacteristicEvaluator.IsCreature(state, card)
                && CardCharacteristicEvaluator.GetEffectiveSubtypes(state, card)
                    .Any(sub => sub.Equals(chosenType, StringComparison.OrdinalIgnoreCase)))
            .ToArray();

        var createdTokenIds = new List<int>();
        foreach (var template in matchingCreatures)
        {
            var before = state.Battlefield.ToHashSet();
            ResourceEffectHandlers.CreateTokenCopies(state, controllerId, template, 1, events);
            foreach (var id in state.Battlefield.Where(id => !before.Contains(id)))
            {
                var token = state.GetCard(id);
                token.UntilEndOfTurnKeywords.Add("Haste");
                token.HasSummoningSickness = false;
                createdTokenIds.Add(id);
            }
        }

        if (createdTokenIds.Count > 0 && sourceId > 0)
        {
            state.PendingDelayedEffects.Add(new PendingDelayedEffect(
                "kindred_charge_exile_tokens", sourceId, controllerId, state.TurnNumber, createdTokenIds));
        }
    }

    private static void ResolveSylvanLibraryDraw(
        GameState state, OptionChoiceContinuation continuation, int selectedOptionIndex, List<GameEvent> events)
    {
        if (selectedOptionIndex != 0) return;
        var controllerId = continuation.ControllerId;
        ResourceEffectHandlers.DrawCards(state, controllerId, 2, 0, events);

        var player = state.GetPlayer(controllerId);
        var drawnInHand = player.Hand.Where(id => player.CardsDrawnThisTurnIds.Contains(id)).Distinct().ToArray();
        var mustHandle = Math.Min(2, drawnInHand.Length);
        if (mustHandle <= 0) return;

        var maxPayable = player.LifeTotalCantChangeUntilNextTurn ? 0 : Math.Max(0, player.Life / 4);
        var minReturn = Math.Max(0, mustHandle - maxPayable);
        CardChoiceManager.Queue(
            state, controllerId, "Sylvan Library",
            $"Sylvan Library: elige entre {minReturn} y {mustHandle} carta(s) robadas este turno para devolver al tope (pagarás 4 vidas por cada una de las {mustHandle} que conserves)",
            Zone.Hand, CardChoiceScope.Own,
            new CardChoiceFilter(IncludeCardIds: drawnInHand, OnlyIncludedIds: true),
            CardChoiceOperation.PutOnTopOfLibrary, minReturn, mustHandle, events,
            CardChoiceContinuations.BelloSylvanPayLifeFor(controllerId, mustHandle));
    }
}
