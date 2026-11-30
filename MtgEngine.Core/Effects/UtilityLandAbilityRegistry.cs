using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Registro modular de habilidades activadas de tierras utilitarias, fetchlands y filter lands.
/// </summary>
internal static class UtilityLandAbilityRegistry
{
    public static void Register(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        RegisterFetchlands(map);
        RegisterUtilityLands(map);
    }

    private static void RegisterFetchlands(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Bloodstained Mire"] = [FetchAbility("Bloodstained Mire", "{T}, Pagar 1 vida, Sacrificar: Buscar Swamp/Mountain", 1, ["Swamp", "Mountain"])];
        map["Polluted Delta"] = [FetchAbility("Polluted Delta", "{T}, Pagar 1 vida, Sacrificar: Buscar Island/Swamp", 1, ["Island", "Swamp"])];
        map["Verdant Catacombs"] = [FetchAbility("Verdant Catacombs", "{T}, Pagar 1 vida, Sacrificar: Buscar Swamp/Forest", 1, ["Swamp", "Forest"])];
        map["Wooded Foothills"] = [FetchAbility("Wooded Foothills", "{T}, Pagar 1 vida, Sacrificar: Buscar Mountain/Forest", 1, ["Mountain", "Forest"])];
        map["Flooded Strand"] = [FetchAbility("Flooded Strand", "{T}, Pagar 1 vida, Sacrificar: Buscar Plains/Island", 1, ["Plains", "Island"])];
        map["Rocky Tar Pit"] = [FetchAbility("Rocky Tar Pit", "{T}, Sacrificar: Buscar Swamp/Mountain", 0, ["Swamp", "Mountain"])];
        map["Mountain Valley"] = [FetchAbility("Mountain Valley", "{T}, Sacrificar: Buscar Mountain/Forest", 0, ["Mountain", "Forest"])];

        map["Fabled Passage"] =
        [
            new ActivatedAbilityDefinition(
                0, "{T}, Sacrificar: Buscar tierra básica", RequiresTap: true, SacrificeSelf: true,
                Resolve: (s, i, _, e) => LibrarySearchManager.QueueSearch(
                    s, i.ControllerId, "Fabled Passage",
                    "Elige hasta 1 tierra básica (entra girada; si controlas 4+ tierras, se endereza)",
                    LibrarySearchFilterKind.BasicLand,
                    LibrarySearchDestination.BattlefieldTappedThenUntapIfFourLands,
                    1, e))
        ];

        map["Terramorphic Expanse"] =
        [
            new ActivatedAbilityDefinition(
                0, "{T}, Sacrificar: Buscar tierra básica girada", RequiresTap: true, SacrificeSelf: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, entersTapped: true, null, e, "Terramorphic Expanse"))
        ];

        map["Escape Tunnel"] =
        [
            new ActivatedAbilityDefinition(
                0, "{T}, Sacrificar: Buscar tierra básica girada", RequiresTap: true, SacrificeSelf: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, entersTapped: true, null, e, "Escape Tunnel")),
            new ActivatedAbilityDefinition(
                1, "{T}, Sacrificar: Criatura fuerza <= 2 imbloqueable", RequiresTap: true, SacrificeSelf: true,
                TargetKind: TargetKind.Creature, Resolve: (_, _, _, _) => { })
        ];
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
        map["Shadowblood Ridge"] = [new ActivatedAbilityDefinition(0, "{1}, {T}: +{B}{R}", ManaCost: "{1}", RequiresTap: true, IsManaAbility: true, Resolve: (s, i, _, e) => { ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Black, 1, e); ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Red, 1, e); })];

        map["Leechridden Swamp"] =
        [
            new ActivatedAbilityDefinition(0, "{B}, {T}: Cada oponente pierde 1 vida (2+ perm. negros)", ManaCost: "{B}", RequiresTap: true,
                ExtraValidator: (s, c) => CountBlackPermanents(s, c.ControllerId) >= 2 ? null : "Requiere controlar 2 o más permanentes negros.",
                Resolve: (s, i, _, e) => { foreach (var opp in s.Players.Where(p => p.PlayerId != i.ControllerId && !p.HasLost)) ResourceEffectHandlers.AdjustLife(opp, -1, e); })
        ];
        map["Shivan Gorge"] =
        [
            new ActivatedAbilityDefinition(0, "{2}{R}, {T}: 1 daño a cada oponente", ManaCost: "{2}{R}", RequiresTap: true,
                Resolve: (s, i, _, e) => TriggerHandlers.DamageEachOpponent(s, i.SourceInstanceId, i.ControllerId, 1, e))
        ];
        map["Witch's Clinic"] =
        [
            new ActivatedAbilityDefinition(0, "{2}, {T}: Comandante objetivo gana Lifelink", ManaCost: "{2}", RequiresTap: true,
                TargetKind: TargetKind.Creature,
                Resolve: (s, i, _, _) =>
                {
                    if (i.TargetIds.Count > 0 && s.Cards.TryGetValue(i.TargetIds[0], out var target) && target.IsCommander)
                        target.UntilEndOfTurnKeywords.Add("Lifelink");
                })
        ];

        RegisterFilterLand(map, "Mystic Gate", "{W/U}", ManaColor.White, ManaColor.Blue, "{W}", "{U}");
        RegisterFilterLand(map, "Graven Cairns", "{B/R}", ManaColor.Black, ManaColor.Red, "{B}", "{R}");
        RegisterFilterLand(map, "Twilight Mire", "{B/G}", ManaColor.Black, ManaColor.Green, "{B}", "{G}");
    }

    private static int CountBlackPermanents(GameState state, int controllerId) =>
        state.Battlefield.Count(id =>
        {
            var c = state.GetCard(id);
            return c.ControllerId == controllerId
                && (c.Definition.ManaCost.Contains("{B}", StringComparison.OrdinalIgnoreCase)
                    || c.Definition.ManaCost.Contains("B}", StringComparison.OrdinalIgnoreCase));
        });

    private static void RegisterFilterLand(
        Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map,
        string name, string hybridCost, ManaColor first, ManaColor second, string firstSymbol, string secondSymbol)
    {
        map[name] =
        [
            new(0, $"{hybridCost}, {{T}}: +{firstSymbol}{firstSymbol}", ManaCost: hybridCost, RequiresTap: true, IsManaAbility: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, first, 2, e)),
            new(1, $"{hybridCost}, {{T}}: +{firstSymbol}{secondSymbol}", ManaCost: hybridCost, RequiresTap: true, IsManaAbility: true,
                Resolve: (s, i, _, e) => { ResourceEffectHandlers.AddMana(s, i.ControllerId, first, 1, e); ResourceEffectHandlers.AddMana(s, i.ControllerId, second, 1, e); }),
            new(2, $"{hybridCost}, {{T}}: +{secondSymbol}{secondSymbol}", ManaCost: hybridCost, RequiresTap: true, IsManaAbility: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, second, 2, e))
        ];
    }

    private static ActivatedAbilityDefinition FetchAbility(string cardName, string label, int lifeCost, string[] subtypes) =>
        new(0, label, RequiresTap: true, SacrificeSelf: true, LifeCost: lifeCost,
            Resolve: (s, i, _, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, entersTapped: false, subtypes, e, cardName));
}
