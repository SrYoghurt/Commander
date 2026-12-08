using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using static MtgEngine.Core.Engine.ActionValidationError;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Validación pura (CQS) de lanzar hechizos: origen, timing, maná, modos, costes adicionales y objetivos.
/// </summary>
internal static class SpellCastValidator
{
    public static ActionValidationError? Validate(GameState state, PlayerState player, CastSpellAction action)
    {
        if (!state.Cards.TryGetValue(action.CardInstanceId, out var card))
        {
            return new(ActionErrorCode.CardNotAvailable, "La carta no existe en la partida.");
        }

        if (CardTypeHelper.IsLand(card.Definition))
        {
            return new(ActionErrorCode.NotASpell, "Las tierras no se lanzan como hechizos.");
        }

        if (!StaticPermissionRules.CanCastSpellFromZone(state, player, card))
        {
            return new(ActionErrorCode.CardNotAvailable, "La carta no está en una zona válida para lanzarla.");
        }

        if (state.SpellsCantBeCastThisTurn)
        {
            return new(ActionErrorCode.CastRestrictionNotMet, "Los jugadores no pueden lanzar hechizos este turno.");
        }

        if (StaticPermissionRules.IsRestrictedToOwnTurnCasting(state, player.PlayerId))
        {
            return new(ActionErrorCode.CastRestrictionNotMet, "Solo puedes lanzar hechizos durante tu propio turno.");
        }

        if (!CardTypeHelper.CanCastAtInstantSpeed(card.Definition) && !ActionValidator.IsSorceryWindow(state, player.PlayerId))
        {
            return new(ActionErrorCode.NotSorceryTiming, "Este hechizo solo puede lanzarse a velocidad de conjuro.");
        }

        var optionError = From(ActionErrorCode.CastRestrictionNotMet,
            SpellCastOptionResolver.ValidateCastOption(state, player, card, action));
        var convokeError = From(ActionErrorCode.InvalidAdditionalCost,
            ConvokeRules.ValidateSelection(state, player.PlayerId, card.Definition, action.ConvokeCreatureIds));
        var staticRestriction = From(ActionErrorCode.CastRestrictionNotMet,
            StaticPermissionRules.ValidateStaticCastRestriction(state, player.PlayerId, card.Definition));
        var alternativeCardError = From(ActionErrorCode.InvalidAdditionalCost,
            SpellAlternativeCostRules.ValidateCardSelection(state, player.PlayerId, card, action));
        return optionError ?? convokeError ?? staticRestriction ?? alternativeCardError
            ?? ValidateAlternativeLifeCost(player, card, action) ?? ValidateSpellMana(state, player, card, action)
            ?? ValidateSpellRules(state, player, card, action);
    }

    private static ActionValidationError? ValidateSpellMana(GameState state, PlayerState player, CardInstance card, CastSpellAction action)
    {
        var spellDef = SpellEffectRegistry.GetDefinition(card.Definition.Name);
        var cost = SpellCastOptionResolver.ResolveEffectiveCost(card, spellDef, action.CastOption, action.KickerCount, action.SelectedModes);
        if (action.XValue < 0 || (cost.XCount == 0 && action.XValue > 0))
            return new(ActionErrorCode.InvalidXValue, "Valor de {X} inválido para este hechizo.");

        if (card.CurrentZone == Zone.Exile && card.ExilePlayPermission is { } ep)
        {
            if (ep.FreeCast)
                return action.CastOption == CastOptionKind.Alternative
                    ? new(ActionErrorCode.CastRestrictionNotMet, "No puedes combinar un lanzamiento gratis con otro coste alternativo.")
                    : null;
            if (ep.SpendManaAsAnyColor) cost = new ManaCost { Generic = cost.ManaValue, XCount = cost.XCount };
        }

        var (additionalTax, genericReduction) = SpellCostCalculator.GetModifiers(state, player, card, card.CurrentZone);
        var availableLife = player.Life - GetAlternativeLifeCost(card, action);
        if (spellDef?.AdditionalCost == SpellAdditionalCostKind.ExileRedCards)
            genericReduction += 2 * (action.AdditionalCostCardIds?.Count ?? 0);
        (cost, genericReduction) = ConvokeRules.ApplyToCost(state, cost, genericReduction, action.ConvokeCreatureIds);
        var canPay = CanUseCreatureOnlyMana(card, action.CastOption)
            ? ManaPaymentSolver.CanPay(player.ManaPool, player.CreatureSpellManaPool, cost,
                additionalTax, action.XValue, genericReduction, availableLife)
            : ManaPaymentSolver.CanPay(player.ManaPool, cost, additionalTax, action.XValue, genericReduction, availableLife);
        return canPay
            ? null
            : new(ActionErrorCode.InsufficientMana, "Maná insuficiente para lanzar el hechizo.");
    }

