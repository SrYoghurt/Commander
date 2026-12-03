using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Gestiona elecciones pendientes de objetivo (jugador o criatura) para disparadores como Bojuka Bog,
/// Valakut, Omnath o Mayhem Devil. Si hay un único objetivo obligatorio se aplica sin prompt.
/// </summary>
public static class TargetChoiceManager
{
    public static void Queue(
        GameState state, int chooserId, int sourceInstanceId, string sourceName, string promptText,
        TargetKind targetKind, TargetChoiceEffectKind effectKind, int amount, bool isOptional, List<GameEvent> events)
    {
        var eligiblePlayers = GetEligiblePlayerIds(state, targetKind);
        var eligibleCards = GetEligibleCardIds(state, chooserId, targetKind);
        var totalEligible = eligiblePlayers.Length + eligibleCards.Length;
        if (totalEligible == 0) return;

        var choice = new PendingTargetChoice(
            state.AllocateChoiceId(), chooserId, sourceInstanceId, sourceName, promptText,
            targetKind, effectKind, amount, isOptional, eligiblePlayers, eligibleCards);

        if (!isOptional && totalEligible == 1)
        {
            var isPlayer = eligiblePlayers.Length == 1;
            Apply(state, choice, isPlayer ? eligiblePlayers[0] : eligibleCards[0], isPlayer, events);
            return;
        }

        state.PendingTargetChoices.Add(choice);
    }

    public static string? Validate(GameState state, ResolveTargetChoiceAction action)
    {
        var pending = Find(state, action.ChoiceId, action.PlayerId);
        if (pending is null) return "No existe una elección de objetivo pendiente para este jugador.";

        if (action.TargetId is not int targetId)
            return pending.IsOptional ? null : "Debes elegir un objetivo válido.";

        if (action.TargetIsPlayer)
        {
            var alive = state.Players.Any(p => p.PlayerId == targetId && !p.HasLost);
            return pending.EligiblePlayerIds.Contains(targetId) && alive
                ? null
                : "El jugador objetivo no es válido para esta elección.";
        }

        var onBoard = state.Cards.TryGetValue(targetId, out var card) && card.CurrentZone == Zone.Battlefield;
        return pending.EligibleCardIds.Contains(targetId) && onBoard
            ? null
            : "La criatura objetivo no es válida o ya no está en el campo de batalla.";
    }

    public static void Execute(GameState state, ResolveTargetChoiceAction action, List<GameEvent> events)
    {
        var pending = Find(state, action.ChoiceId, action.PlayerId)
            ?? throw new InvalidOperationException("Elección de objetivo pendiente inexistente.");
        state.PendingTargetChoices.Remove(pending);

        if (action.TargetId is int targetId)
        {
            Apply(state, pending, targetId, action.TargetIsPlayer, events);
        }
    }

    private static PendingTargetChoice? Find(GameState state, int choiceId, int playerId) =>
        state.PendingTargetChoices.FirstOrDefault(c => c.ChoiceId == choiceId && c.PlayerId == playerId);

    private static int[] GetEligiblePlayerIds(GameState state, TargetKind kind) =>
        kind is TargetKind.Player or TargetKind.CreatureOrPlayer
            ? state.Players.Where(p => !p.HasLost).Select(p => p.PlayerId).ToArray()
            : [];

    private static int[] GetEligibleCardIds(GameState state, int chooserId, TargetKind kind)
    {
        if (kind is not (TargetKind.Creature or TargetKind.CreatureOrPlayer)) return [];
        return state.Battlefield
            .Where(id => IsTargetableCreature(state, state.GetCard(id), chooserId))
            .ToArray();
    }

    private static bool IsTargetableCreature(GameState state, CardInstance card, int chooserId) =>
        CardCharacteristicEvaluator.IsCreature(state, card)
        && CardCharacteristicEvaluator.CanBeTargetedBy(state, card, chooserId);

    private static void Apply(GameState state, PendingTargetChoice choice, int targetId, bool isPlayer, List<GameEvent> events)
    {
        if (choice.EffectKind == TargetChoiceEffectKind.ExilePlayerGraveyard && isPlayer)
        {
            ExilePlayerGraveyard(state, targetId, events);
            return;
        }

        if (choice.EffectKind == TargetChoiceEffectKind.DealDamage)
        {
            DealDamage(state, choice.SourceInstanceId, targetId, isPlayer, choice.Amount, events);
        }
    }

    private static void ExilePlayerGraveyard(GameState state, int playerId, List<GameEvent> events)
    {
        var player = state.GetPlayer(playerId);
        foreach (var cardId in player.Graveyard.ToArray())
        {
            state.MoveCardZone(cardId, Zone.Exile);
            events.Add(new ZoneChangedEvent(cardId, Zone.Graveyard, Zone.Exile));
        }
    }

    private static void DealDamage(
        GameState state, int sourceInstanceId, int targetId, bool isPlayer, int baseAmount, List<GameEvent> events)
    {
        if (baseAmount <= 0) return;
        state.Cards.TryGetValue(sourceInstanceId, out var source);

        if (isPlayer)
        {
            var player = state.GetPlayer(targetId);
            if (player.HasLost) return;
            var dmg = source is not null
                ? DamageReplacementCalculator.ComputeModifiedDamage(state, source, player.PlayerId, baseAmount, isCombatDamage: false)
                : baseAmount;
            if (dmg <= 0) return;
            ResourceEffectHandlers.AdjustLife(player, -dmg, events);
            events.Add(new DamageDealtEvent(sourceInstanceId, player.PlayerId, dmg, IsCombatDamage: false, IsCommanderDamage: false));
            return;
        }

        if (!state.Cards.TryGetValue(targetId, out var creature) || creature.CurrentZone != Zone.Battlefield) return;
        var creatureDmg = source is not null
            ? DamageReplacementCalculator.ComputeModifiedDamage(state, source, creature.ControllerId, baseAmount, isCombatDamage: false)
            : baseAmount;
        if (creatureDmg <= 0) return;
        creature.DamageMarked += creatureDmg;
        events.Add(new DamageDealtEvent(sourceInstanceId, creature.InstanceId, creatureDmg, IsCombatDamage: false, IsCommanderDamage: false));
    }
}
