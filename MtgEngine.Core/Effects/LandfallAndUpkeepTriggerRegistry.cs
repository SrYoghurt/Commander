using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Registro de disparadores Landfall, cementerio y mantenimiento (Nivel 4).
/// </summary>
internal static class LandfallAndUpkeepTriggerRegistry
{
    public static void Register(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        RegisterLandfall(map);
        RegisterUpkeepAndEtb(map);
    }

    private static void RegisterLandfall(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Lotus Cobra"] =
        [
            new TriggerDefinition("lotus_cobra_landfall", TriggerKind.Landfall, "Landfall: +1 maná",
                IsOwnLandEntered, (s, i, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Green, 1, e))
        ];

        map["Tireless Provisioner"] =
        [
            new TriggerDefinition("provisioner_landfall", TriggerKind.Landfall, "Landfall: Crear Treasure",
                IsOwnLandEntered, (s, i, e) => ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Treasure", 0, 0, e, "Artifact Token — Treasure"))
        ];

        map["Tireless Tracker"] =
        [
            new TriggerDefinition("tracker_landfall", TriggerKind.Landfall, "Landfall: Crear Clue",
                IsOwnLandEntered, (s, i, e) => ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Clue", 0, 0, e, "Artifact Token — Clue")),
            new TriggerDefinition("tracker_clue_sac", TriggerKind.Sacrificed, "Clue sacrificado: +1/+1",
                (_, self, ev) => ev is PermanentSacrificedEvent ps && ps.ControllerId == self.ControllerId && ps.CardName.Equals("Clue", StringComparison.OrdinalIgnoreCase),
                (s, i, _) => { if (s.Cards.TryGetValue(i.SourceInstanceId, out var t) && t.CurrentZone == Zone.Battlefield) t.Counters[CounterType.PlusOnePlusOne] = t.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne, 0) + 1; })
        ];

        map["Rampaging Baloths"] =
        [
            new TriggerDefinition("baloths_landfall", TriggerKind.Landfall, "Landfall: Crear Beast 4/4",
                IsOwnLandEntered, (s, i, e) => ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Beast", 4, 4, e))
        ];

        map["Avenger of Zendikar"] =
        [
            new TriggerDefinition("avenger_etb", TriggerKind.EntersBattlefield, "ETB: Crear Plants 0/1 por tierra",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                TriggerHandlers.ResolveAvengerEtb),
            new TriggerDefinition("avenger_landfall", TriggerKind.Landfall, "Landfall: +1/+1 a tus Plants",
                IsOwnLandEntered, TriggerHandlers.ResolveAvengerLandfall)
        ];

        map["Omnath, Locus of Rage"] =
        [
            new TriggerDefinition("omnath_landfall", TriggerKind.Landfall, "Landfall: Crear Elemental 5/5",
                IsOwnLandEntered, (s, i, e) => ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Elemental", 5, 5, e)),
            new TriggerDefinition("omnath_dies", TriggerKind.Dies, "Elemental murió: 3 daño a oponente",
                (s, self, ev) => ev is ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } zc
                    && s.GetCard(zc.CardInstanceId).ControllerId == self.ControllerId
                    && (zc.CardInstanceId == self.InstanceId || s.GetCard(zc.CardInstanceId).Definition.Subtypes.Any(st => st.Equals("Elemental", StringComparison.OrdinalIgnoreCase))),
                (s, i, e) => TriggerHandlers.DamageDefaultOpponent(s, i.SourceInstanceId, i.ControllerId, 3, e))
        ];

        map["Scute Swarm"] =
        [
            new TriggerDefinition("scute_landfall", TriggerKind.Landfall, "Landfall: Crear Insect 1/1",
                IsOwnLandEntered, (s, i, e) => ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Insect", 1, 1, e))
        ];
    }

    private static void RegisterUpkeepAndEtb(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["The Gitrog Monster"] =
        [
            new TriggerDefinition("gitrog_upkeep", TriggerKind.Upkeep, "Upkeep: Sacrificar tierra o Gitrog",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.Upkeep } && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId,
                TriggerHandlers.ResolveGitrogUpkeep),
            new TriggerDefinition("gitrog_land_gy", TriggerKind.LandToGraveyard, "Tierra al cementerio: Robar carta",
                (s, self, ev) => ev is ZoneChangedEvent { ToZone: Zone.Graveyard } zc && s.GetCard(zc.CardInstanceId).OwnerId == self.ControllerId && CardTypeHelper.IsLand(s.GetCard(zc.CardInstanceId).Definition),
                (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))
        ];

        map["Solemn Simulacrum"] =
        [
            new TriggerDefinition("solemn_etb", TriggerKind.EntersBattlefield, "ETB: Buscar tierra básica girada",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, entersTapped: true, null, e)),
            new TriggerDefinition("solemn_dies", TriggerKind.Dies, "Muere: Robar 1 carta",
                (_, self, ev) => ev is ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } zc && zc.CardInstanceId == self.InstanceId,
                (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))
        ];

        map["Lumra, Bellow of the Woods"] =
        [
            new TriggerDefinition("lumra_etb", TriggerKind.EntersBattlefield, "ETB: Mill 4 y devolver tierras",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                TriggerHandlers.ResolveLumraEtb)
        ];

        map["Aftermath Analyst"] =
        [
            new TriggerDefinition("analyst_etb", TriggerKind.EntersBattlefield, "ETB: Mill 3 cartas",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => PermanentLifecycleHelper.MillCards(s, i.ControllerId, 3, e))
        ];

        map["Impulsive Pilferer"] =
        [
            new TriggerDefinition("pilferer_dies", TriggerKind.Dies, "Muere: Crear Treasure",
                (_, self, ev) => ev is ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } zc && zc.CardInstanceId == self.InstanceId,
                (s, i, e) => ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Treasure", 0, 0, e, "Artifact Token — Treasure"))
        ];

        map["Phyrexian Arena"] =
        [
            new TriggerDefinition("arena_upkeep", TriggerKind.Upkeep, "Upkeep: Robar 1 carta, perder 1 vida",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.Upkeep } && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId,
                (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 1, e))
        ];

