using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.Scripting;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Registro centralizado de habilidades activadas no-maná (y maná con sacrificio) para permanentes en mesa.
/// </summary>
public static class ActivatedAbilityRegistry
{
    private const string FoodAbilityLabel = "{2}, {T}, Sacrificar: +3 vidas";

    private static readonly Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> Registry = BuildRegistry();

    public static IReadOnlyList<ActivatedAbilityDefinition> GetAbilities(CardInstance card)
    {
        ArgumentNullException.ThrowIfNull(card);
        var activeName = CardFaceHelper.GetName(card);
        if (Registry.TryGetValue(activeName, out var list))
            return AppendDynamicAbilities(card.Definition, list);
        return card.Definition.BackFace is null
            ? GetAbilities(card.Definition)
            : AppendDynamicAbilities(card.Definition, []);
    }

    public static bool HasManualAbilities(string cardName) => Registry.ContainsKey(cardName);

    public static IReadOnlyList<ActivatedAbilityDefinition> GetAbilities(CardDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        IReadOnlyList<ActivatedAbilityDefinition> baseList = Registry.TryGetValue(definition.Name, out var list)
            ? list
            : CompiledScriptRegistry.GetActivatedAbilities(definition.Name) is { Count: > 0 } scripted
                ? scripted
                : PlaneswalkerAndEquipHandlers.TryGetEquipAbility(definition, out var equip)
                    ? [equip]
                    : [];

        return AppendDynamicAbilities(definition, baseList);
    }

    public static IReadOnlyList<ActivatedAbilityDefinition> GetAbilities(GameState state, CardInstance card)
    {
        var list = GetAbilities(card);
        if (CardCharacteristicEvaluator.GetEffectiveSubtypes(state, card).Any(subtype => subtype.Equals("Food", StringComparison.OrdinalIgnoreCase))
            && !list.Any(ability => ability.Label.Equals(FoodAbilityLabel, StringComparison.OrdinalIgnoreCase)))
        {
            var nextIndex = list.Select(ability => ability.Index).DefaultIfEmpty(-1).Max() + 1;
            list = [.. list, CreateFoodAbility(nextIndex, isGrantedByYgra: true)];
        }

        if (CardCharacteristicEvaluator.GetEffectiveSubtypes(state, card).Any(subtype => subtype.Equals("Food", StringComparison.OrdinalIgnoreCase)))
        {
            var nextIndex = list.Select(ability => ability.Index).DefaultIfEmpty(-1).Max() + 1;
            foreach (var brewId in state.Battlefield)
            {
                var brew = state.GetCard(brewId);
                if (brew.ControllerId != card.ControllerId
                    || !CardFaceHelper.GetName(brew).Equals("Hazel's Brewmaster", StringComparison.OrdinalIgnoreCase)) continue;

                foreach (var exiledId in brew.HazelBrewmasterExiledCreatureIds)
                {
                    if (!state.Cards.TryGetValue(exiledId, out var exiled)
                        || exiled.CurrentZone != Zone.Exile
                        || !CardTypeHelper.IsCreature(exiled.Definition)) continue;
                    foreach (var grantedAbility in GetAbilities(exiled.Definition))
                        list = [.. list, grantedAbility with { Index = nextIndex++ }];
                }
            }
        }

        if (StackManipulationRules.TryGetDualCastingAbility(state, card, list.Count, out var dual))
            return [.. list, dual];
        return list;
    }

    public static ActivatedAbilityDefinition? GetAbility(GameState state, CardInstance card, int abilityIndex) =>
        GetAbilities(state, card).FirstOrDefault(a => a.Index == abilityIndex);

    private static IReadOnlyList<ActivatedAbilityDefinition> AppendDynamicAbilities(
        CardDefinition definition, IReadOnlyList<ActivatedAbilityDefinition> baseList)
    {
        if (VehicleCrewRules.TryGetCrewAbility(definition, baseList.Count, out var crew))
            baseList = [.. baseList, crew];
        if (StationRules.TryGetStationAbility(definition, baseList.Count, out var station))
            baseList = [.. baseList, station];
        if (SplitAndSpecialMechanicsRules.TryGetPreparedAbility(definition, baseList.Count, out var prep))
            baseList = [.. baseList, prep];
        return baseList;
    }

    public static ActivatedAbilityDefinition? GetAbility(CardInstance card, int abilityIndex) =>
        GetAbilities(card).FirstOrDefault(a => a.Index == abilityIndex);

    public static ActivatedAbilityDefinition? GetAbility(CardDefinition definition, int abilityIndex)
    {
        var abilities = GetAbilities(definition);
        return abilities.FirstOrDefault(a => a.Index == abilityIndex);
    }

