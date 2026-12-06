using MtgEngine.Core.Cards;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Calcula reemplazos de daño activos en mesa según CR 616.1 (multiplicadores antes que aditivos)
/// mediante registro declarativo por permanente.
/// </summary>
public static class DamageReplacementCalculator
{
    private sealed record DamageContext(
        GameState State,
        CardInstance Source,
        bool IsCombatDamage,
        bool IsOpponentSide,
        bool TargetIsPlayer,
        bool IsCreatureSource,
        bool IsRedSource);

    private delegate (int Multiplier, int Additive) DamageModifierRule(CardInstance permanent, DamageContext ctx);

    private static readonly Dictionary<string, DamageModifierRule> ModifierRules = new(StringComparer.OrdinalIgnoreCase)
    {
        ["City on Fire"] = (_, _) => (3, 0),
        ["Gratuitous Violence"] = (_, ctx) => (ctx.IsCreatureSource ? 2 : 1, 0),
        ["Solphim, Mayhem Dominus"] = (_, ctx) => (!ctx.IsCombatDamage && ctx.IsOpponentSide ? 2 : 1, 0),
        ["Collective Inferno"] = (perm, ctx) => (MatchesChosenCreatureType(perm, ctx) ? 2 : 1, 0),
        ["Torbran, Thane of Red Fell"] = (_, ctx) => (1, ctx.IsRedSource && ctx.IsOpponentSide ? 2 : 0),
        ["Fated Firepower"] = (perm, ctx) => (1, ctx.IsOpponentSide ? perm.Counters.GetValueOrDefault(CounterType.Fire, 0) : 0),
        ["Trance Kuja, Fate Defied"] = (_, ctx) => (HasSourceSubtype(ctx, "Wizard") ? 2 : 1, 0),
        ["Kuja, Genome Sorcerer // Trance Kuja, Fate Defied"] = (perm, ctx) => (perm.IsTransformed && HasSourceSubtype(ctx, "Wizard") ? 2 : 1, 0),
        ["The Rollercrusher Ride"] = (_, ctx) => (!ctx.IsCombatDamage && StaticPermissionRules.HasDelirium(ctx.State, ctx.Source.ControllerId) ? 2 : 1, 0),
        ["Tomik, Izzet Sparkmage"] = (_, ctx) => (1, !ctx.IsCombatDamage && ctx.IsOpponentSide ? 1 : 0),
        ["Spiked Corridor // Torture Pit"] = (perm, ctx) => (1, perm.RightDoorUnlocked && !ctx.IsCombatDamage && ctx.IsOpponentSide && ctx.TargetIsPlayer ? 2 : 0),
        ["Torture Pit"] = (_, ctx) => (1, !ctx.IsCombatDamage && ctx.IsOpponentSide && ctx.TargetIsPlayer ? 2 : 0)
    };

    public static int ComputeModifiedDamage(
        GameState state,
        CardInstance? source,
        int targetControllerOrPlayerId,
        int baseAmount,
        bool isCombatDamage,
        bool targetIsPlayer = false)
    {
        if (baseAmount <= 0 || source is null) return baseAmount;

        var ctx = new DamageContext(
            state,
            source,
            isCombatDamage,
            IsOpponentSide: targetControllerOrPlayerId != source.ControllerId,
            TargetIsPlayer: targetIsPlayer,
            IsCreatureSource: CardCharacteristicEvaluator.IsCreature(state, source),
            IsRedSource: IsRedCard(source.Definition));

        var multiplier = 1;
        var additive = 0;

        foreach (var permanentId in state.Battlefield)
        {
            var perm = state.GetCard(permanentId);
            if (perm.ControllerId != source.ControllerId) continue;
            if (!ModifierRules.TryGetValue(CardFaceHelper.GetName(perm), out var rule)) continue;

            var (mult, add) = rule(perm, ctx);
            multiplier *= mult;
            additive += add;
        }

        // CR 616.1: el jugador afectado ordena reemplazos; multiplicadores antes que aditivos minimizan el daño recibido.
        return (baseAmount * multiplier) + additive;
    }

    public static bool IsRedCard(CardDefinition definition) => CardTypeHelper.HasColor(definition, "R");

    private static bool MatchesChosenCreatureType(CardInstance perm, DamageContext ctx) =>
        !string.IsNullOrWhiteSpace(perm.ChosenCreatureType) && HasSourceSubtype(ctx, perm.ChosenCreatureType);

    private static bool HasSourceSubtype(DamageContext ctx, string subtype) =>
        CardCharacteristicEvaluator.GetEffectiveSubtypes(ctx.State, ctx.Source)
            .Any(st => st.Equals(subtype, StringComparison.OrdinalIgnoreCase));
}
