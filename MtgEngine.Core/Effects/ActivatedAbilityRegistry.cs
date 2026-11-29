using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Registro centralizado de habilidades activadas no-maná (y maná con sacrificio) para permanentes en mesa.
/// </summary>
public static class ActivatedAbilityRegistry
{
    private static readonly Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> Registry = BuildRegistry();

    public static IReadOnlyList<ActivatedAbilityDefinition> GetAbilities(CardDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (Registry.TryGetValue(definition.Name, out var list))
        {
            return list;
        }

        return PlaneswalkerAndEquipHandlers.TryGetEquipAbility(definition, out var equip)
            ? [equip]
            : [];
    }

    public static ActivatedAbilityDefinition? GetAbility(CardDefinition definition, int abilityIndex)
    {
        var abilities = GetAbilities(definition);
        return abilities.FirstOrDefault(a => a.Index == abilityIndex);
    }

    public static bool TryResolve(
        GameState state,
        StackItem item,
        CardDefinition definition,
        ManaColor? manaChoice,
        List<GameEvent> events)
    {
        if (item.AbilityIndex is not int index)
        {
            return false;
        }

        var ability = GetAbility(definition, index);
        if (ability?.Resolve is null)
        {
            return false;
        }

        if (ability.TargetKind != TargetKind.None
            && (item.TargetIds.Count == 0
                || !SpellTargetValidator.IsTargetStillLegal(state, item.ControllerId, ability.TargetKind, item.TargetIds[0])))
        {
            return true;
        }

        ability.Resolve(state, item, manaChoice, events);
        return true;
    }

    private static Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> BuildRegistry()
    {
        var map = new Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>>(StringComparer.OrdinalIgnoreCase);

        RegisterFetchlands(map);
        RegisterPlaneswalkers(map);
        RegisterArtifactsAndTokens(map);
        RegisterUtilityLands(map);
        CreatureAbilityRegistry.Register(map);
        return map;
    }

    private static void RegisterFetchlands(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Bloodstained Mire"] = [FetchAbility("{T}, Pagar 1 vida, Sacrificar: Buscar Swamp/Mountain", 1, ["Swamp", "Mountain"])];
        map["Polluted Delta"] = [FetchAbility("{T}, Pagar 1 vida, Sacrificar: Buscar Island/Swamp", 1, ["Island", "Swamp"])];
        map["Verdant Catacombs"] = [FetchAbility("{T}, Pagar 1 vida, Sacrificar: Buscar Swamp/Forest", 1, ["Swamp", "Forest"])];
        map["Wooded Foothills"] = [FetchAbility("{T}, Pagar 1 vida, Sacrificar: Buscar Mountain/Forest", 1, ["Mountain", "Forest"])];
        map["Flooded Strand"] = [FetchAbility("{T}, Pagar 1 vida, Sacrificar: Buscar Plains/Island", 1, ["Plains", "Island"])];
        map["Rocky Tar Pit"] = [FetchAbility("{T}, Sacrificar: Buscar Swamp/Mountain", 0, ["Swamp", "Mountain"])];
        map["Mountain Valley"] = [FetchAbility("{T}, Sacrificar: Buscar Mountain/Forest", 0, ["Mountain", "Forest"])];

        map["Fabled Passage"] =
        [
            new ActivatedAbilityDefinition(
                0,
                "{T}, Sacrificar: Buscar tierra básica",
                RequiresTap: true,
                SacrificeSelf: true,
                Resolve: (s, i, _, e) =>
                {
                    var landCount = s.Battlefield.Count(id =>
                    {
                        var c = s.GetCard(id);
                        return c.ControllerId == i.ControllerId && CardTypeHelper.IsLand(c.Definition);
                    });
                    ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, entersTapped: landCount < 4, null, e);
                })
        ];

