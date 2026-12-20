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
        map["Arid Mesa"] = [FetchAbility("Arid Mesa", "{T}, Pagar 1 vida, Sacrificar: Buscar Mountain/Plains", 1, ["Mountain", "Plains"])];
        map["Bloodstained Mire"] = [FetchAbility("Bloodstained Mire", "{T}, Pagar 1 vida, Sacrificar: Buscar Swamp/Mountain", 1, ["Swamp", "Mountain"])];
        map["Flooded Strand"] = [FetchAbility("Flooded Strand", "{T}, Pagar 1 vida, Sacrificar: Buscar Plains/Island", 1, ["Plains", "Island"])];
        map["Marsh Flats"] = [FetchAbility("Marsh Flats", "{T}, Pagar 1 vida, Sacrificar: Buscar Plains/Swamp", 1, ["Plains", "Swamp"])];
        map["Misty Rainforest"] = [FetchAbility("Misty Rainforest", "{T}, Pagar 1 vida, Sacrificar: Buscar Forest/Island", 1, ["Forest", "Island"])];
        map["Polluted Delta"] = [FetchAbility("Polluted Delta", "{T}, Pagar 1 vida, Sacrificar: Buscar Island/Swamp", 1, ["Island", "Swamp"])];
        map["Scalding Tarn"] = [FetchAbility("Scalding Tarn", "{T}, Pagar 1 vida, Sacrificar: Buscar Island/Mountain", 1, ["Island", "Mountain"])];
        map["Verdant Catacombs"] = [FetchAbility("Verdant Catacombs", "{T}, Pagar 1 vida, Sacrificar: Buscar Swamp/Forest", 1, ["Swamp", "Forest"])];
        map["Windswept Heath"] = [FetchAbility("Windswept Heath", "{T}, Pagar 1 vida, Sacrificar: Buscar Forest/Plains", 1, ["Forest", "Plains"])];
        map["Wooded Foothills"] = [FetchAbility("Wooded Foothills", "{T}, Pagar 1 vida, Sacrificar: Buscar Mountain/Forest", 1, ["Mountain", "Forest"])];

        map["Bad River"] = [FetchAbility("Bad River", "{T}, Sacrificar: Buscar Island/Swamp", 0, ["Island", "Swamp"])];
        map["Flood Plain"] = [FetchAbility("Flood Plain", "{T}, Sacrificar: Buscar Plains/Island", 0, ["Plains", "Island"])];
        map["Grasslands"] = [FetchAbility("Grasslands", "{T}, Sacrificar: Buscar Forest/Plains", 0, ["Forest", "Plains"])];
        map["Mountain Valley"] = [FetchAbility("Mountain Valley", "{T}, Sacrificar: Buscar Mountain/Forest", 0, ["Mountain", "Forest"])];
        map["Rocky Tar Pit"] = [FetchAbility("Rocky Tar Pit", "{T}, Sacrificar: Buscar Swamp/Mountain", 0, ["Swamp", "Mountain"])];

        map["Prismatic Vista"] =
        [
            new ActivatedAbilityDefinition(0, "{T}, Pagar 1 vida, Sacrificar: Buscar tierra básica", RequiresTap: true, SacrificeSelf: true, LifeCost: 1,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, entersTapped: false, null, e, "Prismatic Vista"))
        ];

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

        map["Evolving Wilds"] = [BasicTappedFetch("Evolving Wilds")];
        map["Terramorphic Expanse"] = [BasicTappedFetch("Terramorphic Expanse")];
        map["Myriad Landscape"] =
        [
            new ActivatedAbilityDefinition(0, "{2}, {T}, Sacrificar: Buscar hasta 2 básicas giradas", ManaCost: "{2}", RequiresTap: true, SacrificeSelf: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 2, 0, entersTapped: true, null, e, "Myriad Landscape"))
        ];
        map["Krosan Verge"] =
        [
            new ActivatedAbilityDefinition(0, "{2}, {T}, Sacrificar: Buscar Forest/Plains giradas", ManaCost: "{2}", RequiresTap: true, SacrificeSelf: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 2, 0, entersTapped: true, ["Forest", "Plains"], e, "Krosan Verge"))
        ];

        map["Escape Tunnel"] =
        [
            BasicTappedFetch("Escape Tunnel"),
            new ActivatedAbilityDefinition(
                1, "{T}, Sacrificar: Criatura fuerza <= 2 imbloqueable", RequiresTap: true, SacrificeSelf: true,
                TargetKind: TargetKind.Creature,
                Resolve: (s, i, _, _) =>
                {
                    if (i.TargetIds.Count > 0 && s.Cards.TryGetValue(i.TargetIds[0], out var target)
                        && target.CurrentZone == Zone.Battlefield
                        && CardCharacteristicEvaluator.GetEffectivePower(s, target) <= 2)
                    {
                        target.UntilEndOfTurnKeywords.Add("Unblockable");
                    }
                })
        ];
    }

    private static void RegisterUtilityLands(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Nurturing Peatland"] = [new ActivatedAbilityDefinition(0, "{1}, {T}, Sacrificar: Robar 1 carta", ManaCost: "{1}", RequiresTap: true, SacrificeSelf: true, Resolve: (s, i, _, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))];
        map["Strip Mine"] = [new ActivatedAbilityDefinition(0, "{T}, Sacrificar: Destruir tierra", RequiresTap: true, SacrificeSelf: true, TargetKind: TargetKind.Land, Resolve: (s, i, _, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e))];
        map["Wasteland"] = [new ActivatedAbilityDefinition(0, "{T}, Sacrificar: Destruir tierra no básica", RequiresTap: true, SacrificeSelf: true, TargetKind: TargetKind.NonbasicLand, Resolve: (s, i, _, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e))];
        map["Dark Depths"] = [new ActivatedAbilityDefinition(0, "{3}: Quitar 1 contador Ice", ManaCost: "{3}", Resolve: PlaneswalkerAndEquipHandlers.ResolveDarkDepthsRemoveIce)];
        map["Arch of Orazca"] = [new ActivatedAbilityDefinition(0, "{5}, {T}: Robar 1 carta (10+ perm.)", ManaCost: "{5}", RequiresTap: true, ExtraValidator: (s, c) => s.Battlefield.Count(id => s.GetCard(id).ControllerId == c.ControllerId) >= 10 ? null : "Requiere controlar 10 o más permanentes.", Resolve: (s, i, _, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))];
        map["Castle Vantress"] = [new ActivatedAbilityDefinition(0, "{2}{U}{U}, {T}: Scry 2", ManaCost: "{2}{U}{U}", RequiresTap: true, Resolve: (s, i, _, e) => CardChoiceManager.QueueScry(s, i.ControllerId, "Castle Vantress", 2, e))];
        map["Rivendell"] = [new ActivatedAbilityDefinition(0, "{1}{U}, {T}: Scry 2 (Legendaria)", ManaCost: "{1}{U}", RequiresTap: true, ExtraValidator: (s, c) => s.Battlefield.Any(id => s.GetCard(id).ControllerId == c.ControllerId && CardCharacteristicEvaluator.IsCreature(s, s.GetCard(id)) && CardTypeHelper.IsLegendary(s.GetCard(id).Definition)) ? null : "Requiere controlar una criatura legendaria.", Resolve: (s, i, _, e) => CardChoiceManager.QueueScry(s, i.ControllerId, "Rivendell", 2, e))];
        map["Cabal Coffers"] = [new ActivatedAbilityDefinition(0, "{2}, {T}: +{B} por cada Swamp", ManaCost: "{2}", RequiresTap: true, IsManaAbility: true, Resolve: (s, i, _, e) => { var swamps = s.Battlefield.Count(id => { var c = s.GetCard(id); return c.ControllerId == i.ControllerId && CardCharacteristicEvaluator.GetEffectiveSubtypes(s, c).Any(st => st.Equals("Swamp", StringComparison.OrdinalIgnoreCase)); }); if (swamps > 0) ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Black, swamps, e); })];
        map["Viridescent Bog"] = [new ActivatedAbilityDefinition(0, "{1}, {T}: +{B}{G}", ManaCost: "{1}", RequiresTap: true, IsManaAbility: true, Resolve: (s, i, _, e) => { ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Black, 1, e); ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Green, 1, e); })];
        map["Shadowblood Ridge"] = [new ActivatedAbilityDefinition(0, "{1}, {T}: +{B}{R}", ManaCost: "{1}", RequiresTap: true, IsManaAbility: true, Resolve: (s, i, _, e) => { ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Black, 1, e); ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Red, 1, e); })];
        map["Darkwater Catacombs"] = [new ActivatedAbilityDefinition(0, "{1}, {T}: +{U}{B}", ManaCost: "{1}", RequiresTap: true, IsManaAbility: true, Resolve: (s, i, _, e) => { ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Blue, 1, e); ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Black, 1, e); })];
        map["Desolate Mire"] = [new ActivatedAbilityDefinition(0, "{1}, {T}: +{W}{B}", ManaCost: "{1}", RequiresTap: true, IsManaAbility: true, Resolve: (s, i, _, e) => { ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.White, 1, e); ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Black, 1, e); })];
        map["Skycloud Expanse"] = [new ActivatedAbilityDefinition(0, "{1}, {T}: +{W}{U}", ManaCost: "{1}", RequiresTap: true, IsManaAbility: true, Resolve: (s, i, _, e) => { ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.White, 1, e); ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Blue, 1, e); })];
        map["Scavenger Grounds"] =
        [
            new ActivatedAbilityDefinition(0, "{2}, {T}, Sacrificar un Desert: Exiliar todos los cementerios", ManaCost: "{2}", RequiresTap: true, SacrificeControlledType: "Desert",
                Resolve: (s, _, _, e) => { foreach (var p in s.Players) foreach (var id in p.Graveyard.ToArray()) { s.MoveCardZone(id, Zone.Exile); e.Add(new ZoneChangedEvent(id, Zone.Graveyard, Zone.Exile)); } })
        ];
        map["Grim Backwoods"] = [new ActivatedAbilityDefinition(0, "{2}{B}{G}, {T}, Sacrificar criatura: Robar 1 carta", ManaCost: "{2}{B}{G}", RequiresTap: true, SacrificeControlledType: "Creature", Resolve: (s, i, _, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))];
        map["Oran-Rief, the Vastwood"] =
        [
            new ActivatedAbilityDefinition(0, "{T}: +1/+1 en cada criatura verde que entró este turno", RequiresTap: true,
                Resolve: (s, i, _, e) =>
                {
                    foreach (var id in s.Battlefield.ToArray())
                    {
                        var c = s.GetCard(id);
                        if (c.EnteredBattlefieldTurnNumber == s.TurnNumber
                            && CardCharacteristicEvaluator.IsCreature(s, c)
                            && CardTypeHelper.HasColor(c.Definition, "G"))
                        {
                            PermanentLifecycleHelper.AddCounters(c, i.ControllerId, CounterType.PlusOnePlusOne, 1, e);
                        }
                    }
                })
        ];
        map["The Shire"] =
        [
            new ActivatedAbilityDefinition(0, "{1}{G}, {T}, Girar criatura propia: Crear Food", ManaCost: "{1}{G}", RequiresTap: true, TapControlledCreatureCost: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Food", 0, 0, e, "Artifact Token — Food"))
        ];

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
        map["Raging Ravine"] =
        [
            new ActivatedAbilityDefinition(0, "{2}{R}{G}: Animar como Elemental 3/3 hasta fin de turno", ManaCost: "{2}{R}{G}",
                Resolve: (s, i, _, _) =>
                {
                    if (s.Cards.TryGetValue(i.SourceInstanceId, out var c) && c.CurrentZone == Zone.Battlefield)
                        c.AnimationEffect = new PermanentAnimationEffect(3, 3, ["Elemental"], [], ExpiresAtEndOfTurn: true);
                })
        ];
        map["Restless Ridgeline"] =
        [
            new ActivatedAbilityDefinition(0, "{2}{R}{G}: Animar como Dinosaur 3/4 hasta fin de turno", ManaCost: "{2}{R}{G}",
                Resolve: (s, i, _, _) =>
                {
                    if (s.Cards.TryGetValue(i.SourceInstanceId, out var c) && c.CurrentZone == Zone.Battlefield)
                        c.AnimationEffect = new PermanentAnimationEffect(3, 4, ["Dinosaur"], [], ExpiresAtEndOfTurn: true);
                })
        ];
        map["Mosswort Bridge"] =
        [
            new ActivatedAbilityDefinition(0, "{G}, {T}: Jugar carta Hideaway gratis (poder >= 10)", ManaCost: "{G}", RequiresTap: true,
                ExtraValidator: (s, c) => s.Battlefield.Select(s.GetCard)
                    .Where(p => p.ControllerId == c.ControllerId && CardCharacteristicEvaluator.IsCreature(s, p))
                    .Sum(p => Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(s, p))) >= 10
                    ? null : "Requiere criaturas con fuerza total 10 o mayor.",
                Resolve: (s, i, _, e) => UnlockHideawayCard(s, i.ControllerId, i.SourceInstanceId, "Mosswort Bridge", e))
        ];
        map["Spinerock Knoll"] =
        [
            new ActivatedAbilityDefinition(0, "{R}, {T}: Jugar carta Hideaway gratis (7+ daño a oponente)", ManaCost: "{R}", RequiresTap: true,
                ExtraValidator: (s, c) => s.Players.Any(p => p.PlayerId != c.ControllerId && p.LifeLostThisTurn >= 7)
                    ? null : "Requiere que un oponente haya recibido 7+ daño este turno.",
                Resolve: (s, i, _, e) => UnlockHideawayCard(s, i.ControllerId, i.SourceInstanceId, "Spinerock Knoll", e))
        ];

        RegisterFilterLand(map, "Mystic Gate", "{W/U}", ManaColor.White, ManaColor.Blue, "{W}", "{U}");
        RegisterFilterLand(map, "Graven Cairns", "{B/R}", ManaColor.Black, ManaColor.Red, "{B}", "{R}");
        RegisterFilterLand(map, "Twilight Mire", "{B/G}", ManaColor.Black, ManaColor.Green, "{B}", "{G}");
        RegisterFilterLand(map, "Cascade Bluffs", "{U/R}", ManaColor.Blue, ManaColor.Red, "{U}", "{R}");
        RegisterFilterLand(map, "Fetid Heath", "{W/B}", ManaColor.White, ManaColor.Black, "{W}", "{B}");
        RegisterFilterLand(map, "Rugged Prairie", "{R/W}", ManaColor.Red, ManaColor.White, "{R}", "{W}");
        RegisterFilterLand(map, "Sunken Ruins", "{U/B}", ManaColor.Blue, ManaColor.Black, "{U}", "{B}");
    }

    private static void UnlockHideawayCard(GameState state, int controllerId, int landId, string sourceName, List<GameEvent> events)
    {
        var hidden = state.Cards.Values.FirstOrDefault(c => c.CurrentZone == Zone.Exile && c.AttachedToId == landId);
        if (hidden is not null)
            FreeCastPromptRules.QueueFreeCastPrompt(state, controllerId, hidden, sourceName, FreeCastDeclineDestination.StayInExile, events);
    }

    private static int CountBlackPermanents(GameState state, int controllerId) =>
        state.Battlefield.Count(id =>
        {
            var c = state.GetCard(id);
            return c.ControllerId == controllerId && CardTypeHelper.HasColor(c.Definition, "B");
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

    private static ActivatedAbilityDefinition BasicTappedFetch(string cardName) =>
        new(0, "{T}, Sacrificar: Buscar tierra básica girada", RequiresTap: true, SacrificeSelf: true,
            Resolve: (s, i, _, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, entersTapped: true, null, e, cardName));
}
