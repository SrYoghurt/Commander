using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

internal static class AbilityCostCardValidator
{
    public static string? ValidateSacrificeCostCards(
        GameState state,
        PlayerState player,
        CardInstance sourceCard,
        ActivatedAbilityDefinition ability,
        IReadOnlyList<int>? costCardIds,
        int xValue = 0)
    {
        var requiredCount = ability.SacrificeCountEqualsX ? Math.Max(0, xValue) : ability.SacrificeControlledCount;
        var ids = costCardIds ?? [];
        if (ids.Count != requiredCount || ids.Distinct().Count() != ids.Count)
            return $"Debes elegir exactamente {requiredCount} permanente(s) ({ability.SacrificeControlledType}) para sacrificar.";

        return ids.All(id => state.Cards.TryGetValue(id, out var target)
                && IsSacrificeCandidate(state, target, player.PlayerId, sourceCard.InstanceId, ability))
            ? null
            : $"Uno o más permanentes elegidos no son costes válidos de sacrificio ({ability.SacrificeControlledType}).";
    }

    public static string? ValidateForageCostCards(GameState state, PlayerState player, IReadOnlyList<int>? costCardIds)
    {
        if (costCardIds is null || costCardIds.Distinct().Count() != costCardIds.Count)
            return "Elige sacrificar un Food o exiliar tres cartas de tu cementerio para forrajear.";
        if (costCardIds.Count == 1 && state.Cards.TryGetValue(costCardIds[0], out var food)
            && IsFoodSacrificeCandidate(state, food, player.PlayerId)) return null;
        if (costCardIds.Count == 3 && costCardIds.All(id => state.Cards.TryGetValue(id, out var card)
            && card.CurrentZone == Zone.Graveyard && card.OwnerId == player.PlayerId)) return null;
        return "El coste de Forage es un Food que controles o tres cartas de tu cementerio.";
    }

    public static string? ValidateDiscardCostCards(
        GameState state,
        PlayerState player,
        ActivatedAbilityDefinition ability,
        IReadOnlyList<int>? costCardIds)
    {
        if (costCardIds is null || costCardIds.Count != ability.DiscardFromHandCount
            || costCardIds.Distinct().Count() != costCardIds.Count)
            return $"Debes elegir exactamente {ability.DiscardFromHandCount} carta(s) de tu mano para descartar.";

        foreach (var id in costCardIds)
        {
            if (!state.Cards.TryGetValue(id, out var card) || card.CurrentZone != Zone.Hand || card.OwnerId != player.PlayerId)
                return "Las cartas descartadas deben pertenecer a tu mano.";
            if (ability.DiscardLandOnly && !CardTypeHelper.IsLand(card.Definition))
                return "Debes descartar una carta de tierra.";
        }

        return null;
    }

    public static bool HasForageCostAvailable(GameState state, PlayerState player) =>
        state.Battlefield.Any(id => IsFoodSacrificeCandidate(state, state.GetCard(id), player.PlayerId))
        || player.Graveyard.Count >= 3;

    public static bool IsSacrificeCandidate(GameState state, CardInstance candidate, int controllerId, int sourceId, ActivatedAbilityDefinition ability) =>
        candidate.CurrentZone == Zone.Battlefield
        && candidate.ControllerId == controllerId
        && (!ability.SacrificeCannotBeSelf || candidate.InstanceId != sourceId)
        && (string.Equals(ability.SacrificeControlledType, "Nonland", StringComparison.OrdinalIgnoreCase)
            ? !CardFaceHelper.IsLand(candidate)
            : LayerEvaluator.Evaluate(state, candidate).Types.Any(type => type.Equals(ability.SacrificeControlledType, StringComparison.OrdinalIgnoreCase))
                || CardCharacteristicEvaluator.GetEffectiveSubtypes(state, candidate)
                    .Any(subtype => subtype.Equals(ability.SacrificeControlledType, StringComparison.OrdinalIgnoreCase)));

    public static string? ValidateTapCreatureCostCards(
        GameState state, PlayerState player, IReadOnlyList<int>? costCardIds)
    {
        if (costCardIds is not { Count: 1 })
            return "Debes elegir exactamente 1 criatura enderezada que controles para girar como coste.";
        return state.Cards.TryGetValue(costCardIds[0], out var creature)
            && IsUntappedControlledCreature(state, creature, player.PlayerId)
                ? null
                : "Debes elegir una criatura enderezada que controles para girar como coste.";
    }

    public static bool HasUntappedControlledCreature(GameState state, PlayerState player) =>
        state.Battlefield.Any(id => IsUntappedControlledCreature(state, state.GetCard(id), player.PlayerId));

