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

        var ability = ActivatedAbilityRegistry.GetAbility(state, card, action.AbilityIndex);
        if (ability is null)
        {
            return "El permanente no posee esa habilidad activada.";
        }

        if (StaticPermissionRules.GetActivatedAbilityBlockReason(state, player.PlayerId, card) is { } blockReason)
        {
            return blockReason;
        }

        if (!ability.IsManaAbility && YgraCompletionSpellRegistry.StackHasSplitSecond(state))
        {
            return "No puedes activar habilidades que no sean de maná mientras haya un hechizo con Split Second en la pila.";
        }

        if (ability.ResolveManaChoices is not null)
        {
            var requiredChoices = Math.Max(0, ability.ManaChoiceCount?.Invoke(state, card) ?? 0);
            if (action.ManaChoices is null || action.ManaChoices.Count != requiredChoices)
                return $"Debes elegir exactamente {requiredChoices} colores de maná.";
            if (action.ManaChoices.Any(color => !Enum.IsDefined(color) || color == ManaColor.Colorless))
                return "El maná de esta habilidad debe ser de uno de los cinco colores.";
            if (CardFaceHelper.GetName(card).Equals("Interplanar Beacon", StringComparison.OrdinalIgnoreCase)
                && action.ManaChoices.Distinct().Count() != requiredChoices)
                return "Interplanar Beacon requiere dos colores distintos.";
        }

        var costError = ValidateCosts(state, player, card, ability, action.XValue);
        if (costError is not null)
        {
            return costError;
        }

        if (ability.ForageCost)
        {
            var forageError = AbilityCostCardValidator.ValidateForageCostCards(state, player, action.CostCardIds);
            if (forageError is not null) return forageError;
        }
        else if (ability.DiscardFromHandCount > 0)
        {
            var discardError = AbilityCostCardValidator.ValidateDiscardCostCards(state, player, ability, action.CostCardIds);
            if (discardError is not null) return discardError;
        }

        if (!ability.ForageCost && !string.IsNullOrWhiteSpace(ability.SacrificeControlledType))
        {
            var sacError = AbilityCostCardValidator.ValidateSacrificeCostCards(state, player, card, ability, action.CostCardIds, action.XValue);
            if (sacError is not null) return sacError;
        }

        if (ability.TapControlledCreatureCost)
        {
            var tapError = AbilityCostCardValidator.ValidateTapCreatureCostCards(state, player, action.CostCardIds);
            if (tapError is not null) return tapError;
        }

        if (ability.TapControlledTypeCost is not null)
        {
            var tapError = AbilityCostCardValidator.ValidateTapControlledTypeCostCards(state, player, ability, action.CostCardIds);
            if (tapError is not null) return tapError;
        }

        if (ability.ExileFromOwnGraveyardTypes is { Length: > 0 } exileGyTypes)
        {
            var exileError = AbilityCostCardValidator.ValidateExileFromOwnGraveyardCostCards(
                state, player, exileGyTypes, action.CostCardIds, ability.ExileFromOwnGraveyardCount);
            if (exileError is not null) return exileError;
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
        ActivatedAbilityDefinition ability,
        int xValue = 0)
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
            && CardFaceHelper.IsCreature(card)
            && card.HasSummoningSickness
            && !CardCharacteristicEvaluator.HasKeyword(state, card, "Haste"))
        {
            return "La criatura tiene mareo de invocación.";
        }

        if (ability.LifeCost > 0 && (player.Life < ability.LifeCost || player.LifeTotalCantChangeUntilNextTurn))
        {
            return "Vida insuficiente para pagar el coste de la habilidad.";
        }

        if (ability.CounterCostType is { } counterType
            && card.Counters.GetValueOrDefault(counterType) < ability.CounterCostAmount)
        {
            return "No hay suficientes contadores para pagar el coste de la habilidad.";
        }

        if (ability.OncePerTurn && card.HasActivatedOncePerTurnAbility)
        {
            return "Esta habilidad solo puede activarse una vez por turno.";
        }

        if (ability.LoyaltyDelta != 0 || ability.IsVariableLoyaltyX || CardFaceHelper.IsPlaneswalker(card))
        {
            var effectiveDelta = ability.IsVariableLoyaltyX ? -xValue : ability.LoyaltyDelta;
            var maxActivations = MultiverseCompletionPermanentRules.GetMaxLoyaltyActivationsPerTurn(state, player.PlayerId);
            var loyaltyError = xValue < 0
                ? "Valor de X inválido para esta habilidad."
                : AbilityCostCardValidator.ValidateLoyalty(card, effectiveDelta, maxActivations);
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

        if (!string.IsNullOrWhiteSpace(ability.SacrificeControlledType)
            && state.Battlefield.Count(id => AbilityCostCardValidator.IsSacrificeCandidate(
                state, state.GetCard(id), player.PlayerId, card.InstanceId, ability)) < ability.SacrificeControlledCount)
        {
            return $"Debes controlar {ability.SacrificeControlledCount} permanente(s) ({ability.SacrificeControlledType}) para sacrificar.";
        }

        if (ability.ForageCost && !AbilityCostCardValidator.HasForageCostAvailable(state, player))
            return "Para forrajear necesitas un Food que controles o al menos tres cartas en tu cementerio.";

        if (ability.TapControlledCreatureCost && !AbilityCostCardValidator.HasUntappedControlledCreature(state, player))
            return "Debes controlar una criatura enderezada para pagar el coste.";

        if (ability.TapControlledTypeCost is not null
            && !AbilityCostCardValidator.HasUntappedControlledType(state, player, ability.TapControlledTypeCost, ability.TapControlledTypeCount))
            return $"Debes controlar {ability.TapControlledTypeCount} permanente(s) enderezado(s) ({ability.TapControlledTypeCost}) para pagar el coste.";

        if (ability.ExileFromOwnGraveyardTypes is { Length: > 0 } exileTypes
            && !AbilityCostCardValidator.HasExileFromOwnGraveyardCandidate(state, player, exileTypes, ability.ExileFromOwnGraveyardCount))
            return $"Debes tener {ability.ExileFromOwnGraveyardCount} carta(s) ({string.Join("/", exileTypes)}) en tu cementerio para exiliar.";

        return ability.ExtraValidator?.Invoke(state, card);
    }

}