    private static bool CanUseCreatureOnlyMana(CardInstance card, CastOptionKind castOption) =>
        castOption is not (CastOptionKind.Adventure or CastOptionKind.RoomBackHalf)
        && CardTypeHelper.IsCreature(card.Definition);

    private static ActionValidationError? ValidateAlternativeLifeCost(PlayerState player, CardInstance card, CastSpellAction action)
    {
        var lifeCost = GetAlternativeLifeCost(card, action);
        if (lifeCost > player.Life)
            return new(ActionErrorCode.InsufficientLife, "Vida insuficiente para pagar el coste alternativo.");
        return lifeCost > 0 && player.LifeTotalCantChangeUntilNextTurn
            ? new(ActionErrorCode.CastRestrictionNotMet, "No puedes pagar vidas mientras tu total de vidas no puede cambiar.")
            : null;
    }

    private static int GetAlternativeLifeCost(CardInstance card, CastSpellAction action) =>
        action.CastOption == CastOptionKind.Alternative
            ? SpellEffectRegistry.GetDefinition(card.Definition.Name)?.AlternativeCost?.LifeCost ?? 0
            : 0;

    private static ActionValidationError? ValidateSpellRules(GameState state, PlayerState player, CardInstance card, CastSpellAction action)
    {
        var name = card.Definition.Name;
        var spellDef = SpellEffectRegistry.GetDefinition(name);
        var costKind = action.CastOption == CastOptionKind.ExplorationBroodship
            ? SpellAdditionalCostKind.SacrificeLand
            : spellDef?.AdditionalCost ?? SpellAdditionalCostKind.None;
        var additionalCostError = action.CastOption == CastOptionKind.Retrace
            ? null
            : SpellCastRules.ValidateAdditionalCostCard(state, player.PlayerId, card.InstanceId, costKind, action.AdditionalCostCardId);
        var additionalCostCardsError = action.CastOption == CastOptionKind.Retrace
            ? null
            : SpellCastRules.ValidateAdditionalCostCards(state, player.PlayerId, card.InstanceId, costKind, action.AdditionalCostCardIds);

        return From(ActionErrorCode.InvalidModes, SpellCastRules.ValidateSelectedModes(spellDef, name, action.SelectedModes))
            ?? From(ActionErrorCode.CastRestrictionNotMet, spellDef?.ExtraCastCheck?.Invoke(state, player.PlayerId, card.InstanceId))
            ?? From(ActionErrorCode.InvalidAdditionalCost, additionalCostError)
            ?? From(ActionErrorCode.InvalidAdditionalCost, additionalCostCardsError)
            ?? From(ActionErrorCode.InvalidTarget, AuraRules.IsAura(card.Definition)
                ? AuraRules.ValidateAuraCastTarget(state, player.PlayerId, card.Definition, action.TargetIds)
                : SpellTargetValidator.Validate(state, player.PlayerId, name, action.TargetIds, action.SelectedModes, action.XValue, action.CastOption));
    }
}