        map["Escape Tunnel"] =
        [
            new ActivatedAbilityDefinition(
                0,
                "{T}, Sacrificar: Buscar tierra básica girada",
                RequiresTap: true,
                SacrificeSelf: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, entersTapped: true, null, e)),
            new ActivatedAbilityDefinition(
                1,
                "{T}, Sacrificar: Criatura fuerza <= 2 imbloqueable",
                RequiresTap: true,
                SacrificeSelf: true,
                TargetKind: TargetKind.Creature,
                Resolve: (_, _, _, _) => { })
        ];
    }

    private static void RegisterPlaneswalkers(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Lord Windgrace"] =
        [
            new ActivatedAbilityDefinition(0, "+2: Descartar 1, robar 1 (2 si tierra)", LoyaltyDelta: 2, SorcerySpeedOnly: true, Resolve: PlaneswalkerAndEquipHandlers.ResolveWindgracePlusTwo),
            new ActivatedAbilityDefinition(1, "-3: Devolver hasta 2 tierras del cementerio", LoyaltyDelta: -3, SorcerySpeedOnly: true, Resolve: PlaneswalkerAndEquipHandlers.ResolveWindgraceMinusThree),
            new ActivatedAbilityDefinition(2, "-11: Destruir 6 no-tierras + 6 Cat 2/2", LoyaltyDelta: -11, SorcerySpeedOnly: true, Resolve: PlaneswalkerAndEquipHandlers.ResolveWindgraceUltimate)
        ];

        map["Nissa, Vital Force"] =
        [
            new ActivatedAbilityDefinition(0, "+1: Enderezar tierra (5/5 Elemental)", LoyaltyDelta: 1, SorcerySpeedOnly: true, TargetKind: TargetKind.ControlledLand, Resolve: (s, i, _, e) =>
            {
                if (i.TargetIds.Count == 0) return;
                var land = s.GetCard(i.TargetIds[0]);
                land.IsTapped = false;
                land.UntilEndOfTurnPowerBonus += 5;
                land.UntilEndOfTurnToughnessBonus += 5;
                land.UntilEndOfTurnKeywords.Add("Haste");
                e.Add(new PermanentTappedEvent(land.InstanceId, false));
            }),
            new ActivatedAbilityDefinition(1, "-3: Devolver carta del cementerio a mano", LoyaltyDelta: -3, SorcerySpeedOnly: true, Resolve: (s, i, _, e) =>
            {
                var gy = s.GetPlayer(i.ControllerId).Graveyard;
                if (gy.Count == 0) return;
                var cardId = gy[^1];
                s.MoveCardZone(cardId, Zone.Hand);
                e.Add(new ZoneChangedEvent(cardId, Zone.Graveyard, Zone.Hand));
            })
        ];

        map["Wrenn and Seven"] =
        [
            new ActivatedAbilityDefinition(0, "+1: Revelar 4, tierras a mano", LoyaltyDelta: 1, SorcerySpeedOnly: true, Resolve: PlaneswalkerAndEquipHandlers.ResolveWrennPlusOne),
            new ActivatedAbilityDefinition(1, "0: Tierras de mano al campo giradas", LoyaltyDelta: 0, SorcerySpeedOnly: true, Resolve: PlaneswalkerAndEquipHandlers.ResolveWrennZero),
            new ActivatedAbilityDefinition(2, "-3: Crear Treefolk X/X Reach", LoyaltyDelta: -3, SorcerySpeedOnly: true, Resolve: (s, i, _, e) =>
            {
                var lands = s.Battlefield.Count(id => s.GetCard(id).ControllerId == i.ControllerId && CardTypeHelper.IsLand(s.GetCard(id).Definition));
                ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Treefolk", lands, lands, e);
            })
        ];
    }

    private static void RegisterArtifactsAndTokens(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Treasure"] =
        [
            new ActivatedAbilityDefinition(0, "{T}, Sacrificar: +1 maná", RequiresTap: true, SacrificeSelf: true, IsManaAbility: true, RequiresManaColorChoice: true,
                Resolve: (s, i, choice, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, choice ?? ManaColor.Green, 1, e))
        ];

        map["Food"] =
        [
            new ActivatedAbilityDefinition(0, "{2}, {T}, Sacrificar: +3 vidas", ManaCost: "{2}", RequiresTap: true, SacrificeSelf: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.AdjustLife(s.GetPlayer(i.ControllerId), 3, e))
        ];

        map["Clue"] =
        [
            new ActivatedAbilityDefinition(0, "{2}, Sacrificar: Robar 1 carta", ManaCost: "{2}", SacrificeSelf: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))
        ];

        map["Lander"] =
        [
            new ActivatedAbilityDefinition(0, "{2}, {T}, Sacrificar: Buscar básica girada", ManaCost: "{2}", RequiresTap: true, SacrificeSelf: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, entersTapped: true, null, e))
        ];

        map["Eldrazi Spawn"] =
        [
            new ActivatedAbilityDefinition(0, "Sacrificar: +1 {C}", SacrificeSelf: true, IsManaAbility: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Colorless, 1, e))
        ];

        map["Commander's Sphere"] = [new ActivatedAbilityDefinition(0, "Sacrificar: Robar 1 carta", SacrificeSelf: true, Resolve: (s, i, _, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))];
        map["Mind Stone"] = [new ActivatedAbilityDefinition(0, "{1}, {T}, Sacrificar: Robar 1 carta", ManaCost: "{1}", RequiresTap: true, SacrificeSelf: true, Resolve: (s, i, _, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))];
        map["Wayfarer's Bauble"] = [new ActivatedAbilityDefinition(0, "{2}, {T}, Sacrificar: Buscar básica girada", ManaCost: "{2}", RequiresTap: true, SacrificeSelf: true, Resolve: (s, i, _, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, entersTapped: true, null, e))];
        map["Rakdos Locket"] = [new ActivatedAbilityDefinition(0, "{4}, {T}, Sacrificar: Robar 2 cartas", ManaCost: "{4}", RequiresTap: true, SacrificeSelf: true, Resolve: (s, i, _, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 2, 0, e))];
        map["Seer's Lantern"] = [new ActivatedAbilityDefinition(0, "{2}, {T}: Scry 1", ManaCost: "{2}", RequiresTap: true, Resolve: (_, _, _, _) => { })];
        map["Rakdos Signet"] = [new ActivatedAbilityDefinition(0, "{1}, {T}: +1 {B}{R}", ManaCost: "{1}", RequiresTap: true, IsManaAbility: true, Resolve: (s, i, _, e) => { ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Black, 1, e); ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Red, 1, e); })];
        map["Zuran Orb"] = [new ActivatedAbilityDefinition(0, "Sacrificar tierra: +2 vidas", TargetKind: TargetKind.ControlledLand, Resolve: (s, i, _, e) => { PermanentLifecycleHelper.SacrificePermanent(s, i.TargetIds[0], e); ResourceEffectHandlers.AdjustLife(s.GetPlayer(i.ControllerId), 2, e); })];
    }

    private static void RegisterUtilityLands(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Nurturing Peatland"] = [new ActivatedAbilityDefinition(0, "{1}, {T}, Sacrificar: Robar 1 carta", ManaCost: "{1}", RequiresTap: true, SacrificeSelf: true, Resolve: (s, i, _, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))];
        map["Strip Mine"] = [new ActivatedAbilityDefinition(0, "{T}, Sacrificar: Destruir tierra", RequiresTap: true, SacrificeSelf: true, TargetKind: TargetKind.Land, Resolve: (s, i, _, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e))];
        map["Wasteland"] = [new ActivatedAbilityDefinition(0, "{T}, Sacrificar: Destruir tierra no básica", RequiresTap: true, SacrificeSelf: true, TargetKind: TargetKind.NonbasicLand, Resolve: (s, i, _, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e))];
        map["Dark Depths"] = [new ActivatedAbilityDefinition(0, "{3}: Quitar 1 contador Ice", ManaCost: "{3}", Resolve: PlaneswalkerAndEquipHandlers.ResolveDarkDepthsRemoveIce)];
        map["Arch of Orazca"] = [new ActivatedAbilityDefinition(0, "{5}, {T}: Robar 1 carta (10+ perm.)", ManaCost: "{5}", RequiresTap: true, ExtraValidator: (s, c) => s.Battlefield.Count(id => s.GetCard(id).ControllerId == c.ControllerId) >= 10 ? null : "Requiere controlar 10 o más permanentes.", Resolve: (s, i, _, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))];
        map["Castle Vantress"] = [new ActivatedAbilityDefinition(0, "{2}{U}{U}, {T}: Scry 2", ManaCost: "{2}{U}{U}", RequiresTap: true, Resolve: (_, _, _, _) => { })];
        map["Rivendell"] = [new ActivatedAbilityDefinition(0, "{1}{U}, {T}: Scry 2 (Legendaria)", ManaCost: "{1}{U}", RequiresTap: true, ExtraValidator: (s, c) => s.Battlefield.Any(id => s.GetCard(id).ControllerId == c.ControllerId && CardTypeHelper.IsCreature(s.GetCard(id).Definition) && CardTypeHelper.IsLegendary(s.GetCard(id).Definition)) ? null : "Requiere controlar una criatura legendaria.", Resolve: (_, _, _, _) => { })];
        map["Cabal Coffers"] = [new ActivatedAbilityDefinition(0, "{2}, {T}: +{B} por cada Swamp", ManaCost: "{2}", RequiresTap: true, IsManaAbility: true, Resolve: (s, i, _, e) => { var swamps = s.Battlefield.Count(id => { var c = s.GetCard(id); return c.ControllerId == i.ControllerId && CardCharacteristicEvaluator.GetEffectiveSubtypes(s, c).Any(st => st.Equals("Swamp", StringComparison.OrdinalIgnoreCase)); }); if (swamps > 0) ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Black, swamps, e); })];
        map["Viridescent Bog"] = [new ActivatedAbilityDefinition(0, "{1}, {T}: +{B}{G}", ManaCost: "{1}", RequiresTap: true, IsManaAbility: true, Resolve: (s, i, _, e) => { ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Black, 1, e); ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Green, 1, e); })];
    }

    private static ActivatedAbilityDefinition FetchAbility(string label, int lifeCost, string[] subtypes) =>
        new(
            0,
            label,
            RequiresTap: true,
            SacrificeSelf: true,
            LifeCost: lifeCost,
            Resolve: (s, i, _, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, entersTapped: false, subtypes, e));
}
