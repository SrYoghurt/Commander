using MtgEngine.Core.Cards;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Mana;

/// <summary>
/// Calcula impuestos adicionales y reducciones genéricas de coste para hechizos (CQS puro).
/// </summary>
public static class SpellCostCalculator
{
    public static (int AdditionalGenericTax, int GenericReduction) GetModifiers(
        GameState state,
        PlayerState caster,
        CardInstance card,
        Zone sourceZone)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(card);

        var commanderTax = sourceZone == Zone.Command ? caster.GetCommanderTax(card.InstanceId) : 0;
        var additionalTax = commanderTax + GetBattlefieldTaxIncrease(state, caster.PlayerId);
        var reduction = GetSelfCostReduction(state, card) + GetBattlefieldCostReduction(state, caster.PlayerId, card.Definition);
        return (additionalTax, reduction);
    }

    public static int GetMaxAffordableX(
        GameState state,
        PlayerState caster,
        CardInstance card,
        Zone sourceZone,
        int? maxLegalTargets = null)
    {
        var cost = ManaCostParser.Parse(card.Definition.ManaCost);
        if (cost.XCount <= 0)
        {
            return 0;
        }

        var (additionalTax, genericReduction) = GetModifiers(state, caster, card, sourceZone);
        if (!ManaPaymentSolver.CanPay(caster.ManaPool, cost, additionalTax, 0, genericReduction, caster.Life))
        {
            return 0;
        }

        var maxUpper = (caster.ManaPool.Total + genericReduction) / cost.XCount + 1;
        if (maxLegalTargets.HasValue)
        {
            maxUpper = Math.Min(maxUpper, Math.Max(0, maxLegalTargets.Value));
        }

        var x = 0;
        while (x < maxUpper && ManaPaymentSolver.CanPay(caster.ManaPool, cost, additionalTax, x + 1, genericReduction, caster.Life))
        {
            x++;
        }

        return x;
    }

    private static int GetSelfCostReduction(GameState state, CardInstance card)
    {
        if (!card.Definition.Name.Equals("Blasphemous Act", StringComparison.OrdinalIgnoreCase)
            && !card.Definition.OracleText.Contains("costs {1} less to cast for each creature on the battlefield", StringComparison.OrdinalIgnoreCase))
        {
            return 0;
        }

        return state.Battlefield.Count(id => CardTypeHelper.IsCreature(state.GetCard(id).Definition));
    }

    private static int GetBattlefieldCostReduction(GameState state, int casterId, CardDefinition spellDef)
    {
        var isInstantOrSorcery = CardTypeHelper.IsInstantOrSorcery(spellDef);
        var reduction = 0;

        foreach (var permanentId in state.Battlefield)
        {
            var perm = state.GetCard(permanentId);
            if (perm.ControllerId != casterId)
            {
                continue;
            }

            reduction += GetControlledCostReduction(perm, spellDef, isInstantOrSorcery);
        }

        return reduction;
    }

    private static int GetControlledCostReduction(CardInstance perm, CardDefinition spellDef, bool isInstantOrSorcery)
    {
        var name = CardFaceHelper.GetName(perm);
        if (isInstantOrSorcery && IsInstantSorceryDiscountOne(name))
        {
            return 1;
        }

        if (name.Equals("Foundry Inspector", StringComparison.OrdinalIgnoreCase) && CardTypeHelper.HasType(spellDef, "Artifact"))
        {
            return 1;
        }

        if (name.Equals("Herald of the Pantheon", StringComparison.OrdinalIgnoreCase) && CardTypeHelper.HasType(spellDef, "Enchantment"))
        {
            return 1;
        }

        if (name.Equals("Jet Medallion", StringComparison.OrdinalIgnoreCase))
        {
            var cost = ManaCostParser.Parse(spellDef.ManaCost);
            return cost.Black > 0 || HasHybridColor(cost, ManaColor.Black) || cost.PhyrexianRequirements.Contains(ManaColor.Black) ? 1 : 0;
        }

        if (isInstantOrSorcery && name.Equals("Mindsplice Apparatus", StringComparison.OrdinalIgnoreCase))
        {
            return perm.Counters.GetValueOrDefault(CounterType.Oil, 0);
        }

        if (name.Equals("Grand Arbiter Augustin IV", StringComparison.OrdinalIgnoreCase))
        {
            return GetGrandArbiterDiscount(spellDef);
        }

        return 0;
    }

    private static bool IsInstantSorceryDiscountOne(string permanentName) =>
        permanentName.Equals("Baral, Chief of Compliance", StringComparison.OrdinalIgnoreCase)
        || permanentName.Equals("Case of the Ransacked Lab", StringComparison.OrdinalIgnoreCase)
        || permanentName.Equals("Primal Amulet", StringComparison.OrdinalIgnoreCase)
        || permanentName.Equals("Primal Amulet // Primal Wellspring", StringComparison.OrdinalIgnoreCase);

    private static int GetGrandArbiterDiscount(CardDefinition spellDef)
    {
        var cost = ManaCostParser.Parse(spellDef.ManaCost);
        var discount = 0;
        if (cost.White > 0 || HasHybridColor(cost, ManaColor.White)) discount++;
        if (cost.Blue > 0 || HasHybridColor(cost, ManaColor.Blue)) discount++;
        return discount;
    }

    private static bool HasHybridColor(ManaCost cost, ManaColor color) =>
        cost.HybridRequirements.Any(h => h.Options.Contains(color));

    private static int GetBattlefieldTaxIncrease(GameState state, int casterId)
    {
        var activePlayerId = state.Players[state.ActivePlayerIndex].PlayerId;
        var tax = 0;

        foreach (var permanentId in state.Battlefield)
        {
            var perm = state.GetCard(permanentId);
            var name = perm.Definition.Name;
            if (perm.ControllerId != casterId && name.Equals("Grand Arbiter Augustin IV", StringComparison.OrdinalIgnoreCase))
            {
                tax += 1;
            }
            else if (casterId != activePlayerId && name.Equals("Defense Grid", StringComparison.OrdinalIgnoreCase))
            {
                tax += 3;
            }
        }

        return tax;
    }
}
