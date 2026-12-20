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
public static partial class ActivatedAbilityRegistry
{
    private const string FoodAbilityLabel = "{2}, {T}, Sacrificar: +3 vidas";

    private static readonly Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> Registry = BuildRegistry();
    private static readonly Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> NormalizedRegistry = RegistryNameIndex.Build(Registry);

    public static IReadOnlyList<ActivatedAbilityDefinition> GetAbilities(CardInstance card)
    {
        ArgumentNullException.ThrowIfNull(card);
        var activeName = CardFaceHelper.GetName(card);
        if (Registry.TryGetValue(activeName, out var exactList)
            || NormalizedRegistry.TryGetValue(CardNameNormalizer.Fold(activeName), out exactList))
            return AppendDynamicAbilities(card.Definition, exactList);
        return card.Definition.BackFace is null
            ? GetAbilities(card.Definition)
            : AppendDynamicAbilities(card.Definition, []);
    }

    public static bool HasManualAbilities(string cardName) =>
        RegistryNameIndex.TryGetValue(Registry, NormalizedRegistry, cardName, out _);

    public static IReadOnlyList<ActivatedAbilityDefinition> GetAbilities(CardDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        IReadOnlyList<ActivatedAbilityDefinition> baseList =
            RegistryNameIndex.TryGetValue(Registry, NormalizedRegistry, definition.Name, out var list)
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

        list = MultiverseCompletionPermanentRules.AppendGrantedPlaneswalkerAbilities(state, card, list);
        list = AminatouPermanentRules.AppendManifestFaceUpAbility(card, list);
        list = KorvoldCompletionPermanentRules.AppendRainOfFilthAbility(state, card, list);
        list = RoothaPermanentRulesB.AppendDynamicManaAbilities(state, card, list);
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
        YgraCompletionPermanentRules.RegisterActivatedAbilities(map);
        MultiverseCompletionPermanentRules.RegisterActivatedAbilities(map);
        MultiverseLandRules.RegisterActivatedAbilities(map);
        AminatouPermanentRules.RegisterActivatedAbilities(map);
        KujaCompletionPermanentRules.RegisterActivatedAbilities(map);
        PolillaCompletionRules.RegisterActivatedAbilities(map);
        KorvoldCompletionPermanentRules.RegisterActivatedAbilities(map);
        NekoWaifuPermanentRules.RegisterActivatedAbilities(map);
        ChunLiCompletionPermanentRules.RegisterActivatedAbilities(map);
        RoothaPermanentRulesB.RegisterActivatedAbilities(map);
        return map;
    }

    private static ActivatedAbilityDefinition CreateFoodAbility(int index, bool isGrantedByYgra = false) =>
        new(index, FoodAbilityLabel, ManaCost: "{2}", RequiresTap: true, SacrificeSelf: true,
            Resolve: (s, i, _, e) => ResourceEffectHandlers.AdjustLife(s, s.GetPlayer(i.ControllerId), 3, e),
            IsGrantedFoodAbility: isGrantedByYgra);
}