    public static bool TryResolve(
        GameState state,
        StackItem item,
        CardInstance card,
        ManaColor? manaChoice,
        List<GameEvent> events)
    {
        if (item.AbilityIndex is not int index) return false;
        var ability = GetAbility(state, card, index) ?? GetAbility(card.Definition, index);
        return TryInvokeAbility(state, item, ability, manaChoice, events);
    }

    public static bool TryResolve(
        GameState state,
        StackItem item,
        CardDefinition definition,
        ManaColor? manaChoice,
        List<GameEvent> events)
    {
        if (item.AbilityIndex is not int index) return false;
        return TryInvokeAbility(state, item, GetAbility(definition, index), manaChoice, events);
    }

    private static bool TryInvokeAbility(
        GameState state, StackItem item, ActivatedAbilityDefinition? ability, ManaColor? manaChoice, List<GameEvent> events)
    {
        if (item.IsGrantedFoodAbility)
        {
            ResourceEffectHandlers.AdjustLife(state, state.GetPlayer(item.ControllerId), 3, events);
            return true;
        }

        if (ability?.Resolve is null) return false;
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
        UtilityLandAbilityRegistry.Register(map);
        PlaneswalkerAbilityRegistry.Register(map);
        LibrarySearchActivatedAbilityRegistry.Register(map);
        StationRules.RegisterActivatedAbilities(map);
        SplitAndSpecialMechanicsRules.RegisterActivatedAbilities(map);
        RegisterArtifactsAndTokens(map);
        CreatureAbilityRegistry.Register(map);
        YgraFoodActivatedAbilityRules.Register(map);
        AetherfluxReservoirRules.RegisterActivatedAbility(map);
        ProsperActivatedAbilityRegistry.Register(map);
        BelloActivatedAbilityRegistry.Register(map);
        return map;
    }

    private static void RegisterArtifactsAndTokens(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Treasure"] =
        [
            new ActivatedAbilityDefinition(0, "{T}, Sacrificar: +1 maná", RequiresTap: true, SacrificeSelf: true, IsManaAbility: true, RequiresManaColorChoice: true,
                Resolve: (s, i, choice, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, choice ?? ManaColor.Green,
                    ProsperActivatedAbilityRegistry.GetTreasureManaAmount(s, i.ControllerId), e))
        ];

        map["Food"] =
        [CreateFoodAbility(0)];

        map["Clue"] =
        [
            new ActivatedAbilityDefinition(0, "{2}, Sacrificar: Robar 1 carta", ManaCost: "{2}", SacrificeSelf: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))
        ];

