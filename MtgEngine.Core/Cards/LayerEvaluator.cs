using MtgEngine.Core.State;

namespace MtgEngine.Core.Cards;

/// <summary>
/// Evaluador puro por capas (CR 613: Capa 4 tipos, Capa 6 habilidades, Capa 7 fuerza/resistencia).
/// </summary>
public static class LayerEvaluator
{
    private static readonly string[] BasicLandSubtypes = ["Plains", "Island", "Swamp", "Mountain", "Forest"];

    private static readonly Dictionary<string, string[]> AttachmentKeywordRegistry = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Swiftfoot Boots"] = ["Hexproof", "Haste"],
        ["Lightning Greaves"] = ["Shroud", "Haste"],
        ["Basilisk Collar"] = ["Deathtouch", "Lifelink"]
    };

    public static EffectiveCharacteristics Evaluate(
        GameState state,
        CardInstance card,
        BattlefieldLayerContext? context = null)
    {
        context ??= BattlefieldLayerContext.Create(state);
        var types = new List<string>(CardFaceHelper.GetTypes(card));
        var subtypes = new List<string>(CardFaceHelper.GetSubtypes(card));
        var keywords = new List<string>(CardFaceHelper.GetKeywords(card));

        // Capa 4: Cambios de tipo y subtipo (tierras, animación explícita y animación condicional tipo Bello)
        if (card.CurrentZone == Zone.Battlefield)
            foreach (var addedType in card.UntilEndOfTurnAddedTypes) AddUnique(types, addedType);
        BelloStaticRules.ApplyImpendingTypeRemoval(card, types);
        Effects.PolillaCompletionRules.ApplyDevotionTypeRemoval(state, card, types);
        ApplyLandSubtypes(context, card, types, subtypes);
        var activeAnim = card.CurrentZone == Zone.Battlefield ? card.AnimationEffect : null;
        if (activeAnim is not null)
        {
            AddUnique(types, "Creature");
            foreach (var st in activeAnim.AddedSubtypes) AddUnique(subtypes, st);
        }

        var belloAnimated = IsBelloAnimated(context, card);
        if (belloAnimated)
        {
            AddUnique(types, "Creature");
            AddUnique(subtypes, "Elemental");
        }

        var (stationCreature, stationKeywords) = Effects.StationRules.GetActiveLayers(card);
        if (stationCreature) AddUnique(types, "Creature");

        if (card.CurrentZone == Zone.Battlefield
            && types.Any(type => type.Equals("Creature", StringComparison.OrdinalIgnoreCase))
            && context.FoodGrantingYgraIds.Any(ygraId => ygraId != card.InstanceId))
        {
            AddUnique(types, "Artifact");
            AddUnique(subtypes, "Food");
        }

        if (card.CurrentZone == Zone.Battlefield && card.IsSupperForSpidersFoodOnly)
        {
            types.Clear();
            types.Add("Artifact");
            subtypes.Clear();
            subtypes.Add("Food");
        }

        var isCreature = types.Any(t => t.Equals("Creature", StringComparison.OrdinalIgnoreCase));

        // Capa 6: Concesión de habilidades (EOT, animación, Station, equipos, estáticos globales y Bello)
        foreach (var kw in stationKeywords) AddUnique(keywords, kw);
        ApplyKeywords(state, context, card, isCreature, belloAnimated, activeAnim, keywords);

        // Capa 7 (7a */* -> 7b fijadores base -> 7c contadores, EOT y buffs estáticos)
        var (power, toughness) = EvaluatePowerToughness(state, context, card, isCreature, belloAnimated, activeAnim);
        var typeLine = BuildEffectiveTypeLine(card, types, subtypes);
        var isLand = types.Any(t => t.Equals("Land", StringComparison.OrdinalIgnoreCase));
        var affectingSources = ContinuousEffectLinkCollector.CollectAffectingSources(state, context, card, isCreature, isLand, belloAnimated);

        return new EffectiveCharacteristics(types, subtypes, keywords, power, toughness, typeLine, isCreature, affectingSources);
    }

    public static bool IsBelloAnimated(BattlefieldLayerContext context, CardInstance card)
    {
        if (card.CurrentZone != Zone.Battlefield || !context.ActiveBelloControllers.Contains(card.ControllerId))
        {
            return false;
        }

        if (card.Definition.ManaValue < 4)
        {
            return false;
        }

        var isNonEquipmentArtifact = CardFaceHelper.HasType(card, "Artifact")
            && !CardFaceHelper.GetSubtypes(card).Any(s => s.Equals("Equipment", StringComparison.OrdinalIgnoreCase));
        var isNonAuraEnchantment = CardFaceHelper.HasType(card, "Enchantment")
            && !CardFaceHelper.GetSubtypes(card).Any(s => s.Equals("Aura", StringComparison.OrdinalIgnoreCase));
        return isNonEquipmentArtifact || isNonAuraEnchantment;
    }

    private static void ApplyLandSubtypes(
        BattlefieldLayerContext context,
        CardInstance card,
        List<string> types,
        List<string> subtypes)
    {
        if (card.CurrentZone != Zone.Battlefield || !types.Any(t => t.Equals("Land", StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        if (context.GrantsSwampGlobally) AddUnique(subtypes, "Swamp");
        if (context.GrantsForestGlobally) AddUnique(subtypes, "Forest");
        if (context.BasicLandGrantorControllers.Contains(card.ControllerId))
        {
            foreach (var basic in BasicLandSubtypes) AddUnique(subtypes, basic);
        }
    }

    private static void ApplyKeywords(
        GameState state,
        BattlefieldLayerContext context,
        CardInstance card,
        bool isCreature,
        bool belloAnimated,
        PermanentAnimationEffect? activeAnim,
        List<string> keywords)
    {
        foreach (var kw in card.UntilEndOfTurnKeywords) AddUnique(keywords, kw);
        if (activeAnim is not null) foreach (var kw in activeAnim.AddedKeywords) AddUnique(keywords, kw);
        foreach (var kw in GetAttachmentKeywords(state, card)) AddUnique(keywords, kw);
        if (belloAnimated)
        {
            AddUnique(keywords, "Indestructible");
            AddUnique(keywords, "Haste");
        }

        if (card.CurrentZone != Zone.Battlefield || !isCreature) return;
        if (CardFaceHelper.GetName(card).Equals("Razorkin Needlehead", StringComparison.OrdinalIgnoreCase)
            && context.ActivePlayerId == card.ControllerId)
            AddUnique(keywords, "First strike");
        ProsperStaticRules.ApplySelfKeywords(state, card, keywords);
        BelloStaticRules.ApplySelfKeywords(state, card, keywords);
        Effects.NekoWaifuPermanentRules.ApplySelfKeywords(state, card, keywords);
        Effects.RoothaPermanentRulesB.ApplySelfKeywords(state, card, keywords);
        if (card.IsToken && Effects.MultiverseCompletionPermanentRules.ControlsCard(state, card.ControllerId, "Gideon's Memorial"))
            AddUnique(keywords, "Vigilance");
        var isAttacking = state.Combat.AttackerToDefender.ContainsKey(card.InstanceId);
        foreach (var buff in context.StaticBuffs)
        {
            if (buff.ControllerId != card.ControllerId || (buff.AttackingOnly && !isAttacking)) continue;
            foreach (var kw in buff.Keywords) AddUnique(keywords, kw);
        }
    }

    private static (int Power, int Toughness) EvaluatePowerToughness(
        GameState state,
        BattlefieldLayerContext context,
        CardInstance card,
        bool isCreature,
        bool belloAnimated,
        PermanentAnimationEffect? activeAnim)
    {
        var basePower = belloAnimated
            ? 4
            : activeAnim is not null
                ? activeAnim.BasePower
                : CharacteristicStatEvaluator.ResolveBaseStat(state, card, CardFaceHelper.GetBasePower(card));
        var baseToughness = belloAnimated
            ? 4
            : activeAnim is not null
                ? activeAnim.BaseToughness
                : CharacteristicStatEvaluator.ResolveBaseStat(state, card, CardFaceHelper.GetBaseToughness(card));
        var plus = card.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne, 0);
        var minus = card.Counters.GetValueOrDefault(CounterType.MinusOneMinusOne, 0);
        var power = basePower + plus - minus + card.UntilEndOfTurnPowerBonus;
        var toughness = baseToughness + plus - minus + card.UntilEndOfTurnToughnessBonus;

        if (card.CurrentZone == Zone.Battlefield && isCreature)
        {
            if (card.IsToken && Effects.MultiverseCompletionPermanentRules.ControlsCard(state, card.ControllerId, "Gideon's Memorial"))
                power += 1;
            if (card.TimesAttackedThisTurn > 0 && Effects.MultiverseCompletionPermanentRules.ControlsCard(state, card.ControllerId, "Moraug, Fury of Akoum"))
                power += card.TimesAttackedThisTurn;
            foreach (var attId in card.Attachments)
            {
                if (!state.Cards.TryGetValue(attId, out var att) || att.CurrentZone != Zone.Battlefield) continue;
                var (ap, at, _) = Effects.AuraRules.GetAuraModifiers(att);
                var (np, nt) = Effects.NekoWaifuPermanentRules.GetAttachmentBonus(card, att);
                power += ap + np;
                toughness += at + nt;
            }
            foreach (var buff in context.StaticBuffs)
            {
                if (buff.ControllerId != card.ControllerId || buff.AttackingOnly) continue;
                power += buff.PowerDelta;
                toughness += buff.ToughnessDelta;
            }
            var (selfPower, selfToughness) = ProsperStaticRules.GetSelfStatBonus(state, card);
            var (belloPower, belloToughness) = BelloStaticRules.GetSelfStatBonus(state, card);
            power += selfPower + belloPower;
            toughness += selfToughness + belloToughness;
        }

        return (power, toughness);
    }

    private static IEnumerable<string> GetAttachmentKeywords(GameState state, CardInstance card)
    {
        foreach (var attachmentId in card.Attachments)
        {
            if (!state.Cards.TryGetValue(attachmentId, out var attachment) || attachment.CurrentZone != Zone.Battlefield) continue;
            if (AttachmentKeywordRegistry.TryGetValue(attachment.Definition.Name, out var granted))
                foreach (var kw in granted) yield return kw;
            foreach (var kw in Effects.AuraRules.GetAuraModifiers(attachment).Keywords) yield return kw;
        }
    }

    private static string BuildEffectiveTypeLine(CardInstance card, List<string> types, List<string> subtypes)
    {
        var baseTypes = CardFaceHelper.GetTypes(card);
        var baseSubtypes = CardFaceHelper.GetSubtypes(card);
        if (types.Count == baseTypes.Count && subtypes.Count == baseSubtypes.Count)
        {
            return CardFaceHelper.GetTypeLine(card);
        }

        var supertypes = CardFaceHelper.GetSupertypes(card);
        var left = string.Join(" ", supertypes.Concat(types));
        return subtypes.Count == 0 ? left : $"{left} — {string.Join(" ", subtypes)}";
    }

    private static void AddUnique(List<string> items, string value)
    {
        if (!items.Any(existing => existing.Equals(value, StringComparison.OrdinalIgnoreCase))) items.Add(value);
    }
}

public sealed record EffectiveCharacteristics(
    IReadOnlyList<string> Types,
    IReadOnlyList<string> Subtypes,
    IReadOnlyList<string> Keywords,
    int Power,
    int Toughness,
    string TypeLine,
    bool IsCreature,
    IReadOnlyList<int>? AffectingSourceIds = null);
