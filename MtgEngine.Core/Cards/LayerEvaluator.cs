using MtgEngine.Core.State;

namespace MtgEngine.Core.Cards;

/// <summary>
/// Evaluador puro por capas (CR 613: Capa 4 tipos, Capa 6 habilidades, Capa 7 fuerza/resistencia).
/// </summary>
public static class LayerEvaluator
{
    private static readonly string[] BasicLandSubtypes = ["Plains", "Island", "Swamp", "Mountain", "Forest"];

    public static EffectiveCharacteristics Evaluate(
        GameState state,
        CardInstance card,
        BattlefieldLayerContext? context = null)
    {
        context ??= BattlefieldLayerContext.Create(state);
        var types = new List<string>(CardFaceHelper.GetTypes(card));
        var subtypes = new List<string>(CardFaceHelper.GetSubtypes(card));
        var keywords = new List<string>(CardFaceHelper.GetKeywords(card));

        // Capa 4: Cambios de tipo y subtipo (tierras y animación condicional tipo Bello)
        ApplyLandSubtypes(context, card, types, subtypes);
        var belloAnimated = IsBelloAnimated(context, card);
        if (belloAnimated)
        {
            AddUnique(types, "Creature");
            AddUnique(subtypes, "Elemental");
        }

        var isCreature = types.Any(t => t.Equals("Creature", StringComparison.OrdinalIgnoreCase));

        // Capa 6: Concesión de habilidades (EOT, equipos, estáticos globales y Bello)
        ApplyKeywords(state, context, card, isCreature, belloAnimated, keywords);

        // Capa 7 (7b fijadores base -> 7c contadores, EOT y buffs estáticos)
        var (power, toughness) = EvaluatePowerToughness(context, card, isCreature, belloAnimated);
        var typeLine = BuildEffectiveTypeLine(card, types, subtypes);

        return new EffectiveCharacteristics(types, subtypes, keywords, power, toughness, typeLine, isCreature);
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
        List<string> keywords)
    {
        foreach (var kw in card.UntilEndOfTurnKeywords) AddUnique(keywords, kw);
        foreach (var kw in GetAttachmentKeywords(state, card)) AddUnique(keywords, kw);
        if (belloAnimated)
        {
            AddUnique(keywords, "Indestructible");
            AddUnique(keywords, "Haste");
        }

        if (card.CurrentZone != Zone.Battlefield || !isCreature) return;
        var isAttacking = state.Combat.AttackerToDefender.ContainsKey(card.InstanceId);
        foreach (var buff in context.StaticBuffs)
        {
            if (buff.ControllerId != card.ControllerId || (buff.AttackingOnly && !isAttacking)) continue;
            foreach (var kw in buff.Keywords) AddUnique(keywords, kw);
        }
    }

    private static (int Power, int Toughness) EvaluatePowerToughness(
        BattlefieldLayerContext context,
        CardInstance card,
        bool isCreature,
        bool belloAnimated)
    {
        var basePower = belloAnimated ? 4 : ParseStat(CardFaceHelper.GetBasePower(card));
        var baseToughness = belloAnimated ? 4 : ParseStat(CardFaceHelper.GetBaseToughness(card));
        var plus = card.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne, 0);
        var minus = card.Counters.GetValueOrDefault(CounterType.MinusOneMinusOne, 0);
        var power = basePower + plus - minus + card.UntilEndOfTurnPowerBonus;
        var toughness = baseToughness + plus - minus + card.UntilEndOfTurnToughnessBonus;

        if (card.CurrentZone == Zone.Battlefield && isCreature)
        {
            foreach (var buff in context.StaticBuffs)
            {
                if (buff.ControllerId != card.ControllerId || buff.AttackingOnly) continue;
                power += buff.PowerDelta;
                toughness += buff.ToughnessDelta;
            }
        }

        return (power, toughness);
    }

    private static IEnumerable<string> GetAttachmentKeywords(GameState state, CardInstance card)
    {
        foreach (var attachmentId in card.Attachments)
        {
            if (!state.Cards.TryGetValue(attachmentId, out var attachment) || attachment.CurrentZone != Zone.Battlefield) continue;
            if (attachment.Definition.Name.Equals("Swiftfoot Boots", StringComparison.OrdinalIgnoreCase))
            { yield return "Hexproof"; yield return "Haste"; }
            else if (attachment.Definition.Name.Equals("Lightning Greaves", StringComparison.OrdinalIgnoreCase))
            { yield return "Shroud"; yield return "Haste"; }
            else if (attachment.Definition.Name.Equals("Basilisk Collar", StringComparison.OrdinalIgnoreCase))
            { yield return "Deathtouch"; yield return "Lifelink"; }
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

    private static int ParseStat(string? value) => int.TryParse(value, out var parsed) ? parsed : 0;
}

public sealed record EffectiveCharacteristics(
    IReadOnlyList<string> Types,
    IReadOnlyList<string> Subtypes,
    IReadOnlyList<string> Keywords,
    int Power,
    int Toughness,
    string TypeLine,
    bool IsCreature);
