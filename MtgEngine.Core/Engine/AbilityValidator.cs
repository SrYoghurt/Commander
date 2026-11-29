using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Validador puro (CQS) de habilidades activadas en mesa.
/// </summary>
public static class AbilityValidator
{
    public static string? Validate(GameState state, PlayerState player, ActivateAbilityAction action)
    {
        if (!state.Cards.TryGetValue(action.PermanentId, out var card)
            || card.CurrentZone != Zone.Battlefield
            || card.ControllerId != player.PlayerId)
        {
            return "Debes controlar el permanente en el campo de batalla.";
        }

        var ability = ActivatedAbilityRegistry.GetAbility(card.Definition, action.AbilityIndex);
        if (ability is null)
        {
            return "El permanente no posee esa habilidad activada.";
        }

        var costError = ValidateCosts(state, player, card, ability);
        if (costError is not null)
        {
            return costError;
        }

        if (ability.DiscardFromHandCount > 0)
        {
            var discardError = ValidateDiscardCostCards(state, player, ability, action.CostCardIds);
            if (discardError is not null) return discardError;
        }

        if (ability.CannotTargetSelf && action.TargetIds?.Contains(card.InstanceId) == true)
        {
            return $"{card.Definition.Name} no puede hacerse objetivo a sí mismo.";
        }

        return SpellTargetValidator.Validate(state, player.PlayerId, ability.TargetKind, ability.Label, action.TargetIds);
    }

    public static string? ValidateHandAbility(GameState state, PlayerState player, ActivateHandAbilityAction action)
    {
        if (!state.Cards.TryGetValue(action.CardInstanceId, out var card)
            || card.CurrentZone != Zone.Hand
            || card.OwnerId != player.PlayerId)
        {
            return "La carta debe estar en tu mano.";
        }

        var ability = HandAbilityRegistry.GetAbility(card.Definition, action.AbilityIndex);
        if (ability is null) return "La carta no posee esa habilidad de mano.";

        var reduction = HandAbilityRegistry.GetGenericCostReduction(state, player.PlayerId, card.Definition);
        if (!string.IsNullOrWhiteSpace(ability.ManaCost)
            && !ManaPaymentSolver.CanPay(player.ManaPool, ManaCostParser.Parse(ability.ManaCost), genericReduction: reduction))
        {
            return "Maná insuficiente para activar la habilidad.";
        }

        var targetError = SpellTargetValidator.Validate(state, player.PlayerId, ability.TargetKind, ability.Label, action.TargetIds);
        if (targetError is not null) return targetError;

        return ability.TargetKind != TargetKind.None && action.TargetIds?.Count > 0
            ? HandAbilityRegistry.ValidateTarget(state, player.PlayerId, card.Definition, action.TargetIds[0])
            : null;
    }

    public static bool CanActivateHandCosts(GameState state, PlayerState player, CardInstance card, ActivatedAbilityDefinition ability)
    {
        if (string.IsNullOrWhiteSpace(ability.ManaCost)) return true;
        var reduction = HandAbilityRegistry.GetGenericCostReduction(state, player.PlayerId, card.Definition);
        return ManaPaymentSolver.CanPay(player.ManaPool, ManaCostParser.Parse(ability.ManaCost), genericReduction: reduction);
    }

    public static bool CanActivateCosts(GameState state, PlayerState player, CardInstance card, ActivatedAbilityDefinition ability) =>
        ValidateCosts(state, player, card, ability) is null;

    public static string? ValidateCosts(
        GameState state,
        PlayerState player,
        CardInstance card,
        ActivatedAbilityDefinition ability)
    {
        if (ability.SorcerySpeedOnly && !ActionValidator.IsSorceryWindow(state, player.PlayerId))
        {
            return "Esta habilidad solo puede activarse a velocidad de conjuro.";
        }

        if (ability.RequiresTap && card.IsTapped)
        {
            return "El permanente ya está girado.";
        }

        if (ability.RequiresTap
            && CardTypeHelper.IsCreature(card.Definition)
            && card.HasSummoningSickness
            && !CardCharacteristicEvaluator.HasKeyword(state, card, "Haste"))
        {
            return "La criatura tiene mareo de invocación.";
        }

        if (ability.LifeCost > 0 && player.Life < ability.LifeCost)
        {
            return "Vida insuficiente para pagar el coste de la habilidad.";
        }

        if (ability.OncePerTurn && card.HasActivatedOncePerTurnAbility)
        {
            return "Esta habilidad solo puede activarse una vez por turno.";
        }

        if (ability.LoyaltyDelta != 0 || CardTypeHelper.HasType(card.Definition, "Planeswalker"))
        {
            var loyaltyError = ValidateLoyalty(card, ability.LoyaltyDelta);
            if (loyaltyError is not null)
            {
                return loyaltyError;
            }
        }

        if (!string.IsNullOrWhiteSpace(ability.ManaCost))
        {
            var cost = ManaCostParser.Parse(ability.ManaCost);
            if (!ManaPaymentSolver.CanPay(player.ManaPool, cost))
            {
                return "Maná insuficiente para activar la habilidad.";
            }
        }

        if (ability.DiscardFromHandCount > 0)
        {
            var available = player.Hand.Count(id => !ability.DiscardLandOnly || CardTypeHelper.IsLand(state.GetCard(id).Definition));
            if (available < ability.DiscardFromHandCount)
                return ability.DiscardLandOnly ? "No tienes tierra en mano para descartar." : "Cartas insuficientes en mano para descartar.";
        }

        return ability.ExtraValidator?.Invoke(state, card);
    }

    private static string? ValidateDiscardCostCards(
        GameState state, PlayerState player, ActivatedAbilityDefinition ability, IReadOnlyList<int>? costCardIds)
    {
        if (costCardIds is null || costCardIds.Count != ability.DiscardFromHandCount || costCardIds.Distinct().Count() != costCardIds.Count)
            return $"Debes elegir exactamente {ability.DiscardFromHandCount} carta(s) de tu mano para descartar.";

        foreach (var id in costCardIds)
        {
            if (!state.Cards.TryGetValue(id, out var c) || c.CurrentZone != Zone.Hand || c.OwnerId != player.PlayerId)
                return "Las cartas descartadas deben pertenecer a tu mano.";
            if (ability.DiscardLandOnly && !CardTypeHelper.IsLand(c.Definition))
                return "Debes descartar una carta de tierra.";
        }

        return null;
    }

    private static string? ValidateLoyalty(CardInstance card, int loyaltyDelta)
    {
        if (card.HasActivatedLoyaltyAbilityThisTurn)
        {
            return "Ya activaste una habilidad de lealtad de este planeswalker este turno.";
        }

        var currentLoyalty = card.Counters.GetValueOrDefault(CounterType.Loyalty, 0);
        return loyaltyDelta < 0 && currentLoyalty < -loyaltyDelta
            ? "Lealtad insuficiente para activar esta habilidad."
            : null;
    }
}
