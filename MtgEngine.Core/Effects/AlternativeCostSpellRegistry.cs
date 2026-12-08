using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Cartas de prueba representativas para los patrones reutilizables de costes alternativos (P-25).
/// </summary>
internal static class AlternativeCostSpellRegistry
{
    public static void Register(Dictionary<string, SpellEffectDefinition> map)
    {
        map["Force of Will"] = new(TargetKind.SpellOnStack, "Elige hechizo objetivo", CounterTarget,
            AlternativeCost: new("{1}", LifeCost: 1, CardPaymentKind: SpellAlternativeCostCardPaymentKind.ExileFromHand, RequiredCardColor: "U"));
        map["Force of Negation"] = new(TargetKind.SpellOnStack, "Elige hechizo que no sea de criatura", CounterTargetAndExile,
            ExtraTargetCheck: (s, _, targetId) => SpellCastRules.RequireNoncreatureSpellOnStack(s, targetId),
            AlternativeCost: new("", CardPaymentKind: SpellAlternativeCostCardPaymentKind.ExileFromHand,
                RequiredCardColor: "U", OpponentTurnOnly: true));
        map["Flare of Denial"] = new(TargetKind.SpellOnStack, "Elige hechizo que no sea de criatura", CounterTarget,
            ExtraTargetCheck: (s, _, targetId) => SpellCastRules.RequireNoncreatureSpellOnStack(s, targetId),
            AlternativeCost: new("", CardPaymentKind: SpellAlternativeCostCardPaymentKind.SacrificeCreature, RequiredCardColor: "U"));
        map["Deadly Rollick"] = new(TargetKind.Creature, "Elige criatura de un oponente", (s, i, e) =>
            InteractionEffectHandlers.ExileTarget(s, i, false, false, e),
            ExtraTargetCheck: SpellCastRules.RequireOpponentControl,
            AlternativeCost: new("", RequiresControlledCommander: true));
        map["Snuff Out"] = new(TargetKind.Creature, "Elige criatura no negra de un oponente", (s, i, e) =>
            InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e),
            ExtraTargetCheck: ValidateSnuffOutTarget,
            AlternativeCost: new("", LifeCost: 4, RequiredPermanentSubtype: "Swamp"));
        map["Gut Shot"] = new(TargetKind.CreatureOrPlayer, "Elige criatura o jugador", (s, i, e) =>
            InteractionEffectHandlers.DamageTarget(s, i, 1, e),
            AlternativeCost: new("", LifeCost: 2));
        map["Force of Despair"] = new(TargetKind.None, "Sin objetivos", (s, _, e) =>
            InteractionEffectHandlers.DestroyAllMatching(s,
                card => CardCharacteristicEvaluator.IsCreature(s, card) && card.EnteredBattlefieldTurnNumber == s.TurnNumber, e),
            AlternativeCost: new("", CardPaymentKind: SpellAlternativeCostCardPaymentKind.ExileFromHand,
                RequiredCardColor: "B", OpponentTurnOnly: true));
        map["Gush"] = new(TargetKind.None, "Sin objetivos", (s, i, e) =>
            ResourceEffectHandlers.DrawCards(s, i.ControllerId, 2, 0, e),
            AlternativeCost: new("", CardPaymentKind: SpellAlternativeCostCardPaymentKind.ReturnToHand,
                RequiredCardCount: 2, RequiredCardSubtype: "Island"));
        map["Mindbreak Trap"] = new(TargetKind.SpellOnStack, "Elige hechizo objetivo", ExileTargetSpell,
            ExtraTargetCheck: RequireSpellTarget,
            AlternativeCost: new("", MinimumOpponentSpellsCastThisTurn: 3));
    }

    private static void CounterTarget(GameState state, StackItem item, List<GameEvent> events) =>
        InteractionEffectHandlers.CounterTargetSpell(state, item, 0, events);

    private static void CounterTargetAndExile(GameState state, StackItem item, List<GameEvent> events) =>
        InteractionEffectHandlers.CounterTargetSpell(state, item, 0, events, exileCounteredSpell: true);

    private static void ExileTargetSpell(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0) return;
        var target = state.Stack.FirstOrDefault(stackItem => stackItem.StackItemId == item.TargetIds[0] && stackItem.IsSpell);
        if (target is null) return;
        state.Stack.Remove(target);
        if (!target.IsCopy)
        {
            var destination = target.GetZoneWhenLeavingStack(Zone.Exile);
            state.MoveCardZone(target.SourceInstanceId, destination);
            events.Add(new ZoneChangedEvent(target.SourceInstanceId, Zone.Stack, destination));
        }
    }

    private static string? RequireSpellTarget(GameState state, int _, int targetId) =>
        state.Stack.Any(stackItem => stackItem.StackItemId == targetId && stackItem.IsSpell)
            ? null
            : "El objetivo debe ser un hechizo en la pila.";

    private static string? ValidateSnuffOutTarget(GameState state, int casterId, int targetId)
    {
        var opponentError = SpellCastRules.RequireOpponentControl(state, casterId, targetId);
        if (opponentError is not null) return opponentError;
        return CardTypeHelper.HasColor(state.GetCard(targetId).Definition, "B")
            ? "El objetivo de Snuff Out no puede ser negro."
            : null;
    }
}