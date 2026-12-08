using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Disparadores específicos de mazos reales que requieren reglas de dominio (Devotion, Delirium,
/// zonas de lanzamiento, 2.º robo, counterspells, contadores agregados y reflexión de daño).
/// </summary>
internal static class DeckSpecificTriggerRegistry
{
    public static void Register(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        RegisterRakdosAndGroupSlug(map);
        RegisterUtilityAndCommanderEngines(map);
    }

    private static void RegisterRakdosAndGroupSlug(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        RegisterDrainOnAnyCreatureDies(map, "Blood Artist", "blood_artist_dies");
        RegisterDrainOnAnyCreatureDies(map, "Falkenrath Noble", "falkenrath_noble_dies");

        map["Gray Merchant of Asphodel"] =
        [
            new TriggerDefinition("gary_etb", TriggerKind.EntersBattlefield, "ETB: Drenar por Devoción a Negro",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                ResolveGrayMerchantEtb)
        ];

        map["Syr Konrad, the Grim"] =
        [
            new TriggerDefinition("konrad_dies", TriggerKind.Dies, "Otra criatura muere: 1 daño a cada oponente",
                (s, self, ev) => ev is ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } zc
                    && zc.CardInstanceId != self.InstanceId && CardFaceHelper.IsCreature(s.GetCard(zc.CardInstanceId)),
                (s, i, e) => TriggerHandlers.DamageEachOpponent(s, i.SourceInstanceId, i.ControllerId, 1, e)),
            new TriggerDefinition("konrad_to_gy", TriggerKind.CreatureToGraveyard, "Criatura al cementerio: 1 daño a cada oponente",
                (s, _, ev) => ev is ZoneChangedEvent { ToZone: Zone.Graveyard } zc
                    && zc.FromZone != Zone.Battlefield && CardTypeHelper.IsCreature(s.GetCard(zc.CardInstanceId).Definition),
                (s, i, e) => TriggerHandlers.DamageEachOpponent(s, i.SourceInstanceId, i.ControllerId, 1, e)),
            new TriggerDefinition("konrad_left_gy", TriggerKind.CardLeftGraveyard, "Criatura sale de tu cementerio: 1 daño a cada oponente",
                (s, self, ev) => ev is ZoneChangedEvent { FromZone: Zone.Graveyard } zc
                    && s.GetCard(zc.CardInstanceId).OwnerId == self.ControllerId
                    && CardTypeHelper.IsCreature(s.GetCard(zc.CardInstanceId).Definition),
                (s, i, e) => TriggerHandlers.DamageEachOpponent(s, i.SourceInstanceId, i.ControllerId, 1, e))
        ];

        map["Brash Taunter"] =
        [
            new TriggerDefinition("taunter_damaged", TriggerKind.DamageDealt, "Recibe daño: refleja ese daño a un oponente",
                (_, self, ev) => ev is DamageDealtEvent { Amount: > 0 } dd && dd.TargetId == self.InstanceId,
                (s, i, e) => TargetChoiceManager.Queue(
                    s, i.ControllerId, i.SourceInstanceId, "Brash Taunter",
                    $"Elige un oponente para recibir {i.TriggerValue} de daño",
                    TargetKind.Player, TargetChoiceEffectKind.DealDamage, i.TriggerValue, isOptional: false, e,
                    playerFilter: pid => pid != i.ControllerId))
        ];

        map["Fear of Burning Alive"] =
        [
            new TriggerDefinition("fear_burning_etb", TriggerKind.EntersBattlefield, "ETB: 4 daño a cada oponente",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => TriggerHandlers.DamageEachOpponent(s, i.SourceInstanceId, i.ControllerId, 4, e)),
            new TriggerDefinition("fear_burning_delirium", TriggerKind.DamageDealt, "Delirium: daño igual a criatura del oponente",
                (s, self, ev) => ev is DamageDealtEvent { IsCombatDamage: false, Amount: > 0 } dd
                    && s.Cards.TryGetValue(dd.SourceId, out var src) && src.ControllerId == self.ControllerId
                    && s.Players.Any(p => p.PlayerId == dd.TargetId && p.PlayerId != self.ControllerId && !p.HasLost)
                    && StaticPermissionRules.HasDelirium(s, self.ControllerId),
                (s, i, e) =>
                {
                    if (i.TriggeredPlayerId is not int victimId) return;
                    TargetChoiceManager.Queue(
                        s, i.ControllerId, i.SourceInstanceId, "Fear of Burning Alive",
                        $"Elige una criatura de J{victimId + 1} para {i.TriggerValue} de daño",
                        TargetKind.Creature, TargetChoiceEffectKind.DealDamage, i.TriggerValue, isOptional: false, e,
                        cardFilter: cid => s.GetCard(cid).ControllerId == victimId);
                })
        ];

        map["Roiling Vortex"] =
        [
            new TriggerDefinition("roiling_vortex_upkeep", TriggerKind.Upkeep, "Upkeep: 1 daño al jugador activo",
                (_, _, ev) => ev is PhaseChangedEvent { Step: TurnStep.Upkeep },
                (s, i, e) => InteractionEffectHandlers.DamageTarget(
                    s, i with { TargetIds = [s.Players[s.ActivePlayerIndex].PlayerId] }, 1, e)),
            new TriggerDefinition("roiling_vortex_free_cast", TriggerKind.SpellCast, "Hechizo sin pagar maná: 5 daño",
                (_, _, ev) => ev is SpellPutOnStackEvent { NoManaSpent: true },
                (s, i, e) =>
                {
                    if (i.TriggeredPlayerId is int casterId)
                        InteractionEffectHandlers.DamageTarget(s, i with { TargetIds = [casterId] }, 5, e);
                })
        ];

        map["All Will Be One"] =
        [
            new TriggerDefinition("all_will_be_one", TriggerKind.CountersAdded, "Contadores agregados: daño igual a oponente o su criatura",
                (_, self, ev) => ev is CountersAddedEvent { Amount: > 0 } ca && ca.ControllerId == self.ControllerId,
                (s, i, e) => TargetChoiceManager.Queue(
                    s, i.ControllerId, i.SourceInstanceId, "All Will Be One",
                    $"Elige un oponente o criatura rival para recibir {i.TriggerValue} de daño",
                    TargetKind.CreatureOrPlayer, TargetChoiceEffectKind.DealDamage, i.TriggerValue, isOptional: false, e,
                    playerFilter: pid => pid != i.ControllerId,
                    cardFilter: cid => s.GetCard(cid).ControllerId != i.ControllerId))
        ];
    }

    private static void RegisterUtilityAndCommanderEngines(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Garruk's Uprising"] =
        [
            new TriggerDefinition("garruks_uprising_etb", TriggerKind.EntersBattlefield, "ETB: Robar si controlas fuerza 4+",
                (s, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId
                    && s.Battlefield.Any(id =>
                    {
                        var c = s.GetCard(id);
                        return c.ControllerId == self.ControllerId
                            && CardCharacteristicEvaluator.IsCreature(s, c)
                            && CardCharacteristicEvaluator.GetEffectivePower(s, c) >= 4;
                    }),
                (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e)),
            new TriggerDefinition("garruks_uprising_power4", TriggerKind.EntersBattlefield, "Criatura 4+ entra: Robar 1 carta",
                (s, self, ev) => ev is PermanentEnteredBattlefieldEvent pe
                    && pe.ControllerId == self.ControllerId
                    && pe.PermanentId != self.InstanceId
                    && CardCharacteristicEvaluator.IsCreature(s, s.GetCard(pe.PermanentId))
                    && CardCharacteristicEvaluator.GetEffectivePower(s, s.GetCard(pe.PermanentId)) >= 4,
                (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))
        ];

        map["Vega, the Watcher"] =
        [
            new TriggerDefinition("vega_nonhand_cast", TriggerKind.SpellCast, "Hechizo fuera de mano: Robar 1 carta",
                (_, self, ev) => ev is SpellPutOnStackEvent sp && sp.ControllerId == self.ControllerId && sp.FromZone != Zone.Hand,
                (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))
        ];

        map["Baral, Chief of Compliance"] =
        [
            new TriggerDefinition("baral_counter_loot", TriggerKind.SpellCountered, "Contrarrestar: Robar 1 y descartar 1",
                (_, self, ev) => ev is SpellCounteredEvent sc && sc.CounteredByControllerId == self.ControllerId,
                (s, i, e) =>
                {
                    ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e);
                    CardChoiceManager.Queue(s, i.ControllerId, "Baral, Chief of Compliance",
                        "Elige 1 carta de tu mano para descartar", Zone.Hand, CardChoiceScope.Own,
                        new CardChoiceFilter(), CardChoiceOperation.Discard, 1, 1, e);
                })
        ];

        map["Faerie Mastermind"] =
        [
            new TriggerDefinition("faerie_second_draw", TriggerKind.CardDrawn, "Oponente roba su 2.ª carta: Robar 1",
                (s, self, ev) => ev is CardDrawnEvent cd
                    && cd.PlayerId != self.ControllerId
                    && s.GetPlayer(cd.PlayerId).CardsDrawnThisTurn == 2,
                (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))
        ];

        map["Baloth Prime"] =
        [
            new TriggerDefinition("baloth_prime_land_sac", TriggerKind.Sacrificed, "Sacrificas tierra: Beast 4/4 girado y enderezar",
                (_, self, ev) => ev is PermanentSacrificedEvent { WasLand: true } ps && ps.ControllerId == self.ControllerId,
                (s, i, e) =>
                {
                    ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Beast", 4, 4, e,
                        entersTapped: true, colors: ["G"]);
                    if (s.Cards.TryGetValue(i.SourceInstanceId, out var baloth) && baloth.CurrentZone == Zone.Battlefield && baloth.IsTapped)
                    {
                        baloth.IsTapped = false;
                        e.Add(new PermanentTappedEvent(baloth.InstanceId, false));
                    }
                })
        ];

        map["Ob Nixilis, Captive Kingpin"] =
        [
            new TriggerDefinition("ob_nixilis_one_life", TriggerKind.OpponentLostLife, "Oponente pierde exactamente 1 vida: +1/+1 y exiliar jugable",
                (_, self, ev) => ev is LifeChangedEvent lc && lc.PlayerId != self.ControllerId && (lc.OldLife - lc.NewLife) == 1,
                (s, i, e) =>
                {
                    if (s.Cards.TryGetValue(i.SourceInstanceId, out var ob) && ob.CurrentZone == Zone.Battlefield)
                        PermanentLifecycleHelper.AddCounters(ob, i.ControllerId, CounterType.PlusOnePlusOne, 1, e);
                    PermanentLifecycleHelper.ExileTopPlayable(s, i.ControllerId, 1, ExilePlayExpiry.EndOfAllowedPlayerNextTurn, e);
                })
        ];

        map["Evendo Brushrazer"] =
        [
            new TriggerDefinition("evendo_sac_nontoken", TriggerKind.Sacrificed, "Sacrificas no-token: exiliar carta superior jugable",
                (s, self, ev) => ev is PermanentSacrificedEvent ps && ps.ControllerId == self.ControllerId && !s.GetCard(ps.PermanentId).IsToken,
                (s, i, e) => PermanentLifecycleHelper.ExileTopPlayable(s, i.ControllerId, 1, ExilePlayExpiry.Indefinite, e))
        ];

        map["Pest"] =
        [
            new TriggerDefinition("pest_dies_gain_life", TriggerKind.Dies, "Muere: ganar 1 vida",
                (_, self, ev) => ev is ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } zc && zc.CardInstanceId == self.InstanceId,
                (s, i, e) => ResourceEffectHandlers.AdjustLife(s, s.GetPlayer(i.ControllerId), 1, e))
        ];

        map["Mightform Harmonizer"] =
        [
            new TriggerDefinition("mightform_landfall", TriggerKind.Landfall, "Landfall: duplicar fuerza de criatura controlada",
                (s, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.ControllerId == self.ControllerId && CardFaceHelper.IsLand(s.GetCard(pe.PermanentId)),
                (s, i, e) => TargetChoiceManager.Queue(
                    s, i.ControllerId, i.SourceInstanceId, "Mightform Harmonizer",
                    "Elige una criatura que controles para duplicar su fuerza hasta el final del turno",
                    TargetKind.ControlledCreature, TargetChoiceEffectKind.DoubleCreaturePower, 0, isOptional: false, e))
        ];
    }

    private static void RegisterDrainOnAnyCreatureDies(
        Dictionary<string, IReadOnlyList<TriggerDefinition>> map, string cardName, string key)
    {
        map[cardName] =
        [
            new TriggerDefinition(key, TriggerKind.Dies, "Criatura muere: drenar 1 vida a jugador objetivo",
                (s, _, ev) => ev is ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } zc
                    && CardFaceHelper.IsCreature(s.GetCard(zc.CardInstanceId)),
                (s, i, e) => TargetChoiceManager.Queue(
                    s, i.ControllerId, i.SourceInstanceId, cardName,
                    "Elige un jugador que pierda 1 vida (tú ganas 1 vida)",
                    TargetKind.Player, TargetChoiceEffectKind.DrainLife, 1, isOptional: false, e))
        ];
    }

    private static void ResolveGrayMerchantEtb(GameState state, StackItem item, List<GameEvent> events)
    {
        var devotion = StaticPermissionRules.CountDevotion(state, item.ControllerId, ManaColor.Black);
        if (devotion <= 0) return;
        var totalLost = 0;
        foreach (var opp in state.Players.Where(p => p.PlayerId != item.ControllerId && !p.HasLost))
        {
            ResourceEffectHandlers.AdjustLife(opp, -devotion, events);
            totalLost += devotion;
        }
        if (totalLost > 0) ResourceEffectHandlers.AdjustLife(state, state.GetPlayer(item.ControllerId), totalLost, events);
    }
}
