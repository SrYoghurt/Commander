using MtgEngine.Core.Cards;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Mana;

/// <summary>
/// Calcula impuestos adicionales y reducciones genéricas de coste para hechizos (CQS puro).
/// Usa tablas declarativas por carta/efecto en lugar de cadenas de condicionales.
/// </summary>
public static class SpellCostCalculator
{
    private delegate int ControlledDiscountRule(GameState state, CardInstance permanent, CardDefinition spell, bool isInstantOrSorcery);
    private delegate int BattlefieldTaxRule(CardInstance permanent, int casterId, int activePlayerId);

    private static readonly Dictionary<string, Func<GameState, int, int>> SelfReductionRules = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Into the Story"] = (state, casterId) => state.Players.Any(p => p.PlayerId != casterId && p.Graveyard.Count >= 7) ? 3 : 0,
        ["Blasphemous Act"] = (state, _) => CountBattlefieldCreatures(state),
        ["Bloodsoaked Insight"] = (state, casterId) => StaticPermissionRules.GetOpponentsLifeLostThisTurn(state, casterId),
        ["Bloodsoaked Insight // Sanguine Morass"] = (state, casterId) => StaticPermissionRules.GetOpponentsLifeLostThisTurn(state, casterId),
        ["Bolt Bend"] = (state, casterId) => state.Battlefield.Any(id =>
        {
            var c = state.GetCard(id);
            return c.ControllerId == casterId && CardCharacteristicEvaluator.IsCreature(state, c) && CardCharacteristicEvaluator.GetEffectivePower(state, c) >= 4;
        }) ? 3 : 0
    };

    private static readonly Dictionary<string, ControlledDiscountRule> ControlledReductionRules = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Alisaie Leveilleur"] = (state, perm, _, _) => state.GetPlayer(perm.ControllerId).SpellsCastThisTurn == 1 ? 2 : 0,
        ["Lyse Hext"] = (_, _, spell, _) => !CardTypeHelper.IsCreature(spell) ? 1 : 0,
        ["Baral, Chief of Compliance"] = InstantOrSorceryDiscount(1),
        ["Stormcatch Mentor"] = InstantOrSorceryDiscount(1),
        ["Case of the Ransacked Lab"] = InstantOrSorceryDiscount(1),
        ["Primal Amulet"] = InstantOrSorceryDiscount(1),
        ["Primal Amulet // Primal Wellspring"] = InstantOrSorceryDiscount(1),
        ["Foundry Inspector"] = TypeDiscount("Artifact", 1),
        ["Herald of the Pantheon"] = TypeDiscount("Enchantment", 1),
        ["Jhoira's Familiar"] = (_, _, spell, _) => IsHistoric(spell) ? 1 : 0,
        ["Jet Medallion"] = ColorDiscount(ManaColor.Black, 1),
        ["Ruby Medallion"] = ColorDiscount(ManaColor.Red, 1),
        ["The Scarlet Witch"] = (state, perm, spell, isInstantOrSorcery) =>
            isInstantOrSorcery && spell.ManaValue >= 4 ? Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(state, perm)) : 0,
        ["Mindsplice Apparatus"] = (_, perm, _, isInstantOrSorcery) =>
            isInstantOrSorcery ? perm.Counters.GetValueOrDefault(CounterType.Oil, 0) : 0,
        ["Grand Arbiter Augustin IV"] = (_, _, spell, _) => GetGrandArbiterDiscount(spell),
        ["Ugin, the Ineffable"] = (_, _, spell, _) => CardTypeHelper.IsColorless(spell) ? 2 : 0,
        ["Rakdos, Lord of Riots"] = (state, perm, spell, _) =>
            CardTypeHelper.IsCreature(spell) ? StaticPermissionRules.GetOpponentsLifeLostThisTurn(state, perm.ControllerId) : 0
    };

    private static readonly Dictionary<string, int> GlobalReductionRules = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Helm of Awakening"] = 1
    };

    private static readonly Dictionary<string, BattlefieldTaxRule> BattlefieldTaxRules = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Grand Arbiter Augustin IV"] = (perm, casterId, _) => perm.ControllerId != casterId ? 1 : 0,
        ["Defense Grid"] = (_, casterId, activePlayerId) => casterId != activePlayerId ? 3 : 0
    };

    public static (int AdditionalGenericTax, int GenericReduction) GetModifiers(
        GameState state,
        PlayerState caster,
        CardInstance card,
        Zone sourceZone,
        Actions.CastOptionKind castOption = Actions.CastOptionKind.Normal)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(card);

        var effectiveDef = ResolveSpellDefinitionForCost(card.Definition, castOption);
        var commanderTax = sourceZone == Zone.Command ? caster.GetCommanderTax(card.InstanceId) : 0;
        var additionalTax = commanderTax + GetBattlefieldTaxIncrease(state, caster.PlayerId);
        var reduction = GetSelfCostReduction(state, caster.PlayerId, card) + GetBattlefieldCostReduction(state, caster.PlayerId, effectiveDef);
        if (sourceZone == Zone.Graveyard && state.Battlefield.Any(id => state.GetCard(id).ControllerId == caster.PlayerId && CardFaceHelper.GetName(state.GetCard(id)).Equals("Emet-Selch of the Third Seat", StringComparison.OrdinalIgnoreCase)))
            reduction += 2;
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
        if (cost.XCount <= 0) return 0;

        var (additionalTax, genericReduction) = GetModifiers(state, caster, card, sourceZone);
        var canUseCreatureMana = CardTypeHelper.IsCreature(card.Definition);
        if (!CanPay(caster, card, cost, additionalTax, 0, genericReduction))
        {
            return 0;
        }

        var availableMana = caster.ManaPool.Total + (canUseCreatureMana ? caster.CreatureSpellManaPool.Total : 0);
        var maxUpper = (availableMana + genericReduction) / cost.XCount + 1;
        if (maxLegalTargets.HasValue) maxUpper = Math.Min(maxUpper, Math.Max(0, maxLegalTargets.Value));

        var x = 0;
        while (x < maxUpper && CanPay(caster, card, cost, additionalTax, x + 1, genericReduction))
        {
            x++;
        }

        return x;
    }

    public static int GetMaxAffordableKicker(
        GameState state,
        PlayerState caster,
        CardInstance card,
        Zone sourceZone)
    {
        if (!SpellCastOptionResolver.TryGetKickerCost(card.Definition, out var kickCost, out var isMulti))
            return 0;

        var baseCost = ManaCostParser.Parse(card.Definition.ManaCost);
        var (additionalTax, genericReduction) = GetModifiers(state, caster, card, sourceZone);
        var availableMana = caster.ManaPool.Total
            + (CardTypeHelper.IsCreature(card.Definition) ? caster.CreatureSpellManaPool.Total : 0);
        var maxUpper = isMulti ? Math.Max(1, availableMana + genericReduction) : 1;
        var currentCost = baseCost;
        var count = 0;

        while (count < maxUpper)
        {
            var nextCost = SpellCastOptionResolver.Add(currentCost, kickCost);
            var effective = card.CurrentZone == Zone.Exile && card.ExilePlayPermission is { SpendManaAsAnyColor: true }
                ? new ManaCost { Generic = nextCost.ManaValue, XCount = nextCost.XCount }
                : nextCost;
            if (!CanPay(caster, card, effective, additionalTax, 0, genericReduction))
                break;

            currentCost = nextCost;
            count++;
        }

        return count;
    }

    private static bool CanPay(
        PlayerState caster,
        CardInstance card,
        ManaCost cost,
        int additionalTax,
        int xValue,
        int genericReduction) =>
        CardTypeHelper.IsCreature(card.Definition)
            ? ManaPaymentSolver.CanPay(caster.ManaPool, caster.CreatureSpellManaPool, cost,
                additionalTax, xValue, genericReduction, caster.Life)
            : ManaPaymentSolver.CanPay(caster.ManaPool, cost, additionalTax, xValue, genericReduction, caster.Life);

    private static int GetSelfCostReduction(GameState state, int casterId, CardInstance card)
    {
        if (SelfReductionRules.TryGetValue(card.Definition.Name, out var rule))
        {
            return rule(state, casterId);
        }

        var roothaSelf = Effects.RoothaPermanentRulesB.GetSelfCostReduction(state, casterId, card);
        if (roothaSelf > 0) return roothaSelf;

        return card.Definition.OracleText.Contains("costs {1} less to cast for each creature on the battlefield", StringComparison.OrdinalIgnoreCase)
            ? CountBattlefieldCreatures(state)
            : 0;
    }

    private static int GetBattlefieldCostReduction(GameState state, int casterId, CardDefinition spellDef)
    {
        var isInstantOrSorcery = CardTypeHelper.IsInstantOrSorcery(spellDef);
        var reduction = 0;

        foreach (var permanentId in state.Battlefield)
        {
            var perm = state.GetCard(permanentId);
            var permName = CardFaceHelper.GetName(perm);
            if (GlobalReductionRules.TryGetValue(permName, out var globalDiscount))
                reduction += globalDiscount;
            if (perm.ControllerId != casterId) continue;
            if (ControlledReductionRules.TryGetValue(permName, out var rule))
            {
                reduction += rule(state, perm, spellDef, isInstantOrSorcery);
            }
            reduction += Effects.RoothaPermanentRulesB.GetControlledCostReduction(perm, isInstantOrSorcery);
        }

        return reduction;
    }

    private static int GetBattlefieldTaxIncrease(GameState state, int casterId)
    {
        var activePlayerId = state.Players[state.ActivePlayerIndex].PlayerId;
        var tax = 0;

        foreach (var permanentId in state.Battlefield)
        {
            var perm = state.GetCard(permanentId);
            if (BattlefieldTaxRules.TryGetValue(CardFaceHelper.GetName(perm), out var rule))
            {
                tax += rule(perm, casterId, activePlayerId);
            }
        }

        return tax;
    }

    private static int CountBattlefieldCreatures(GameState state) =>
        state.Battlefield.Count(id => CardTypeHelper.IsCreature(state.GetCard(id).Definition));

    private static ControlledDiscountRule InstantOrSorceryDiscount(int amount) =>
        (_, _, _, isInstantOrSorcery) => isInstantOrSorcery ? amount : 0;

    private static ControlledDiscountRule TypeDiscount(string cardType, int amount) =>
        (_, _, spell, _) => CardTypeHelper.HasType(spell, cardType) ? amount : 0;

    private static ControlledDiscountRule ColorDiscount(ManaColor color, int amount) =>
        (_, _, spell, _) => HasManaColor(ManaCostParser.Parse(spell.ManaCost), color) ? amount : 0;

    private static int GetGrandArbiterDiscount(CardDefinition spellDef)
    {
        var cost = ManaCostParser.Parse(spellDef.ManaCost);
        return (HasManaColor(cost, ManaColor.White) ? 1 : 0)
            + (HasManaColor(cost, ManaColor.Blue) ? 1 : 0);
    }

    private static bool IsHistoric(CardDefinition spell) =>
        CardTypeHelper.HasType(spell, "Artifact")
        || CardTypeHelper.IsLegendary(spell)
        || spell.Subtypes.Any(s => s.Equals("Saga", StringComparison.OrdinalIgnoreCase));

    private static CardDefinition ResolveSpellDefinitionForCost(CardDefinition def, Actions.CastOptionKind castOption) =>
        castOption == Actions.CastOptionKind.Prototype
            && Effects.BelloCastOptionRules.TryGetPrototypeInfo(def, out var protoCost, out _, out _, out var costText)
            ? def with { ManaCost = costText, ManaValue = protoCost.ManaValue }
            : def;

    private static bool HasManaColor(ManaCost cost, ManaColor color) =>
        cost.GetRequiredFixed(color) > 0
        || cost.HybridRequirements.Any(h => h.Options.Contains(color))
        || cost.PhyrexianRequirements.Contains(color);
}
