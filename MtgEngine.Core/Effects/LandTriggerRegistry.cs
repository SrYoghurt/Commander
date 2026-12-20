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
        map["Golgari Rot Farm"] = [BounceLandTrigger("rotfarm_etb", "Golgari Rot Farm")];
        map["Gruul Turf"] = [BounceLandTrigger("gruulturf_etb", "Gruul Turf")];
        map["Rakdos Carnarium"] = [BounceLandTrigger("carnarium_etb", "Rakdos Carnarium")];
        map["Azorius Chancery"] = [BounceLandTrigger("azorius_chancery_etb", "Azorius Chancery")];
        map["Dimir Aqueduct"] = [BounceLandTrigger("dimir_aqueduct_etb", "Dimir Aqueduct")];
        map["Cabaretti Courtyard"] = [SncFetchTrigger("cabaretti_etb", "Cabaretti Courtyard", ["Mountain", "Forest", "Plains"])];
        map["Maestros Theater"] = [SncFetchTrigger("maestros_etb", "Maestros Theater", ["Island", "Swamp", "Mountain"])];
        map["Riveteers Overlook"] = [SncFetchTrigger("riveteers_etb", "Riveteers Overlook", ["Swamp", "Mountain", "Forest"])];
        map["Brokers Hideout"] = [SncFetchTrigger("brokers_etb", "Brokers Hideout", ["Forest", "Plains", "Island"])];
        map["Obscura Storefront"] = [SncFetchTrigger("obscura_etb", "Obscura Storefront", ["Plains", "Island", "Swamp"])];

        map["Horizon Explorer"] =
        [
            new TriggerDefinition("horizon_explorer_atk", TriggerKind.Attacks, "Ataque: Crear token Lander",
                (s, self, ev) => ev is AttackersDeclaredEvent && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId,
                (s, i, e) => ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Lander", 0, 0, e, "Artifact Token — Lander"))
        ];

        map["Binding the Old Gods"] =
        [
            new TriggerDefinition("binding_saga_i", TriggerKind.EntersBattlefield, "Cap. I: Destruir no-tierra rival",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                ResolveBindingChapterOne),
            new TriggerDefinition("binding_saga_step", TriggerKind.PrecombatMain, "Saga: Avanzar capítulo (II: Buscar Forest / III: Deathtouch)",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.Main1 } && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId,
                ResolveBindingNextChapter)
        ];

        map["Bloodfell Caves"] =
        [
            new TriggerDefinition("bloodfell_etb", TriggerKind.EntersBattlefield, "ETB: +1 vida",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => ResourceEffectHandlers.AdjustLife(s, s.GetPlayer(i.ControllerId), 1, e))
        ];

        map["Jungle Hollow"] =
        [
            new TriggerDefinition("jungle_hollow_etb", TriggerKind.EntersBattlefield, "ETB: +1 vida",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => ResourceEffectHandlers.AdjustLife(s, s.GetPlayer(i.ControllerId), 1, e))
        ];

        map["Temple of Malady"] =
        [
            new TriggerDefinition("temple_malady_etb", TriggerKind.EntersBattlefield, "ETB: Scry 1",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => CardChoiceManager.QueueScry(s, i.ControllerId, "Temple of Malady", 1, e))
        ];

        map["Raging Ravine"] =
        [
            new TriggerDefinition("raging_ravine_atk", TriggerKind.Attacks, "Ataque: +1/+1 contador",
                (_, self, ev) => ev is AttackersDeclaredEvent ad && ad.AttackerToDefenderMap.ContainsKey(self.InstanceId),
                (s, i, _) => { if (s.Cards.TryGetValue(i.SourceInstanceId, out var c) && c.CurrentZone == Zone.Battlefield) c.Counters[CounterType.PlusOnePlusOne] = c.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne, 0) + 1; })
        ];

        map["Bojuka Bog"] =
        [
            new TriggerDefinition("bojuka_etb", TriggerKind.EntersBattlefield, "ETB: Exiliar cementerio de oponente",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                ResolveBojukaBogEtb)
        ];

        map["Valakut, the Molten Pinnacle"] =
        [
            new TriggerDefinition("valakut_mountain", TriggerKind.Landfall, "Mountain ETB (5+ otras): 3 daño a cualquier objetivo",
                IsOwnOtherSubtypeLandEntered("Mountain", 5),
                (s, i, e) => TargetChoiceManager.Queue(
                    s, i.ControllerId, i.SourceInstanceId, "Valakut, the Molten Pinnacle",
                    "Puedes elegir cualquier objetivo (jugador o criatura) para 3 de daño",
                    TargetKind.CreatureOrPlayer, TargetChoiceEffectKind.DealDamage, 3, isOptional: true, e))
        ];

        map["Roiling Canopy"] =
        [
            new TriggerDefinition("roiling_canopy_forest", TriggerKind.Landfall, "Forest ETB (5+ otros): +3/+3 a criatura",
                IsOwnOtherSubtypeLandEntered("Forest", 5),
                (s, i, e) => CardChoiceManager.Queue(
                    s, i.ControllerId, "Roiling Canopy", "Elige una criatura para darle +3/+3 hasta fin de turno",
                    Zone.Battlefield, CardChoiceScope.AnyPlayer, new CardChoiceFilter(Types: ["Creature"], RequireTargetable: true),
                    CardChoiceOperation.SelectOnly, 1, 1, e,
                    CardChoiceContinuations.PumpUntilEndOfTurnFor(i.ControllerId, 3, 3)))
        ];

        map["Imperial Recruiter"] =
        [
            EtbSearch("imperial_recruiter_etb", "Imperial Recruiter", "ETB: Buscar criatura fuerza <= 2",
                "Elige hasta 1 criatura con fuerza <= 2 (va a tu mano)", LibrarySearchFilterKind.CreatureMaxPower, LibrarySearchDestination.Hand, maxNumericValue: 2)
        ];
        map["Recruiter of the Guard"] =
        [
            EtbSearch("recruiter_guard_etb", "Recruiter of the Guard", "ETB: Buscar criatura resistencia <= 2",
                "Elige hasta 1 criatura con resistencia <= 2 (va a tu mano)", LibrarySearchFilterKind.CreatureMaxToughness, LibrarySearchDestination.Hand, maxNumericValue: 2)
        ];
        map["Spellseeker"] =
        [
            EtbSearch("spellseeker_etb", "Spellseeker", "ETB: Buscar instant/conjuro MV <= 2",
                "Elige hasta 1 Instantáneo o Conjuro con MV <= 2 (va a tu mano)", LibrarySearchFilterKind.InstantOrSorceryMaxManaValue, LibrarySearchDestination.Hand, maxNumericValue: 2)
        ];
        map["Trinket Mage"] =
        [
            EtbSearch("trinket_mage_etb", "Trinket Mage", "ETB: Buscar artefacto MV <= 1",
                "Elige hasta 1 Artefacto con MV <= 1 (va a tu mano)", LibrarySearchFilterKind.ArtifactMaxManaValue, LibrarySearchDestination.Hand, maxNumericValue: 1)
        ];
        map["Tribute Mage"] =
        [
            EtbSearch("tribute_mage_etb", "Tribute Mage", "ETB: Buscar artefacto MV = 2",
                "Elige hasta 1 Artefacto con MV exacto 2 (va a tu mano)", LibrarySearchFilterKind.ArtifactExactManaValue, LibrarySearchDestination.Hand, maxNumericValue: 2)
        ];
        map["Trophy Mage"] =
        [
            EtbSearch("trophy_mage_etb", "Trophy Mage", "ETB: Buscar artefacto MV = 3",
                "Elige hasta 1 Artefacto con MV exacto 3 (va a tu mano)", LibrarySearchFilterKind.ArtifactExactManaValue, LibrarySearchDestination.Hand, maxNumericValue: 3)
        ];
        map["Wood Elves"] =
        [
            new TriggerDefinition("wood_elves_etb", TriggerKind.EntersBattlefield, "ETB: Buscar Forest al campo",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, entersTapped: false, ["Forest"], e, "Wood Elves"))
        ];
        map["Mosswort Bridge"] = [HideawayTrigger("mosswort_hideaway", "Mosswort Bridge")];
        map["Spinerock Knoll"] = [HideawayTrigger("spinerock_hideaway", "Spinerock Knoll")];
    }

    private static TriggerDefinition EtbSearch(
        string key, string cardName, string label, string prompt,
        LibrarySearchFilterKind filterKind, LibrarySearchDestination dest, int maxNumericValue = 0) =>
        new(key, TriggerKind.EntersBattlefield, label,
            (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
            (s, i, e) => LibrarySearchManager.QueueSearch(s, i.ControllerId, cardName, prompt, filterKind, dest, 1, e, maxNumericValue: maxNumericValue));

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

    private static void ResolveBindingChapterOne(GameState state, StackItem item, List<GameEvent> events)
    {
        if (state.Cards.TryGetValue(item.SourceInstanceId, out var saga) && saga.CurrentZone == Zone.Battlefield)
            saga.Counters[CounterType.Lore] = 1;

        CardChoiceManager.Queue(
            state, item.ControllerId, "Binding the Old Gods",
            "Elige un permanente no-tierra que controle un oponente para destruirlo",
            Zone.Battlefield, CardChoiceScope.Opponents,
            new CardChoiceFilter(ExcludeTypes: ["Land"], RequireTargetable: true),
            CardChoiceOperation.Destroy, 1, 1, events);
    }

    private static void ResolveBindingNextChapter(GameState state, StackItem item, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(item.SourceInstanceId, out var saga) || saga.CurrentZone != Zone.Battlefield) return;
        var nextLore = saga.Counters.GetValueOrDefault(CounterType.Lore, 1) + 1;
        saga.Counters[CounterType.Lore] = nextLore;

        if (nextLore == 2)
        {
            ResourceEffectHandlers.RampLands(state, item.ControllerId, 1, 0, entersTapped: true, ["Forest"], events, "Binding the Old Gods");
            return;
        }

        if (nextLore < 3) return;
        foreach (var id in state.Battlefield)
        {
            var c = state.GetCard(id);
            if (c.ControllerId == item.ControllerId && CardCharacteristicEvaluator.IsCreature(state, c))
                c.UntilEndOfTurnKeywords.Add("Deathtouch");
        }
        PermanentLifecycleHelper.SacrificePermanent(state, saga.InstanceId, events);
    }

    private static void ResolveBojukaBogEtb(GameState state, StackItem item, List<GameEvent> events) =>
        TargetChoiceManager.Queue(
            state, item.ControllerId, item.SourceInstanceId, "Bojuka Bog",
            "Elige un jugador objetivo para exiliar su cementerio",
            TargetKind.Player, TargetChoiceEffectKind.ExilePlayerGraveyard, 0, isOptional: false, events);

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

    /// <summary>
    /// Tierra de rebote: al entrar, el controlador elige una tierra que controle (la propia incluida) y la devuelve a su mano.
    /// Si la propia tierra es la única, se devuelve sin prompt.
    /// </summary>
    private static TriggerDefinition HideawayTrigger(string key, string cardName) =>
        new(key, TriggerKind.EntersBattlefield, "Hideaway 4: Exiliar 1 de las 4 superiores",
            (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
            (s, i, e) =>
            {
                var lib = s.GetPlayer(i.ControllerId).Library;
                var take = Math.Min(4, lib.Count);
                if (take == 0) return;
                var topIds = Enumerable.Range(1, take).Select(off => lib[^off]).ToArray();
                CardChoiceManager.Queue(
                    s, i.ControllerId, cardName, "Hideaway 4: elige 1 carta para exiliar (el resto va al fondo)",
                    Zone.Library, CardChoiceScope.Own, new CardChoiceFilter(IncludeCardIds: topIds, OnlyIncludedIds: true),
                    CardChoiceOperation.Exile, 1, 1, e,
                    CardChoiceContinuations.HideawayLinkAndBottomRestFor(i.ControllerId, i.SourceInstanceId, topIds));
            });

    private static TriggerDefinition BounceLandTrigger(string key, string cardName) =>
        new(key, TriggerKind.EntersBattlefield, "ETB: Devolver tierra a mano",
            (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
            (s, i, e) => CardChoiceManager.Queue(
                s, i.ControllerId, cardName, "Elige una tierra que controles para devolverla a tu mano",
                Zone.Battlefield, CardChoiceScope.Own, new CardChoiceFilter(Types: ["Land"]),
                CardChoiceOperation.ReturnToHand, 1, 1, e));
}
