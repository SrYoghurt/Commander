using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Soporte declarativo para la mecánica Station (Spacecraft / Planet): carga de contadores Charge,
/// animación en Capas 4/6 y habilidades/triggers desbloqueados por umbral.
/// </summary>
public static class StationRules
{
    private sealed record StationLayerSpec(int CreatureThreshold, string[] Keywords);

    private static readonly Dictionary<string, StationLayerSpec> LayerSpecs = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Exploration Broodship"] = new(8, ["Flying"]),
        ["Hearthhull, the Worldseed"] = new(8, ["Flying", "Vigilance", "Haste"]),
        ["U.S.S. Discovery, at Black Alert"] = new(6, ["Flying"]),
        ["U.S.S. Prometheus, Prototype"] = new(4, ["Flying"])
    };

    public static bool HasStation(CardDefinition definition) =>
        definition.Keywords.Any(k => k.Equals("Station", StringComparison.OrdinalIgnoreCase))
        || definition.Subtypes.Any(st => st.Equals("Spacecraft", StringComparison.OrdinalIgnoreCase) || st.Equals("Planet", StringComparison.OrdinalIgnoreCase))
        || definition.OracleText.Contains("Station (", StringComparison.OrdinalIgnoreCase);

    public static (bool BecomesCreature, string[] AddedKeywords) GetActiveLayers(CardInstance card)
    {
        if (card.CurrentZone != Zone.Battlefield) return (false, []);
        if (!LayerSpecs.TryGetValue(CardFaceHelper.GetName(card), out var spec)) return (false, []);
        var charge = card.Counters.GetValueOrDefault(CounterType.Charge, 0);
        return charge >= spec.CreatureThreshold ? (true, spec.Keywords) : (false, []);
    }

    public static int GetExtraLandDropBonus(CardInstance permanent)
    {
        if (!CardFaceHelper.GetName(permanent).Equals("Exploration Broodship", StringComparison.OrdinalIgnoreCase))
            return 0;
        return permanent.Counters.GetValueOrDefault(CounterType.Charge, 0) >= 3 ? 1 : 0;
    }

    public static bool TryGetStationAbility(CardDefinition definition, int abilityIndex, out ActivatedAbilityDefinition ability)
    {
        ability = null!;
        if (!HasStation(definition)) return false;

        ability = new ActivatedAbilityDefinition(
            abilityIndex,
            "Station: Girar otra criatura que controles para añadir contadores Charge igual a su fuerza (conjuro)",
            SorcerySpeedOnly: true,
            ExtraValidator: (s, perm) => HasOtherUntappedCreature(s, perm.ControllerId, perm.InstanceId)
                ? null
                : "Requiere otra criatura enderezada que controles para activar Station.",
            Resolve: (s, item, _, e) => QueueStationChoice(s, item, e));
        return true;
    }

    public static void ApplyStationSelection(
        GameState state, int controllerId, int stationId, IReadOnlyList<int> chosenIds, List<GameEvent> events)
    {
        if (chosenIds.Count == 0) return;
        if (!state.Cards.TryGetValue(stationId, out var station) || station.CurrentZone != Zone.Battlefield) return;
        if (!state.Cards.TryGetValue(chosenIds[0], out var creature) || creature.CurrentZone != Zone.Battlefield || creature.IsTapped || creature.InstanceId == stationId) return;

        creature.IsTapped = true;
        events.Add(new PermanentTappedEvent(creature.InstanceId, true));
        var power = Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(state, creature));
        if (power > 0)
            PermanentLifecycleHelper.AddCounters(station, controllerId, CounterType.Charge, power, events);
    }

    public static void RegisterActivatedAbilities(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Evendo, Waking Haven"] =
        [
            new ActivatedAbilityDefinition(0, "12+ — {G}, {T}: Añadir {G} por cada criatura que controles",
                ManaCost: "{G}", RequiresTap: true, IsManaAbility: true,
                ExtraValidator: (_, perm) => RequireCharge(perm, 12),
                Resolve: (s, i, _, e) =>
                {
                    var count = s.Battlefield.Count(id => s.GetCard(id).ControllerId == i.ControllerId && CardCharacteristicEvaluator.IsCreature(s, s.GetCard(id)));
                    if (count > 0) ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Green, count, e);
                })
        ];

        map["Hearthhull, the Worldseed"] =
        [
            new ActivatedAbilityDefinition(0, "2+ — {1}, {T}, Sacrificar tierra: Robar 2 cartas y +1 tierra este turno",
                ManaCost: "{1}", RequiresTap: true, SacrificeControlledType: "Land",
                ExtraValidator: (_, perm) => RequireCharge(perm, 2),
                Resolve: (s, i, _, e) =>
                {
                    ResourceEffectHandlers.DrawCards(s, i.ControllerId, 2, 0, e);
                    s.GetPlayer(i.ControllerId).BonusLandsThisTurn++;
                })
        ];

        map["The Eternity Elevator"] =
        [
            new ActivatedAbilityDefinition(0, "{T}: Añadir {C}{C}{C}", RequiresTap: true, IsManaAbility: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Colorless, 3, e)),
            new ActivatedAbilityDefinition(1, "20+ — {T}: Añadir X maná de un color (X = contadores Charge)",
                RequiresTap: true, IsManaAbility: true, RequiresManaColorChoice: true,
                ExtraValidator: (_, perm) => RequireCharge(perm, 20),
                Resolve: (s, i, choice, e) =>
                {
                    var charge = s.GetCard(i.SourceInstanceId).Counters.GetValueOrDefault(CounterType.Charge, 0);
                    if (charge > 0) ResourceEffectHandlers.AddMana(s, i.ControllerId, choice ?? ManaColor.Green, charge, e);
                })
        ];
    }

    public static void RegisterTriggers(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Hearthhull, the Worldseed"] =
        [
            new TriggerDefinition("hearthhull_sac_land", TriggerKind.Sacrificed, "8+ — Sacrificas tierra: cada oponente pierde 2 vidas",
                (_, self, ev) => ev is PermanentSacrificedEvent ps
                    && ps.ControllerId == self.ControllerId && ps.WasLand
                    && self.Counters.GetValueOrDefault(CounterType.Charge, 0) >= 8,
                (s, i, e) =>
                {
                    foreach (var opp in s.Players.Where(p => p.PlayerId != i.ControllerId && !p.HasLost))
                        ResourceEffectHandlers.AdjustLife(opp, -2, e);
                })
        ];

        map["U.S.S. Discovery, at Black Alert"] =
        [
            new TriggerDefinition("uss_discovery_etb", TriggerKind.EntersBattlefield, "ETB: Discover 5",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => ResolveDiscover(s, i.ControllerId, 5, e)),
            new TriggerDefinition("uss_discovery_atk", TriggerKind.Attacks, "Ataque: Discover 5",
                (_, self, ev) => ev is AttackersDeclaredEvent ad && ad.AttackerToDefenderMap.ContainsKey(self.InstanceId),
                (s, i, e) => ResolveDiscover(s, i.ControllerId, 5, e))
        ];

        map["U.S.S. Prometheus, Prototype"] =
        [
            new TriggerDefinition("uss_prometheus_combat", TriggerKind.CombatDamageToPlayer, "8+ — Daño de combate: infligir ese daño a cada otro oponente",
                (_, self, ev) => ev is DamageDealtEvent { IsCombatDamage: true, Amount: > 0 } dd
                    && dd.SourceId == self.InstanceId
                    && self.Counters.GetValueOrDefault(CounterType.Charge, 0) >= 8,
                ResolvePrometheusSplash)
        ];
    }

    public static void ResolveDiscover(GameState state, int playerId, int maxManaValue, List<GameEvent> events)
    {
        var player = state.GetPlayer(playerId);
        var missed = new List<int>();
        CardInstance? hit = null;

        while (player.Library.Count > 0)
        {
            var topId = player.Library[^1];
            var card = state.GetCard(topId);
            state.MoveCardZone(topId, Zone.Exile);
            events.Add(new ZoneChangedEvent(topId, Zone.Library, Zone.Exile));

            if (!CardTypeHelper.IsLand(card.Definition) && card.Definition.ManaValue <= maxManaValue)
            {
                hit = card;
                break;
            }
            missed.Add(topId);
        }

        ResourceEffectHandlers.ShuffleList(missed);
        foreach (var id in missed)
        {
            state.MoveCardToBottomOfLibrary(id);
            events.Add(new ZoneChangedEvent(id, Zone.Exile, Zone.Library));
        }

        if (hit is not null)
        {
            FreeCastPromptRules.QueueFreeCastPrompt(
                state, playerId, hit, $"Discover {maxManaValue}", FreeCastDeclineDestination.Hand, events);
        }
    }

    private static void ResolvePrometheusSplash(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TriggerValue <= 0) return;
        var primaryTarget = item.TargetIds.Count > 0 ? item.TargetIds[0] : -1;
        var source = state.Cards.GetValueOrDefault(item.SourceInstanceId);
        foreach (var opp in state.Players.Where(p => p.PlayerId != item.ControllerId && p.PlayerId != primaryTarget && !p.HasLost))
        {
            var dmg = DamageReplacementCalculator.ComputeModifiedDamage(state, source, opp.PlayerId, item.TriggerValue, isCombatDamage: false, targetIsPlayer: true);
            if (dmg <= 0) continue;
            ResourceEffectHandlers.AdjustLife(opp, -dmg, events);
            events.Add(new DamageDealtEvent(item.SourceInstanceId, opp.PlayerId, dmg, IsCombatDamage: false, IsCommanderDamage: false));
        }
    }

    private static string? RequireCharge(CardInstance perm, int required) =>
        perm.Counters.GetValueOrDefault(CounterType.Charge, 0) >= required
            ? null
            : $"Requiere al menos {required} contadores Charge en {CardFaceHelper.GetName(perm)}.";

    private static bool HasOtherUntappedCreature(GameState state, int controllerId, int stationId) =>
        state.Battlefield.Any(id =>
            id != stationId
            && state.GetCard(id) is { IsTapped: false } c
            && c.ControllerId == controllerId
            && CardCharacteristicEvaluator.IsCreature(state, c));

    private static void QueueStationChoice(GameState state, StackItem item, List<GameEvent> events) =>
        CardChoiceManager.Queue(
            state, item.ControllerId, CardFaceHelper.GetName(state.GetCard(item.SourceInstanceId)),
            "Station: elige otra criatura enderezada que controles para girar",
            Zone.Battlefield, CardChoiceScope.Own,
            new CardChoiceFilter(Types: ["Creature"], ExcludeCardIds: [item.SourceInstanceId], OnlyUntapped: true),
            CardChoiceOperation.SelectOnly, 1, 1, events,
            CardChoiceContinuations.StationPermanentFor(item.ControllerId, item.SourceInstanceId));
}
