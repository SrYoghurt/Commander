using System.Text.RegularExpressions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Reglas declarativas para Auras (CR 303.4, CR 704.5m): objetivo de lanzamiento, anexado,
/// modificadores en Capas 6/7c y validación de permanencia en el campo de batalla.
/// </summary>
public static partial class AuraRules
{
    [GeneratedRegex(@"(?:Enchanted|Equipped)\s+\w+\s+gets\s+([+-]\d+)/([+-]\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex StatBonusRegex();

    private static readonly string[] GrantableKeywords =
    [
        "Flying", "First Strike", "Double Strike", "Deathtouch", "Haste", "Hexproof",
        "Indestructible", "Lifelink", "Menace", "Reach", "Trample", "Vigilance", "Shroud"
    ];

    public static bool IsAura(CardDefinition definition) =>
        definition.Subtypes.Any(st => st.Equals("Aura", StringComparison.OrdinalIgnoreCase));

    public static bool IsAura(CardInstance card) => IsAura(card.Definition) || card.HasBecomeAura;

    public static bool IsGraveyardCreatureAura(CardDefinition definition) =>
        IsAura(definition)
        && definition.OracleText.Contains("Enchant creature card in a graveyard", StringComparison.OrdinalIgnoreCase);

    public static bool IsGraveyardCreatureAura(CardInstance card) =>
        IsGraveyardCreatureAura(card.Definition) || card.HasBecomeAura;

    public static bool ReturnsEnchantedCreatureTapped(CardDefinition definition) =>
        IsGraveyardCreatureAura(definition)
        && NormalizeOracleText(definition.OracleText)
            .Contains("onto the battlefield tapped under your control", StringComparison.OrdinalIgnoreCase);

    public static bool PreventsEnchantedCreatureUntap(CardDefinition definition) =>
        IsGraveyardCreatureAura(definition)
        && NormalizeOracleText(definition.OracleText)
            .Contains("doesn't untap during its controller's untap step", StringComparison.OrdinalIgnoreCase);

    public static bool HasOptionalUpkeepUntap(CardDefinition definition)
    {
        var oracle = NormalizeOracleText(definition.OracleText);
        return IsGraveyardCreatureAura(definition)
            && oracle.Contains("At the beginning of the upkeep of enchanted creature's controller", StringComparison.OrdinalIgnoreCase)
            && oracle.Contains("may pay {1}{B}", StringComparison.OrdinalIgnoreCase)
            && oracle.Contains("untap that creature", StringComparison.OrdinalIgnoreCase);
    }

    public static bool PreventsUntap(GameState state, CardInstance creature)
    {
        if (creature.CurrentZone != Zone.Battlefield) return false;
        foreach (var attachmentId in creature.Attachments)
        {
            if (!state.Cards.TryGetValue(attachmentId, out var aura)
                || aura.CurrentZone != Zone.Battlefield
                || aura.AttachedToId != creature.InstanceId
                || !PreventsEnchantedCreatureUntap(aura.Definition)) continue;
            return true;
        }

        return false;
    }

    public static TargetKind GetEnchantTargetKind(CardDefinition definition)
    {
        if (!IsAura(definition)) return TargetKind.None;
        var oracle = definition.OracleText;
        if (oracle.Contains("Enchant creature card in a graveyard", StringComparison.OrdinalIgnoreCase))
            return TargetKind.CreatureInGraveyard;
        if (oracle.Contains("Enchant Forest", StringComparison.OrdinalIgnoreCase)
            || oracle.Contains("Enchant land", StringComparison.OrdinalIgnoreCase))
            return TargetKind.Land;
        if (oracle.Contains("Enchant artifact", StringComparison.OrdinalIgnoreCase))
            return TargetKind.Artifact;
        if (oracle.Contains("Enchant creature", StringComparison.OrdinalIgnoreCase))
            return TargetKind.Creature;
        return TargetKind.Permanent;
    }

    public static string? ValidateAuraCastTarget(
        GameState state, int casterId, CardDefinition auraDef, IReadOnlyList<int>? targetIds)
    {
        if (!IsAura(auraDef)) return null;
        var kind = GetEnchantTargetKind(auraDef);
        var err = SpellTargetValidator.Validate(state, casterId, kind, auraDef.Name, targetIds);
        if (err is not null || targetIds is null || targetIds.Count == 0) return err;

        if (auraDef.OracleText.Contains("Enchant creature an opponent controls", StringComparison.OrdinalIgnoreCase)
            && state.GetCard(targetIds[0]).ControllerId == casterId)
            return $"{auraDef.Name} solo puede encantar una criatura controlada por un oponente.";

        if (auraDef.OracleText.Contains("Enchant Forest", StringComparison.OrdinalIgnoreCase))
        {
            var target = state.GetCard(targetIds[0]);
            var isForest = CardCharacteristicEvaluator.GetEffectiveSubtypes(state, target)
                .Any(st => st.Equals("Forest", StringComparison.OrdinalIgnoreCase));
            if (!isForest) return $"{auraDef.Name} solo puede encantar un Forest.";
        }

        return null;
    }

    public static bool CanStayAttachedTo(GameState state, CardInstance aura, CardInstance host)
    {
        if (host.CurrentZone != Zone.Battlefield) return false;
        if (IsGraveyardCreatureAura(aura)) return CardCharacteristicEvaluator.IsCreature(state, host);

        var oracle = aura.Definition.OracleText;
        if (oracle.Contains("Enchant Forest", StringComparison.OrdinalIgnoreCase))
            return CardCharacteristicEvaluator.GetEffectiveSubtypes(state, host)
                .Any(st => st.Equals("Forest", StringComparison.OrdinalIgnoreCase));
        if (oracle.Contains("Enchant land", StringComparison.OrdinalIgnoreCase)) return CardFaceHelper.IsLand(host);
        if (oracle.Contains("Enchant artifact", StringComparison.OrdinalIgnoreCase)) return CardFaceHelper.HasType(host, "Artifact");
        if (oracle.Contains("Enchant creature an opponent controls", StringComparison.OrdinalIgnoreCase))
            return CardCharacteristicEvaluator.IsCreature(state, host) && host.ControllerId != aura.ControllerId;
        if (oracle.Contains("Enchant creature", StringComparison.OrdinalIgnoreCase)) return CardCharacteristicEvaluator.IsCreature(state, host);
        return true;
    }

    /// <summary>
    /// Resuelve un hechizo de Aura desde la pila (CR 303.4d / CR 608.2b):
    /// si el objetivo es ilegal, el Aura va al cementerio; si es legal, entra anexada.
    /// </summary>
    public static void ResolveAuraSpell(GameState state, StackItem topItem, CardInstance aura, List<GameEvent> events)
    {
        if (ValidateAuraCastTarget(state, topItem.ControllerId, aura.Definition, topItem.TargetIds) is not null)
        {
            var destination = topItem.GetZoneWhenLeavingStack(Zone.Graveyard);
            state.MoveCardZone(aura.InstanceId, destination);
            events.Add(new ZoneChangedEvent(aura.InstanceId, Zone.Stack, destination));
            return;
        }

        var targetId = topItem.TargetIds[0];
        state.MoveCardZone(aura.InstanceId, Zone.Battlefield);
        aura.ControllerId = topItem.ControllerId;
        events.Add(new ZoneChangedEvent(aura.InstanceId, Zone.Stack, Zone.Battlefield));
        events.Add(new PermanentEnteredBattlefieldEvent(aura.InstanceId, aura.Definition.Name, aura.ControllerId, false));

        if (IsGraveyardCreatureAura(aura.Definition))
        {
            if (!PermanentLifecycleHelper.ReturnCardFromGraveyardToBattlefield(
                    state, targetId, topItem.ControllerId, ReturnsEnchantedCreatureTapped(aura.Definition), events))
                return;
        }

        PermanentLifecycleHelper.AttachEquipment(state, aura.InstanceId, targetId, events);
    }

    public static (int PowerDelta, int ToughnessDelta, IReadOnlyList<string> Keywords) GetAuraModifiers(CardInstance attachment)
    {
        if (!IsAura(attachment.Definition)
            && !attachment.Definition.Subtypes.Any(subtype => subtype.Equals("Equipment", StringComparison.OrdinalIgnoreCase)))
            return (0, 0, []);
        var oracle = attachment.Definition.OracleText;
        var pow = 0;
        var tgh = 0;
        var m = StatBonusRegex().Match(oracle);
        if (m.Success && int.TryParse(m.Groups[1].Value, out var p) && int.TryParse(m.Groups[2].Value, out var t))
        {
            pow = p;
            tgh = t;
        }

        var kws = new List<string>();
        var lower = oracle.ToLowerInvariant();
        if (lower.Contains("has ") || lower.Contains("gains "))
        {
            foreach (var kw in GrantableKeywords)
            {
                if (lower.Contains(kw.ToLowerInvariant())) kws.Add(kw);
            }
        }

        return (pow, tgh, kws);
    }

    private static string NormalizeOracleText(string oracleText) => oracleText.Replace('’', '\'');
}