        map["Mindsplice Apparatus"] =
        [
            new TriggerDefinition("mindsplice_upkeep", TriggerKind.Upkeep, "Upkeep: +1 contador Oil",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.Upkeep } && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId,
                (s, i, _) => { if (s.Cards.TryGetValue(i.SourceInstanceId, out var m) && m.CurrentZone == Zone.Battlefield) m.Counters[CounterType.Oil] = m.Counters.GetValueOrDefault(CounterType.Oil, 0) + 1; })
        ];

        map["Spelunking"] =
        [
            new TriggerDefinition("spelunking_etb", TriggerKind.EntersBattlefield, "ETB: Robar 1 carta",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))
        ];

        map["Soul of Windgrace"] =
        [
            new TriggerDefinition("soul_windgrace_etb", TriggerKind.EntersBattlefield, "ETB: Tierra del cementerio al campo girada",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                ResolveSoulOfWindgraceLand),
            new TriggerDefinition("soul_windgrace_atk", TriggerKind.Attacks, "Ataque: Tierra del cementerio al campo girada",
                (_, self, ev) => ev is AttackersDeclaredEvent ad && ad.AttackerToDefenderMap.ContainsKey(self.InstanceId),
                ResolveSoulOfWindgraceLand)
        ];

        map["Golgari Rot Farm"] = [BounceLandTrigger("rotfarm_etb")];
        map["Gruul Turf"] = [BounceLandTrigger("gruulturf_etb")];
        map["Rakdos Carnarium"] = [BounceLandTrigger("carnarium_etb")];
        map["Cabaretti Courtyard"] = [SncFetchTrigger("cabaretti_etb", ["Mountain", "Forest", "Plains"])];
        map["Maestros Theater"] = [SncFetchTrigger("maestros_etb", ["Island", "Swamp", "Mountain"])];
        map["Riveteers Overlook"] = [SncFetchTrigger("riveteers_etb", ["Swamp", "Mountain", "Forest"])];
        RegisterPermanentExtras(map);
    }

    private static void RegisterPermanentExtras(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Titania, Protector of Argoth"] =
        [
            new TriggerDefinition("titania_etb", TriggerKind.EntersBattlefield, "ETB: Devolver tierra del cementerio",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                ResolveOwnGraveyardLandToBattlefield),
            new TriggerDefinition("titania_land_gy", TriggerKind.LandToGraveyard, "Tierra al cementerio: Elemental 5/3",
                (s, self, ev) => ev is ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } zc
                    && s.GetCard(zc.CardInstanceId).OwnerId == self.ControllerId
                    && CardTypeHelper.IsLand(s.GetCard(zc.CardInstanceId).Definition),
                (s, i, e) => ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Elemental", 5, 3, e))
        ];

        map["World Shaper"] =
        [
            new TriggerDefinition("world_shaper_atk", TriggerKind.Attacks, "Ataque: Mill 3",
                (_, self, ev) => ev is AttackersDeclaredEvent ad && ad.AttackerToDefenderMap.ContainsKey(self.InstanceId),
                (s, i, e) => PermanentLifecycleHelper.MillCards(s, i.ControllerId, 3, e)),
            new TriggerDefinition("world_shaper_dies", TriggerKind.Dies, "Muere: Devolver todas las tierras",
                (_, self, ev) => ev is ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } zc && zc.CardInstanceId == self.InstanceId,
                (s, i, e) => DeckSpellHandlers.ReturnAllLandsFromGraveyard(s, i.ControllerId, e))
        ];

        map["Massacre Wurm"] =
        [
            new TriggerDefinition("massacre_wurm_etb", TriggerKind.EntersBattlefield, "ETB: Criaturas rivales -2/-2",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, _) => { foreach (var id in s.Battlefield) { var c = s.GetCard(id); if (c.ControllerId != i.ControllerId && CardTypeHelper.IsCreature(c.Definition)) { c.UntilEndOfTurnPowerBonus -= 2; c.UntilEndOfTurnToughnessBonus -= 2; } } }),
            new TriggerDefinition("massacre_wurm_dies", TriggerKind.Dies, "Criatura rival muere: pierde 2 vidas",
                (s, self, ev) => ev is ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } zc
                    && s.GetCard(zc.CardInstanceId).ControllerId != self.ControllerId && CardTypeHelper.IsCreature(s.GetCard(zc.CardInstanceId).Definition),
                (s, i, e) => { var opp = s.Players.FirstOrDefault(p => p.PlayerId != i.ControllerId && !p.HasLost); if (opp is not null) ResourceEffectHandlers.AdjustLife(opp, -2, e); })
        ];

        map["Herald of the Pantheon"] = [new TriggerDefinition("herald_ench", TriggerKind.SpellCast, "Hechizo Encantamiento: +1 vida",
            (s, self, ev) => ev is SpellPutOnStackEvent sp && sp.ControllerId == self.ControllerId && CardTypeHelper.HasType(s.GetCard(sp.CardInstanceId).Definition, "Enchantment"),
            (s, i, e) => ResourceEffectHandlers.AdjustLife(s.GetPlayer(i.ControllerId), 1, e))];

        map["Mahadi, Emporium Master"] = [new TriggerDefinition("mahadi_end", TriggerKind.EndStep, "End Step: Treasure por criatura muerta",
            (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.EndStep } && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId && s.CreaturesDiedThisTurnCount > 0,
            (s, i, e) => { for (var k = 0; k < s.CreaturesDiedThisTurnCount; k++) ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Treasure", 0, 0, e, "Artifact Token — Treasure"); })];
    }

    private static TriggerDefinition SncFetchTrigger(string key, string[] subtypes) =>
        new(key, TriggerKind.EntersBattlefield, "ETB: Sacrificar, buscar básica girada y +1 vida",
            (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
            (s, i, e) =>
            {
                if (!s.Cards.TryGetValue(i.SourceInstanceId, out var c) || c.CurrentZone != Zone.Battlefield) return;
                PermanentLifecycleHelper.SacrificePermanent(s, c.InstanceId, e);
                ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, entersTapped: true, subtypes, e);
                ResourceEffectHandlers.AdjustLife(s.GetPlayer(i.ControllerId), 1, e);
            });

    private static void ResolveOwnGraveyardLandToBattlefield(GameState state, StackItem item, List<GameEvent> events)
    {
        var landId = state.GetPlayer(item.ControllerId).Graveyard.FirstOrDefault(id => CardTypeHelper.IsLand(state.GetCard(id).Definition));
        if (landId != 0) PermanentLifecycleHelper.ReturnCardFromGraveyardToBattlefield(state, landId, item.ControllerId, entersTapped: false, events);
    }

    private static void ResolveSoulOfWindgraceLand(GameState state, StackItem item, List<GameEvent> events)
    {
        var landId = state.Players
            .SelectMany(p => p.Graveyard)
            .FirstOrDefault(id => CardTypeHelper.IsLand(state.GetCard(id).Definition));
        if (landId != 0)
        {
            PermanentLifecycleHelper.ReturnCardFromGraveyardToBattlefield(state, landId, item.ControllerId, entersTapped: true, events);
        }
    }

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

    private static bool IsOwnLandEntered(GameState state, CardInstance self, GameEvent ev) =>
        ev is PermanentEnteredBattlefieldEvent pe
        && pe.ControllerId == self.ControllerId
        && CardFaceHelper.IsLand(state.GetCard(pe.PermanentId));
}
