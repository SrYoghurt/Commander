using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: Hechizos y costes adicionales de cierre para Aminatou_control_B3.txt
/// (Abhorrent Oculus, Angel's Grace, Orim's Chant, Pact of Negation, Pull from Eternity, Stifle, Trickbind).
/// </summary>
internal static class AminatouSpellRegistry
{
    public const string PactOfNegationUpkeepKey = "aminatou_pact_of_negation_upkeep";

    public static void Register(Dictionary<string, SpellEffectDefinition> map)
    {
        map["Abhorrent Oculus"] = new(
            TargetKind.None, string.Empty, (_, _, _) => { },
            ExtraCastCheck: (s, p, _) => s.GetPlayer(p).Graveyard.Count >= 6
                ? null : "Abhorrent Oculus requiere exiliar 6 cartas de tu cementerio como coste adicional.",
            AdditionalCost: SpellAdditionalCostKind.ExileSixFromGraveyard);

        map["Angel's Grace"] = new(
            TargetKind.None, string.Empty,
            (s, i, _) => s.GetPlayer(i.ControllerId).CantLoseThisTurn = true);

        map["Orim's Chant"] = new(
            TargetKind.Player, "Elige jugador objetivo que no podrá lanzar hechizos este turno",
            ResolveOrimsChant);

        map["Pact of Negation"] = new(
            TargetKind.SpellOnStack, "Elige hechizo objetivo en la pila para contrarrestar",
            ResolvePactOfNegation);

        map["Pull from Eternity"] = new(
            TargetKind.CardInExile, "Elige carta exiliada boca arriba para poner en el cementerio de su dueño",
            ResolvePullFromEternity);

        map["Stifle"] = new(
            TargetKind.StackItem, "Elige habilidad activada o disparada en la pila",
            ResolveStifle,
            ExtraTargetCheck: ValidateAbilityOnStack);

        map["Trickbind"] = new(
            TargetKind.StackItem, "Elige habilidad activada o disparada en la pila",
            ResolveTrickbind,
            ExtraTargetCheck: ValidateAbilityOnStack);
    }

    public static bool TryResolveOption(
        GameState state, OptionChoiceContinuation continuation, int selectedOptionIndex, List<GameEvent> events)
    {
        if (continuation.Key != PactOfNegationUpkeepKey) return false;
        var player = state.GetPlayer(continuation.ControllerId);
        if (player.HasLost) return true;
        if (selectedOptionIndex == 0 && ManaPaymentSolver.TryPay(player.ManaPool, ManaCostParser.Parse("{3}{U}{U}")))
            return true;

        if (!player.CantLoseThisTurn)
        {
            player.HasLost = true;
            events.Add(new PlayerLostEvent(player.PlayerId, "No pagó {3}{U}{U} de Pact of Negation en su mantenimiento"));
        }
        return true;
    }

    public static void QueuePactOfNegationUpkeep(GameState state, PlayerState activePlayer, List<GameEvent> events)
    {
        while (activePlayer.PendingPactOfNegationTriggers > 0)
        {
            activePlayer.PendingPactOfNegationTriggers--;
            var canPay = ManaPaymentSolver.CanPay(activePlayer.ManaPool, ManaCostParser.Parse("{3}{U}{U}"));
            if (!canPay)
            {
                if (!activePlayer.CantLoseThisTurn)
                {
                    activePlayer.HasLost = true;
                    events.Add(new PlayerLostEvent(activePlayer.PlayerId, "No pagó {3}{U}{U} de Pact of Negation en su mantenimiento"));
                }
                continue;
            }

            OptionChoiceManager.Queue(
                state, activePlayer.PlayerId, "Pact of Negation",
                "¿Pagar {3}{U}{U} por Pact of Negation o perder la partida?",
                ["Pagar {3}{U}{U}", "No pagar (perder la partida)"],
                new OptionChoiceContinuation(PactOfNegationUpkeepKey, activePlayer.PlayerId, []),
                events);
        }
    }

    private static void ResolveOrimsChant(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count > 0 && state.Players.Any(p => p.PlayerId == item.TargetIds[0] && !p.HasLost))
            state.GetPlayer(item.TargetIds[0]).CantCastSpellsThisTurn = true;
        if (item.KickerCount > 0)
            state.CreaturesCantAttackThisTurn = true;
    }

    private static void ResolvePactOfNegation(GameState state, StackItem item, List<GameEvent> events)
    {
        InteractionEffectHandlers.CounterTargetSpell(state, item, 0, events);
        state.GetPlayer(item.ControllerId).PendingPactOfNegationTriggers++;
    }

    private static void ResolvePullFromEternity(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0) return;
        if (!state.Cards.TryGetValue(item.TargetIds[0], out var card) || card.CurrentZone != Zone.Exile) return;
        state.MoveCardZone(card.InstanceId, Zone.Graveyard);
        events.Add(new ZoneChangedEvent(card.InstanceId, Zone.Exile, Zone.Graveyard));
    }

    private static string? ValidateAbilityOnStack(GameState state, int _, int targetStackId)
    {
        var stackItem = state.Stack.FirstOrDefault(s => s.StackItemId == targetStackId);
        if (stackItem is null) return "El objetivo debe estar en la pila.";
        return !stackItem.IsSpell ? null : "Solo puede contrarrestar habilidades activadas o disparadas.";
    }

    private static void ResolveStifle(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0) return;
        var target = state.Stack.FirstOrDefault(s => s.StackItemId == item.TargetIds[0] && !s.IsSpell);
        if (target is null) return;
        state.Stack.Remove(target);
        events.Add(new SpellCounteredEvent(target.StackItemId, item.ControllerId));
    }

    private static void ResolveTrickbind(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0) return;
        var target = state.Stack.FirstOrDefault(s => s.StackItemId == item.TargetIds[0] && !s.IsSpell);
        if (target is null) return;
        state.Stack.Remove(target);
        events.Add(new SpellCounteredEvent(target.StackItemId, item.ControllerId));
        if (state.Cards.TryGetValue(target.SourceInstanceId, out var source) && source.CurrentZone == Zone.Battlefield)
            source.ActivatedAbilitiesBlockedThisTurn = true;
    }
}
