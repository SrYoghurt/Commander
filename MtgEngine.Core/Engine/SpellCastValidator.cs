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

        if (action.CastOption != CastOptionKind.Adventure && CardTypeHelper.IsLand(card.Definition))
        {
            return new(ActionErrorCode.NotASpell, "Las tierras no se lanzan como hechizos.");
        }

        if (!StaticPermissionRules.CanCastSpellFromZone(state, player, card))
        {
            return new(ActionErrorCode.CardNotAvailable, "La carta no está en una zona válida para lanzarla.");
        }

        if (state.SpellsCantBeCastThisTurn || player.CantCastSpellsThisTurn)
        {
            return new(ActionErrorCode.CastRestrictionNotMet, "Los jugadores no pueden lanzar hechizos este turno.");
        }

        if (state.SingleCombatLockedUntilEndOfPlayerTurnId is not null
            && (CardTypeHelper.IsCreature(card.Definition) || CardTypeHelper.HasType(card.Definition, "Planeswalker")))
        {
            return new(ActionErrorCode.CastRestrictionNotMet, "No se pueden lanzar hechizos de criatura ni planeswalker por efecto de Single Combat.");
        }

        if (YgraCompletionSpellRegistry.StackHasSplitSecond(state))
        {
            return new(ActionErrorCode.CastRestrictionNotMet, "No puedes lanzar hechizos mientras haya un hechizo con Split Second en la pila.");
        }

        if (StaticPermissionRules.IsRestrictedToOwnTurnCasting(state, player.PlayerId))
        {
            return new(ActionErrorCode.CastRestrictionNotMet, "Solo puedes lanzar hechizos durante tu propio turno.");
        }

        if (!CanCastAtCurrentTiming(player, card, action.CastOption) && !ActionValidator.IsSorceryWindow(state, player.PlayerId))
        {
            return new(ActionErrorCode.NotSorceryTiming, "Este hechizo solo puede lanzarse a velocidad de conjuro.");
        }

        var optionError = From(ActionErrorCode.CastRestrictionNotMet,
            SpellCastOptionResolver.ValidateCastOption(state, player, card, action));
        var convokeError = From(ActionErrorCode.InvalidAdditionalCost,
            ConvokeRules.ValidateSelection(state, player.PlayerId, card, action.ConvokeCreatureIds));
        var staticRestriction = From(ActionErrorCode.CastRestrictionNotMet,
            StaticPermissionRules.ValidateStaticCastRestriction(state, player.PlayerId, card.Definition));
        var alternativeCardError = From(ActionErrorCode.InvalidAdditionalCost,
            SpellAlternativeCostRules.ValidateCardSelection(state, player.PlayerId, card, action));
        return optionError ?? convokeError ?? staticRestriction ?? alternativeCardError
            ?? ValidateLifeCosts(state, player, card, action) ?? ValidateSpellMana(state, player, card, action)
            ?? ValidateSpellRules(state, player, card, action);
    }

    private static ActionValidationError? ValidateSpellMana(GameState state, PlayerState player, CardInstance card, CastSpellAction action)
    {
        var spellDef = SpellEffectRegistry.GetDefinition(card.Definition.Name);
        var cost = SpellCastOptionResolver.ResolveEffectiveCost(card, spellDef, action.CastOption, action.KickerCount, action.SelectedModes);
        if (action.XValue < 0 || (cost.XCount == 0 && action.XValue > 0 && (spellDef?.LifeCostPerX ?? 0) <= 0))
            return new(ActionErrorCode.InvalidXValue, "Valor de {X} inválido para este hechizo.");

        if (card.CurrentZone == Zone.Exile && card.ExilePlayPermission is { } ep)
        {
            if (ep.FreeCast)
                return action.CastOption is CastOptionKind.Alternative or CastOptionKind.Prototype or CastOptionKind.Impending
                    ? new(ActionErrorCode.CastRestrictionNotMet, "No puedes combinar un lanzamiento gratis con otro coste alternativo.")
                    : null;
            if (!string.IsNullOrWhiteSpace(ep.AlternativeManaCost)) cost = ManaCostParser.Parse(ep.AlternativeManaCost);
            if (ep.SpendManaAsAnyColor) cost = new ManaCost { Generic = cost.ManaValue, XCount = cost.XCount };
        }

        var (additionalTax, genericReduction) = SpellCostCalculator.GetModifiers(state, player, card, card.CurrentZone, action.CastOption);
        if (StaticPermissionRules.CanCastTopLibraryPayingLife(state, player, card))
            return additionalTax <= genericReduction
                || ManaPaymentSolver.CanPay(player.ManaPool, ManaCost.Zero, additionalTax, 0, genericReduction, 0)
                ? null : new(ActionErrorCode.InsufficientMana, "Maná insuficiente para pagar impuestos adicionales.");
        var availableLife = player.Life - GetAlternativeLifeCost(card, action) - GetXLifeCost(card, action);
        if (spellDef?.AdditionalCost is SpellAdditionalCostKind.ExileRedCards or SpellAdditionalCostKind.Delve)
            genericReduction += (spellDef.AdditionalCost == SpellAdditionalCostKind.Delve ? 1 : 2) * (action.AdditionalCostCardIds?.Count ?? 0);
        if (action.CastOption == CastOptionKind.Harmonize && action.AdditionalCostCardId is int harmId)
            genericReduction += Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(state, state.GetCard(harmId)));
        (cost, genericReduction) = ConvokeRules.ApplyToCost(state, cost, genericReduction, action.ConvokeCreatureIds);
        var restrictedPool = ResolveRestrictedSpellPool(player, card, action.CastOption);
        var canPay = restrictedPool is not null
            ? ManaPaymentSolver.CanPay(player.ManaPool, restrictedPool, cost,
                additionalTax, action.XValue, genericReduction, availableLife)
            : ManaPaymentSolver.CanPay(player.ManaPool, cost, additionalTax, action.XValue, genericReduction, availableLife);
        if (!canPay && action.AutoTap)
        {
            var startPool = restrictedPool is not null
                ? ManaPaymentSolver.CombinePools(player.ManaPool, restrictedPool)
                : player.ManaPool;
            canPay = AutoTapSolver.SolveWithPool(state, player, cost, additionalTax, action.XValue,
                genericReduction, startPool, availableLife, CollectAutoTapExclusions(action)).CanAfford;
        }
        return canPay
            ? null
            : new(ActionErrorCode.InsufficientMana, "Maná insuficiente para lanzar el hechizo.");
    }

    internal static HashSet<int>? CollectAutoTapExclusions(CastSpellAction action)
    {
        HashSet<int>? excluded = null;
        if (action.ConvokeCreatureIds is { Count: > 0 } convoke) (excluded ??= []).UnionWith(convoke);
        if (action.AdditionalCostCardId is int addId) (excluded ??= []).Add(addId);
        if (action.AlternativeCostCardId is int altId) (excluded ??= []).Add(altId);
        if (action.AlternativeCostCardIds is { Count: > 0 } altIds) (excluded ??= []).UnionWith(altIds);
        return excluded;
    }

    private static bool CanCastAtCurrentTiming(PlayerState player, CardInstance card, CastOptionKind option)
    {
        if (player.CanCastSpellsAsThoughTheyHadFlashThisTurn) return true;
        if (option == CastOptionKind.Adventure && card.Definition.BackFace is { } adv)
            return adv.Types.Any(t => t.Equals("Instant", StringComparison.OrdinalIgnoreCase));
        return CardTypeHelper.CanCastAtInstantSpeed(card.Definition);
    }

    private static ManaPool? ResolveRestrictedSpellPool(PlayerState player, CardInstance card, CastOptionKind castOption)
    {
        if (castOption is CastOptionKind.Adventure or CastOptionKind.RoomBackHalf or CastOptionKind.BackFace) return null;
        if (CardTypeHelper.HasType(card.Definition, "Planeswalker") && player.PlaneswalkerSpellManaPool.Total > 0)
            return player.PlaneswalkerSpellManaPool;
        if (CardTypeHelper.IsLegendary(card.Definition) && player.LegendarySpellManaPool.Total > 0)
            return player.LegendarySpellManaPool;
        if (CardTypeHelper.HasType(card.Definition, "Artifact") && player.ArtifactSpellManaPool.Total > 0)
            return player.ArtifactSpellManaPool;
        return CardTypeHelper.IsCreature(card.Definition) ? player.CreatureSpellManaPool : null;
    }

    private static ActionValidationError? ValidateLifeCosts(GameState state, PlayerState player, CardInstance card, CastSpellAction action)
    {
        var topLibraryLife = StaticPermissionRules.CanCastTopLibraryPayingLife(state, player, card)
            ? Math.Max(0, (int)card.Definition.ManaValue) : 0;
        var lifeCost = (long)GetAlternativeLifeCost(card, action) + GetXLifeCost(card, action) + topLibraryLife;
        if (lifeCost > player.Life)
            return new(ActionErrorCode.InsufficientLife, "Vida insuficiente para pagar los costes de lanzamiento.");
        return lifeCost > 0 && player.LifeTotalCantChangeUntilNextTurn
            ? new(ActionErrorCode.CastRestrictionNotMet, "No puedes pagar vidas mientras tu total de vidas no puede cambiar.")
            : null;
    }

    private static int GetAlternativeLifeCost(CardInstance card, CastSpellAction action) =>
        action.CastOption == CastOptionKind.Alternative
            ? SpellEffectRegistry.GetDefinition(card.Definition.Name)?.AlternativeCost?.LifeCost ?? 0
            : 0;

    private static int GetXLifeCost(CardInstance card, CastSpellAction action)
    {
        var lifeCostPerX = Math.Max(0, SpellEffectRegistry.GetDefinition(card.Definition.Name)?.LifeCostPerX ?? 0);
        return (int)Math.Min(int.MaxValue, (long)Math.Max(0, action.XValue) * lifeCostPerX);
    }

    private static ActionValidationError? ValidateSpellRules(GameState state, PlayerState player, CardInstance card, CastSpellAction action)
    {
        var name = card.Definition.Name;
        var spellDef = SpellEffectRegistry.GetDefinition(name);
        var costKind = action.CastOption == CastOptionKind.ExplorationBroodship
            ? SpellAdditionalCostKind.SacrificeLand
            : spellDef?.AdditionalCost ?? SpellAdditionalCostKind.None;
        var additionalCostError = action.CastOption is CastOptionKind.Retrace or CastOptionKind.Harmonize
            ? null
            : SpellCastRules.ValidateAdditionalCostCard(state, player.PlayerId, card.InstanceId, costKind, action.AdditionalCostCardId);
        var additionalCostCardsError = action.CastOption is CastOptionKind.Retrace or CastOptionKind.Harmonize
            ? null
            : SpellCastRules.ValidateAdditionalCostCards(state, player.PlayerId, card.InstanceId, costKind, action.AdditionalCostCardIds);

        return From(ActionErrorCode.InvalidModes, SpellCastRules.ValidateSelectedModes(state, player.PlayerId, spellDef, name, action.SelectedModes))
            ?? From(ActionErrorCode.CastRestrictionNotMet, spellDef?.ExtraCastCheck?.Invoke(state, player.PlayerId, card.InstanceId))
            ?? From(ActionErrorCode.InvalidAdditionalCost, additionalCostError)
            ?? From(ActionErrorCode.InvalidAdditionalCost, additionalCostCardsError)
            ?? From(ActionErrorCode.InvalidTarget, AuraRules.IsAura(card.Definition)
                ? AuraRules.ValidateAuraCastTarget(state, player.PlayerId, card.Definition, action.TargetIds)
                : SpellTargetValidator.Validate(state, player.PlayerId, name, action.TargetIds, action.SelectedModes, action.XValue, action.CastOption));
    }
}