        map["Lander"] =
        [
            new ActivatedAbilityDefinition(0, "{2}, {T}, Sacrificar: Buscar básica girada", ManaCost: "{2}", RequiresTap: true, SacrificeSelf: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, entersTapped: true, null, e, "Lander"))
        ];

        map["Phyrexian Altar"] =
        [
            new ActivatedAbilityDefinition(0, "Sacrificar criatura: agregar un maná de cualquier color",
                SacrificeControlledType: "Creature", IsManaAbility: true, RequiresManaColorChoice: true,
                Resolve: (s, i, choice, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, choice ?? ManaColor.Green, 1, e))
        ];

        map["Ashnod's Altar"] =
        [
            new ActivatedAbilityDefinition(0, "Sacrificar criatura: agregar {C}{C}",
                SacrificeControlledType: "Creature", IsManaAbility: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Colorless, 2, e))
        ];

        map["Viscera Seer"] =
        [
            new ActivatedAbilityDefinition(0, "Sacrificar criatura: hacer Scry 1", SacrificeControlledType: "Creature",
                Resolve: (s, i, _, e) => CardChoiceManager.QueueScry(s, i.ControllerId, "Viscera Seer", 1, e))
        ];

        map["Carrion Feeder"] =
        [
            new ActivatedAbilityDefinition(0, "Sacrificar otra criatura: poner un contador +1/+1", SacrificeControlledType: "Creature",
                SacrificeCannotBeSelf: true,
                Resolve: (s, i, _, e) =>
                {
                    if (s.Cards.TryGetValue(i.SourceInstanceId, out var feeder) && feeder.CurrentZone == Zone.Battlefield)
                        PermanentLifecycleHelper.AddCounters(feeder, i.ControllerId, CounterType.PlusOnePlusOne, 1, e);
                })
        ];

        map["Eldrazi Spawn"] =
        [
            new ActivatedAbilityDefinition(0, "Sacrificar: +1 {C}", SacrificeSelf: true, IsManaAbility: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Colorless, 1, e))
        ];

        map["Commander's Sphere"] = [new ActivatedAbilityDefinition(0, "Sacrificar: Robar 1 carta", SacrificeSelf: true, Resolve: (s, i, _, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))];
        map["Mind Stone"] = [new ActivatedAbilityDefinition(0, "{1}, {T}, Sacrificar: Robar 1 carta", ManaCost: "{1}", RequiresTap: true, SacrificeSelf: true, Resolve: (s, i, _, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))];
        map["Wayfarer's Bauble"] = [new ActivatedAbilityDefinition(0, "{2}, {T}, Sacrificar: Buscar básica girada", ManaCost: "{2}", RequiresTap: true, SacrificeSelf: true, Resolve: (s, i, _, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, entersTapped: true, null, e, "Wayfarer's Bauble"))];
        map["Expedition Map"] = [new ActivatedAbilityDefinition(0, "{2}, {T}, Sacrificar: Buscar tierra a mano", ManaCost: "{2}", RequiresTap: true, SacrificeSelf: true, Resolve: (s, i, _, e) => LibrarySearchManager.QueueSearch(s, i.ControllerId, "Expedition Map", "Elige hasta 1 tierra cualquiera (va a tu mano)", LibrarySearchFilterKind.AnyLand, LibrarySearchDestination.Hand, 1, e))];
        map["Rakdos Locket"] = [new ActivatedAbilityDefinition(0, "{4}, {T}, Sacrificar: Robar 2 cartas", ManaCost: "{4}", RequiresTap: true, SacrificeSelf: true, Resolve: (s, i, _, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 2, 0, e))];
        map["Seer's Lantern"] = [new ActivatedAbilityDefinition(0, "{2}, {T}: Scry 1", ManaCost: "{2}", RequiresTap: true, Resolve: (s, i, _, e) => CardChoiceManager.QueueScry(s, i.ControllerId, "Seer's Lantern", 1, e))];
        map["Rakdos Signet"] = [new ActivatedAbilityDefinition(0, "{1}, {T}: +1 {B}{R}", ManaCost: "{1}", RequiresTap: true, IsManaAbility: true, Resolve: (s, i, _, e) => { ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Black, 1, e); ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Red, 1, e); })];
        map["Lotus Petal"] = [new ActivatedAbilityDefinition(0, "{T}, Sacrificar: +1 maná", RequiresTap: true, SacrificeSelf: true, IsManaAbility: true, RequiresManaColorChoice: true, Resolve: (s, i, c, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, c ?? ManaColor.Black, 1, e))];
        map["Zuran Orb"] = [new ActivatedAbilityDefinition(0, "Sacrificar tierra: +2 vidas", SacrificeControlledType: "Land", Resolve: (s, i, _, e) => ResourceEffectHandlers.AdjustLife(s, s.GetPlayer(i.ControllerId), 2, e))];
        map["Roiling Vortex"] = [new ActivatedAbilityDefinition(0, "{R}: Oponentes no pueden ganar vida este turno", ManaCost: "{R}", Resolve: (s, i, _, _) => { foreach (var opp in s.Players.Where(p => p.PlayerId != i.ControllerId && !p.HasLost)) opp.CantGainLifeThisTurn = true; })];
        map["Need for Speed"] = [new ActivatedAbilityDefinition(0, "Sacrificar tierra: Criatura gana Haste", SacrificeControlledType: "Land", TargetKind: TargetKind.ControlledCreature, Resolve: (s, i, _, _) => { if (i.TargetIds.Count > 0 && s.Cards.TryGetValue(i.TargetIds[0], out var target)) target.UntilEndOfTurnKeywords.Add("Haste"); })];
        map["Abundance"] =
        [
            new ActivatedAbilityDefinition(0, "Abundance: Robar Tierra", IsManaAbility: true, Resolve: (s, i, _, _) => s.GetPlayer(i.ControllerId).AbundancePreference = AbundanceDrawMode.Land),
            new ActivatedAbilityDefinition(1, "Abundance: Robar No-Tierra", IsManaAbility: true, Resolve: (s, i, _, _) => s.GetPlayer(i.ControllerId).AbundancePreference = AbundanceDrawMode.Nonland),
            new ActivatedAbilityDefinition(2, "Abundance: Robo normal", IsManaAbility: true, Resolve: (s, i, _, _) => s.GetPlayer(i.ControllerId).AbundancePreference = AbundanceDrawMode.Normal)
        ];
    }

    private static ActivatedAbilityDefinition CreateFoodAbility(int index, bool isGrantedByYgra = false) =>
        new(index, FoodAbilityLabel, ManaCost: "{2}", RequiresTap: true, SacrificeSelf: true,
            Resolve: (s, i, _, e) => ResourceEffectHandlers.AdjustLife(s, s.GetPlayer(i.ControllerId), 3, e),
            IsGrantedFoodAbility: isGrantedByYgra);
}
