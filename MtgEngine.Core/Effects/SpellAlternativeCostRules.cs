using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Validaciones puras para pagos alternativos declarados en SpellEffectDefinition.
/// </summary>
public static class SpellAlternativeCostRules
{
    public static string? ValidateOption(GameState state, PlayerState player, CardInstance spell)
    {
        var cost = SpellEffectRegistry.GetDefinition(spell.Definition.Name)?.AlternativeCost;
        if (cost is null) return $"{spell.Definition.Name} no tiene un coste alternativo registrado.";
        if (cost.OpponentTurnOnly && state.Players[state.ActivePlayerIndex].PlayerId == player.PlayerId)
            return "Este coste alternativo solo puede pagarse durante el turno de un oponente.";
        if (cost.RequiresControlledCommander && !state.Battlefield.Any(id =>
                state.GetCard(id).ControllerId == player.PlayerId && state.GetCard(id).IsCommander))
            return "Debes controlar un comandante para pagar este coste alternativo.";
        if (cost.RequiredPermanentSubtype is { } subtype && !ControlsSubtype(state, player.PlayerId, subtype))
            return $"Debes controlar un permanente con el subtipo {subtype} para pagar este coste alternativo.";
        if (cost.MinimumOpponentSpellsCastThisTurn > 0
            && !state.Players.Any(opponent => opponent.PlayerId != player.PlayerId
                && opponent.SpellsCastThisTurn >= cost.MinimumOpponentSpellsCastThisTurn))
            return $"Un oponente debe haber lanzado al menos {cost.MinimumOpponentSpellsCastThisTurn} hechizos este turno.";
        if (cost.MinimumCreaturesOnBattlefield > 0
            && state.Battlefield.Count(id => CardCharacteristicEvaluator.IsCreature(state, state.GetCard(id))) < cost.MinimumCreaturesOnBattlefield)
            return $"Deben existir al menos {cost.MinimumCreaturesOnBattlefield} criaturas en el campo para pagar este coste alternativo.";
        return null;
    }

    public static string? ValidateCardSelection(
        GameState state, int casterId, CardInstance spell, CastSpellAction action)
    {
        var cost = SpellEffectRegistry.GetDefinition(spell.Definition.Name)?.AlternativeCost;
        if (action.CastOption != CastOptionKind.Alternative)
            return action.AlternativeCostCardId is null && action.AlternativeCostCardIds is not { Count: > 0 }
                ? null : "Solo puedes elegir cartas al pagar el coste alternativo.";
        if (cost is null) return null;
        if (action.AlternativeCostCardId is not null && action.AlternativeCostCardIds is { Count: > 0 })
            return "Elige las cartas del coste alternativo mediante un solo campo.";

        var selectedIds = action.AlternativeCostCardIds
            ?? (action.AlternativeCostCardId is int singleId ? [singleId] : []);
        if (selectedIds.Distinct().Count() != selectedIds.Count
            || selectedIds.Any(id => id == action.AdditionalCostCardId || action.AdditionalCostCardIds?.Contains(id) == true))
            return "La carta del coste alternativo debe ser distinta de las cartas de otros costes.";

        if (cost.CardPaymentKind == SpellAlternativeCostCardPaymentKind.None)
            return selectedIds.Count == 0 ? null : "Este coste alternativo no requiere seleccionar cartas.";
        if (selectedIds.Count != cost.RequiredCardCount)
            return $"Debes elegir {cost.RequiredCardCount} carta(s) para pagar el coste alternativo.";

        foreach (var id in selectedIds)
        {
            if (!state.Cards.TryGetValue(id, out var paymentCard) || !IsValidPaymentCard(state, casterId, spell, paymentCard, cost))
                return "La carta elegida no cumple los requisitos del coste alternativo.";
        }

        return null;
    }

    private static bool IsValidPaymentCard(
        GameState state, int casterId, CardInstance spell, CardInstance paymentCard, SpellAlternativeCostDefinition cost)
    {
        var inCorrectZone = cost.CardPaymentKind switch
        {
            SpellAlternativeCostCardPaymentKind.ExileFromHand => paymentCard.OwnerId == casterId
                && paymentCard.CurrentZone == Zone.Hand && paymentCard.InstanceId != spell.InstanceId,
            SpellAlternativeCostCardPaymentKind.SacrificeCreature => paymentCard.ControllerId == casterId
                && paymentCard.CurrentZone == Zone.Battlefield && CardCharacteristicEvaluator.IsCreature(state, paymentCard),
            SpellAlternativeCostCardPaymentKind.ReturnToHand => paymentCard.ControllerId == casterId
                && paymentCard.CurrentZone == Zone.Battlefield,
            _ => false
        };
        if (!inCorrectZone) return false;
        if (cost.RequiredCardColor is { } color && !CardTypeHelper.HasColor(paymentCard.Definition, color)) return false;
        return cost.RequiredCardSubtype is not { } subtype
            || LayerEvaluator.Evaluate(state, paymentCard).Subtypes
                .Any(value => value.Equals(subtype, StringComparison.OrdinalIgnoreCase));
    }

    private static bool ControlsSubtype(GameState state, int playerId, string subtype)
    {
        var context = BattlefieldLayerContext.Create(state);
        return state.Battlefield.Any(id =>
        {
            var permanent = state.GetCard(id);
            return permanent.ControllerId == playerId
                && LayerEvaluator.Evaluate(state, permanent, context).Subtypes
                    .Any(value => value.Equals(subtype, StringComparison.OrdinalIgnoreCase));
        });
    }
}