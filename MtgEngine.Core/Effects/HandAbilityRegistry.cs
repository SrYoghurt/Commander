using System.Text.RegularExpressions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Registro de habilidades activadas desde la mano con coste de descarte (Cycling, Typecycling, Channel).
/// </summary>
public static partial class HandAbilityRegistry
{
    private static readonly HashSet<string> BasicLandSubtypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "Plains", "Island", "Swamp", "Mountain", "Forest"
    };

    [GeneratedRegex(@"Basic landcycling\s+(\{[^\r\n\(\)]+\})", RegexOptions.IgnoreCase)]
    private static partial Regex BasicLandcyclingRegex();

    [GeneratedRegex(@"(?<type>[A-Za-z]+)cycling\s+(?<cost>\{[^\r\n\(\)]+\})", RegexOptions.IgnoreCase)]
    private static partial Regex TypecyclingRegex();

    [GeneratedRegex(@"(?<![A-Za-z])Cycling\s+(\{[^\r\n\(\)]+\})", RegexOptions.IgnoreCase)]
    private static partial Regex CyclingRegex();

    public static IReadOnlyList<ActivatedAbilityDefinition> GetAbilities(CardDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (definition.Name.Equals("Boseiju, Who Endures", StringComparison.OrdinalIgnoreCase))
        {
            return [BuildBoseijuChannel()];
        }

        if (definition.Name.Equals("Otawara, Soaring City", StringComparison.OrdinalIgnoreCase))
        {
            return [BuildOtawaraChannel()];
        }

        if (definition.Name.Equals("Elvish Spirit Guide", StringComparison.OrdinalIgnoreCase))
        {
            return [new ActivatedAbilityDefinition(0, "Exiliar de mano: +{G}", IsManaAbility: true, ExileSelf: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, Mana.ManaColor.Green, 1, e))];
        }

        if (definition.Name.Equals("Simian Spirit Guide", StringComparison.OrdinalIgnoreCase))
        {
            return [new ActivatedAbilityDefinition(0, "Exiliar de mano: +{R}", IsManaAbility: true, ExileSelf: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, Mana.ManaColor.Red, 1, e))];
        }

        if (definition.Name.Equals("Gideon's Memorial", StringComparison.OrdinalIgnoreCase))
        {
            return [new ActivatedAbilityDefinition(0, "{1}{W}, Descartar: 4 daño a criatura atacante o bloqueadora",
                ManaCost: "{1}{W}", TargetKind: TargetKind.AttackingOrBlockingCreature,
                Resolve: (s, i, _, e) => InteractionEffectHandlers.DamageTarget(s, i, 4, e))];
        }

        if (definition.Name.Equals("Magma Opus", StringComparison.OrdinalIgnoreCase))
        {
            return [new ActivatedAbilityDefinition(0, "{U/R}{U/R}, Descartar: Crear ficha Treasure",
                ManaCost: "{U/R}{U/R}",
                Resolve: (s, i, _, e) => ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Treasure", 0, 0, e, "Artifact Token — Treasure"))];
        }

        if (definition.Name.Equals("Rousing Refrain", StringComparison.OrdinalIgnoreCase))
        {
            return [new ActivatedAbilityDefinition(0, "Suspend 3 — {1}{R}: Exiliar con 3 contadores Time",
                ManaCost: "{1}{R}", ExileSelf: true, SorcerySpeedOnly: true,
                Resolve: (s, i, _, e) => { if (s.Cards.TryGetValue(i.SourceInstanceId, out var c)) PermanentLifecycleHelper.AddCounters(c, i.ControllerId, CounterType.Time, 3, e); })];
        }

        var list = new List<ActivatedAbilityDefinition>();
        if (TryBuildCycling(definition, out var cycling))
        {
            list.Add(cycling);
        }

        return list;
    }

    public static ActivatedAbilityDefinition? GetAbility(CardDefinition definition, int abilityIndex) =>
        GetAbilities(definition).FirstOrDefault(a => a.Index == abilityIndex);

    public static int GetGenericCostReduction(GameState state, int playerId, CardDefinition definition)
    {
        if (!definition.Name.Equals("Boseiju, Who Endures", StringComparison.OrdinalIgnoreCase)
            && !definition.Name.Equals("Otawara, Soaring City", StringComparison.OrdinalIgnoreCase))
        {
            return 0;
        }

        return state.Battlefield.Count(id =>
        {
            var c = state.GetCard(id);
            return c.ControllerId == playerId
                && CardTypeHelper.IsCreature(c.Definition)
                && CardTypeHelper.IsLegendary(c.Definition);
        });
    }

    public static string? ValidateTarget(GameState state, int activatorId, CardDefinition definition, int targetId)
    {
        if (!definition.Name.Equals("Boseiju, Who Endures", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (!state.Cards.TryGetValue(targetId, out var target) || target.CurrentZone != Zone.Battlefield)
        {
            return "El objetivo debe estar en el campo de batalla.";
        }

        if (target.ControllerId == activatorId)
        {
            return "Boseiju solo puede hacer objetivo a un permanente que controle un oponente.";
        }

        var validType = CardTypeHelper.HasType(target.Definition, "Artifact")
            || CardTypeHelper.HasType(target.Definition, "Enchantment")
            || (CardTypeHelper.IsLand(target.Definition) && !target.Definition.Supertypes.Any(s => s.Equals("Basic", StringComparison.OrdinalIgnoreCase)));
        return validType ? null : "Boseiju requiere un artefacto, encantamiento o tierra no básica de un oponente.";
    }

    public static bool TryResolve(GameState state, StackItem item, CardDefinition definition, List<GameEvent> events)
    {
        if (item.AbilityIndex is not int index) return false;
        var ability = GetAbility(definition, index);
        if (ability?.Resolve is null) return false;

        if (ability.TargetKind != TargetKind.None
            && (item.TargetIds.Count == 0
                || !SpellTargetValidator.IsTargetStillLegal(state, item.ControllerId, ability.TargetKind, item.TargetIds[0])))
        {
            return true;
        }

        ability.Resolve(state, item, null, events);
        return true;
    }

    private static bool TryBuildCycling(CardDefinition definition, out ActivatedAbilityDefinition ability)
    {
        ability = null!;
        if (string.IsNullOrWhiteSpace(definition.OracleText)) return false;

        var basicMatch = BasicLandcyclingRegex().Match(definition.OracleText);
        if (basicMatch.Success)
        {
            var cost = basicMatch.Groups[1].Value.Trim();
            ability = new ActivatedAbilityDefinition(0, $"Basic landcycling {cost}: Buscar básica a mano", ManaCost: cost,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 0, 1, false, null, e, definition.Name));
            return true;
        }

        var typeMatch = TypecyclingRegex().Match(definition.OracleText);
        if (typeMatch.Success)
        {
            ability = BuildTypecyclingAbility(definition.Name, typeMatch.Groups["type"].Value.Trim(), typeMatch.Groups["cost"].Value.Trim());
            return true;
        }

        var cycMatch = CyclingRegex().Match(definition.OracleText);
        if (!cycMatch.Success) return false;
        var cycCost = cycMatch.Groups[1].Value.Trim();
        ability = new ActivatedAbilityDefinition(0, $"Cycling {cycCost}: Descartar y robar 1", ManaCost: cycCost,
            Resolve: (s, i, _, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e));
        return true;
    }

    private static ActivatedAbilityDefinition BuildTypecyclingAbility(string cardName, string rawType, string cost)
    {
        if (rawType.Equals("Land", StringComparison.OrdinalIgnoreCase))
        {
            return new(0, $"Landcycling {cost}: Buscar tierra a mano", ManaCost: cost,
                Resolve: (s, i, _, e) => LibrarySearchManager.QueueSearch(
                    s, i.ControllerId, cardName, "Elige hasta 1 tierra cualquiera (va a tu mano)",
                    LibrarySearchFilterKind.AnyLand, LibrarySearchDestination.Hand, 1, e));
        }

        if (BasicLandSubtypes.Contains(rawType))
        {
            return new(0, $"{rawType}cycling {cost}: Buscar {rawType} a mano", ManaCost: cost,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 0, 1, false, [rawType], e, cardName));
        }

        return new(0, $"{rawType}cycling {cost}: Buscar {rawType} a mano", ManaCost: cost,
            Resolve: (s, i, _, e) => LibrarySearchManager.QueueSearch(
                s, i.ControllerId, cardName, $"Elige hasta 1 carta con subtipo {rawType} (va a tu mano)",
                LibrarySearchFilterKind.CardWithSubtype, LibrarySearchDestination.Hand, 1, e, allowedSubtypes: [rawType]));
    }

    private static ActivatedAbilityDefinition BuildBoseijuChannel() =>
        new(0, "Channel {1}{G}, Descartar: Destruir art./enc./tierra no básica", ManaCost: "{1}{G}", TargetKind: TargetKind.Permanent,
            Resolve: (s, i, _, e) =>
            {
                if (i.TargetIds.Count == 0 || !s.Cards.TryGetValue(i.TargetIds[0], out var target)) return;
                var oppId = target.ControllerId;
                InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e);
                ResourceEffectHandlers.RampLands(s, oppId, 1, 0, entersTapped: false, ["Plains", "Island", "Swamp", "Mountain", "Forest"], e, "Boseiju, Who Endures");
            });

    private static ActivatedAbilityDefinition BuildOtawaraChannel() =>
        new(0, "Channel {3}{U}, Descartar: Devolver permanente no-tierra a mano", ManaCost: "{3}{U}", TargetKind: TargetKind.NonlandPermanent,
            Resolve: (s, i, _, e) => DeckSpellHandlers.BounceTarget(s, i, 0, e));
}
