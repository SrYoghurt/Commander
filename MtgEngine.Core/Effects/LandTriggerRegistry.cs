using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Registro modular de triggers de tierras (SNC fetchlands, bounce lands, Valakut, Bojuka Bog, Bloodfell Caves) e Imperial Recruiter.
/// </summary>
internal static class LandTriggerRegistry
{
    public static void Register(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Golgari Rot Farm"] = [BounceLandTrigger("rotfarm_etb")];
        map["Gruul Turf"] = [BounceLandTrigger("gruulturf_etb")];
        map["Rakdos Carnarium"] = [BounceLandTrigger("carnarium_etb")];
        map["Cabaretti Courtyard"] = [SncFetchTrigger("cabaretti_etb", "Cabaretti Courtyard", ["Mountain", "Forest", "Plains"])];
        map["Maestros Theater"] = [SncFetchTrigger("maestros_etb", "Maestros Theater", ["Island", "Swamp", "Mountain"])];
        map["Riveteers Overlook"] = [SncFetchTrigger("riveteers_etb", "Riveteers Overlook", ["Swamp", "Mountain", "Forest"])];

        map["Bloodfell Caves"] =
        [
            new TriggerDefinition("bloodfell_etb", TriggerKind.EntersBattlefield, "ETB: +1 vida",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => ResourceEffectHandlers.AdjustLife(s.GetPlayer(i.ControllerId), 1, e))
        ];

        map["Bojuka Bog"] =
        [
            new TriggerDefinition("bojuka_etb", TriggerKind.EntersBattlefield, "ETB: Exiliar cementerio de oponente",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                ResolveBojukaBogEtb)
        ];

        map["Valakut, the Molten Pinnacle"] =
        [
            new TriggerDefinition("valakut_mountain", TriggerKind.Landfall, "Mountain ETB (5+ otras): 3 daño",
                IsOwnOtherSubtypeLandEntered("Mountain", 5),
                (s, i, e) => TriggerHandlers.DamageDefaultOpponent(s, i.SourceInstanceId, i.ControllerId, 3, e))
        ];

        map["Roiling Canopy"] =
        [
            new TriggerDefinition("roiling_canopy_forest", TriggerKind.Landfall, "Forest ETB (5+ otros): +3/+3 a criatura",
                IsOwnOtherSubtypeLandEntered("Forest", 5),
                (s, i, _) =>
                {
                    var creatureId = s.Battlefield.FirstOrDefault(id => s.GetCard(id).ControllerId == i.ControllerId && CardCharacteristicEvaluator.IsCreature(s, s.GetCard(id)));
                    if (creatureId == 0) return;
                    var c = s.GetCard(creatureId);
                    c.UntilEndOfTurnPowerBonus += 3;
                    c.UntilEndOfTurnToughnessBonus += 3;
                })
        ];

        map["Imperial Recruiter"] =
        [
            new TriggerDefinition("imperial_recruiter_etb", TriggerKind.EntersBattlefield, "ETB: Buscar criatura fuerza <= 2",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => LibrarySearchManager.QueueSearch(
                    s, i.ControllerId, "Imperial Recruiter",
                    "Elige hasta 1 criatura con fuerza <= 2 (va a tu mano)",
                    LibrarySearchFilterKind.CreatureMaxPower, LibrarySearchDestination.Hand, 1, e,
                    maxNumericValue: 2))
        ];
    }

    private static Func<GameState, CardInstance, GameEvent, bool> IsOwnOtherSubtypeLandEntered(string subtype, int minOthers) =>
        (s, self, ev) =>
        {
            if (ev is not PermanentEnteredBattlefieldEvent pe || pe.ControllerId != self.ControllerId) return false;
            var entered = s.GetCard(pe.PermanentId);
            if (!CardCharacteristicEvaluator.GetEffectiveSubtypes(s, entered).Any(st => st.Equals(subtype, StringComparison.OrdinalIgnoreCase)))
                return false;

            var otherCount = s.Battlefield.Count(id =>
                id != pe.PermanentId
                && s.GetCard(id).ControllerId == self.ControllerId
                && CardCharacteristicEvaluator.GetEffectiveSubtypes(s, s.GetCard(id)).Any(st => st.Equals(subtype, StringComparison.OrdinalIgnoreCase)));
            return otherCount >= minOthers;
        };

    private static void ResolveBojukaBogEtb(GameState state, StackItem item, List<GameEvent> events)
    {
        var opponent = state.Players
            .Where(p => p.PlayerId != item.ControllerId && !p.HasLost)
            .OrderByDescending(p => p.Graveyard.Count)
            .FirstOrDefault();
        if (opponent is null) return;

        foreach (var cardId in opponent.Graveyard.ToArray())
        {
            state.MoveCardZone(cardId, Zone.Exile);
            events.Add(new ZoneChangedEvent(cardId, Zone.Graveyard, Zone.Exile));
        }
    }

    private static TriggerDefinition SncFetchTrigger(string key, string cardName, string[] subtypes) =>
        new(key, TriggerKind.EntersBattlefield, "ETB: Sacrificar, buscar básica girada y +1 vida",
            (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
            (s, i, e) =>
            {
                if (!s.Cards.TryGetValue(i.SourceInstanceId, out var c) || c.CurrentZone != Zone.Battlefield) return;
                PermanentLifecycleHelper.SacrificePermanent(s, c.InstanceId, e);
                ResourceEffectHandlers.RampLands(
                    s, i.ControllerId, 1, 0, entersTapped: true, subtypes, e,
                    sourceName: cardName, basicOnly: true, postResolveLifeDelta: 1);
            });

    private static TriggerDefinition BounceLandTrigger(string key) =>
        new(key, TriggerKind.EntersBattlefield, "ETB: Devolver tierra a mano",
            (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
            (s, i, e) =>
            {
                var landId = s.Battlefield.FirstOrDefault(id => id != i.SourceInstanceId && s.GetCard(id).ControllerId == i.ControllerId && CardTypeHelper.IsLand(s.GetCard(id).Definition));
                if (landId == 0) landId = i.SourceInstanceId;
                if (s.Cards.TryGetValue(landId, out var c) && c.CurrentZone == Zone.Battlefield)
                {
                    s.MoveCardZone(landId, Zone.Hand);
                    e.Add(new ZoneChangedEvent(landId, Zone.Battlefield, Zone.Hand));
                }
            });
}