    public static string? ValidateTapControlledTypeCostCards(
        GameState state, PlayerState player, ActivatedAbilityDefinition ability, IReadOnlyList<int>? costCardIds)
    {
        if (costCardIds is null || costCardIds.Count != ability.TapControlledTypeCount
            || costCardIds.Distinct().Count() != costCardIds.Count)
            return $"Debes elegir exactamente {ability.TapControlledTypeCount} permanente(s) enderezado(s) ({ability.TapControlledTypeCost}) para girar.";
        return costCardIds.All(id => state.Cards.TryGetValue(id, out var card)
                && IsUntappedControlledType(state, card, player.PlayerId, ability.TapControlledTypeCost!))
            ? null
            : $"Uno o más permanentes elegidos no son costes válidos ({ability.TapControlledTypeCost}).";
    }

    public static bool HasUntappedControlledType(GameState state, PlayerState player, string type, int count) =>
        state.Battlefield.Count(id => IsUntappedControlledType(state, state.GetCard(id), player.PlayerId, type)) >= count;

    private static bool IsUntappedControlledCreature(GameState state, CardInstance card, int controllerId) =>
        card.CurrentZone == Zone.Battlefield
        && card.ControllerId == controllerId
        && !card.IsTapped
        && CardCharacteristicEvaluator.IsCreature(state, card);

    private static bool IsUntappedControlledType(GameState state, CardInstance card, int controllerId, string type) =>
        card.CurrentZone == Zone.Battlefield
        && card.ControllerId == controllerId
        && !card.IsTapped
        && (type.Equals("LegendaryCreature", StringComparison.OrdinalIgnoreCase)
            ? CardCharacteristicEvaluator.IsCreature(state, card) && CardTypeHelper.IsLegendary(card.Definition)
            : LayerEvaluator.Evaluate(state, card).Types.Any(candidate => candidate.Equals(type, StringComparison.OrdinalIgnoreCase))
                || CardCharacteristicEvaluator.GetEffectiveSubtypes(state, card)
                    .Any(candidate => candidate.Equals(type, StringComparison.OrdinalIgnoreCase)));

    public static string? ValidateLoyalty(CardInstance card, int loyaltyDelta, int maxActivationsPerTurn = 1)
    {
        var used = Math.Max(card.LoyaltyActivationsThisTurn, card.HasActivatedLoyaltyAbilityThisTurn ? 1 : 0);
        if (used >= maxActivationsPerTurn)
            return "Ya alcanzaste el límite de habilidades de lealtad de este planeswalker este turno.";

        var currentLoyalty = card.Counters.GetValueOrDefault(CounterType.Loyalty, 0);
        return loyaltyDelta < 0 && currentLoyalty < -loyaltyDelta
            ? "Lealtad insuficiente para activar esta habilidad."
            : null;
    }

    public static string? ValidateExileFromOwnGraveyardCostCards(
        GameState state, PlayerState player, string[] allowedTypes, IReadOnlyList<int>? costCardIds, int requiredCount = 1)
    {
        if (costCardIds is null || costCardIds.Count != requiredCount || costCardIds.Distinct().Count() != requiredCount)
            return $"Debes elegir {requiredCount} carta(s) ({string.Join("/", allowedTypes)}) de tu cementerio para exiliar.";
        return costCardIds.All(id => state.Cards.TryGetValue(id, out var card)
            && IsExileFromOwnGraveyardCandidate(card, player.PlayerId, allowedTypes))
                ? null
                : $"Debes elegir carta(s) válida(s) ({string.Join("/", allowedTypes)}) de tu cementerio para exiliar.";
    }

    public static bool HasExileFromOwnGraveyardCandidate(GameState state, PlayerState player, string[] allowedTypes, int requiredCount = 1) =>
        player.Graveyard.Count(id => IsExileFromOwnGraveyardCandidate(state.GetCard(id), player.PlayerId, allowedTypes)) >= requiredCount;

    private static bool IsExileFromOwnGraveyardCandidate(CardInstance card, int ownerId, string[] allowedTypes) =>
        card.CurrentZone == Zone.Graveyard && card.OwnerId == ownerId
        && allowedTypes.Any(type => type.Equals("Any", StringComparison.OrdinalIgnoreCase)
            || CardTypeHelper.HasType(card.Definition, type));

    private static bool IsFoodSacrificeCandidate(GameState state, CardInstance card, int controllerId) =>
        card.CurrentZone == Zone.Battlefield && card.ControllerId == controllerId
        && CardCharacteristicEvaluator.GetEffectiveSubtypes(state, card)
            .Any(subtype => subtype.Equals("Food", StringComparison.OrdinalIgnoreCase));
}