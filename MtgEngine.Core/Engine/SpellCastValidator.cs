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
        if (!state.Cards.TryGetValue(action.CardInstanceId, out var card) || card.OwnerId != player.PlayerId)
        {
            return new(ActionErrorCode.CardNotAvailable, "La carta no pertenece al jugador.");
        }

        if (CardTypeHelper.IsLand(card.Definition))
        {
            return new(ActionErrorCode.NotASpell, "Las tierras no se lanzan como hechizos.");
        }

        if (!StaticPermissionRules.CanCastSpellFromZone(state, player, card))
        {
            return new(ActionErrorCode.CardNotAvailable, "La carta no está en una zona válida para lanzarla.");
        }

        if (StaticPermissionRules.IsRestrictedToOwnTurnCasting(state, player.PlayerId))
        {
            return new(ActionErrorCode.CastRestrictionNotMet, "Solo puedes lanzar hechizos durante tu propio turno.");
        }

        if (!CardTypeHelper.CanCastAtInstantSpeed(card.Definition) && !ActionValidator.IsSorceryWindow(state, player.PlayerId))
        {
            return new(ActionErrorCode.NotSorceryTiming, "Este hechizo solo puede lanzarse a velocidad de conjuro.");
        }

        var staticRestriction = From(ActionErrorCode.CastRestrictionNotMet,
            StaticPermissionRules.ValidateStaticCastRestriction(state, player.PlayerId, card.Definition));
        return staticRestriction ?? ValidateSpellMana(state, player, card, action.XValue) ?? ValidateSpellRules(state, player, card, action);
    }

    private static ActionValidationError? ValidateSpellMana(GameState state, PlayerState player, CardInstance card, int xValue)
    {
        var cost = ManaCostParser.Parse(card.Definition.ManaCost);
        if (xValue < 0 || (cost.XCount == 0 && xValue > 0))
        {
            return new(ActionErrorCode.InvalidXValue, "Valor de {X} inválido para este hechizo.");
        }

        var (additionalTax, genericReduction) = SpellCostCalculator.GetModifiers(state, player, card, card.CurrentZone);
        return ManaPaymentSolver.CanPay(player.ManaPool, cost, additionalTax, xValue, genericReduction, player.Life)
            ? null
            : new(ActionErrorCode.InsufficientMana, "Maná insuficiente para lanzar el hechizo.");
    }

    private static ActionValidationError? ValidateSpellRules(GameState state, PlayerState player, CardInstance card, CastSpellAction action)
    {
        var name = card.Definition.Name;
        var spellDef = SpellEffectRegistry.GetDefinition(name);
        var costKind = spellDef?.AdditionalCost ?? SpellAdditionalCostKind.None;

        return From(ActionErrorCode.InvalidModes, SpellCastRules.ValidateSelectedModes(spellDef, name, action.SelectedModes))
            ?? From(ActionErrorCode.CastRestrictionNotMet, spellDef?.ExtraCastCheck?.Invoke(state, player.PlayerId, card.InstanceId))
            ?? From(ActionErrorCode.InvalidAdditionalCost, SpellCastRules.ValidateAdditionalCostCard(
                state, player.PlayerId, card.InstanceId, costKind, action.AdditionalCostCardId))
            ?? From(ActionErrorCode.InvalidTarget, SpellTargetValidator.Validate(
                state, player.PlayerId, name, action.TargetIds, action.SelectedModes));
    }
}
