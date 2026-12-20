using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: Permanentes, triggers y habilidades otorgadas de Multiverse_Reforged.txt
/// (As Foretold, Astral Cornucopia, Gideon's Memorial, Ichormoon Gauntlet, Oath of Teferi,
/// One with the Multiverse, Phial of Galadriel, The Meathook Massacre y los tres Way of ...).
/// </summary>
internal static class MultiverseCompletionPermanentRules
{
    public static void RegisterActivatedAbilities(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Astral Cornucopia"] =
        [
            new ActivatedAbilityDefinition(
                0, "{T}: Añadir un maná de un color por cada contador Charge",
                RequiresTap: true, IsManaAbility: true, RequiresManaColorChoice: true,
                Resolve: (s, i, choice, e) =>
                {
                    var charges = s.GetCard(i.SourceInstanceId).Counters.GetValueOrDefault(CounterType.Charge);
                    if (charges > 0 && choice is { } c && c != ManaColor.Colorless)
                        ResourceEffectHandlers.AddMana(s, i.ControllerId, c, charges, e);
                })
        ];

        map["Gideon's Memorial"] =
        [
            new ActivatedAbilityDefinition(
                0, "{T}: Añadir un maná de cualquier color (solo hechizos planeswalker)",
                RequiresTap: true, IsManaAbility: true, RequiresManaColorChoice: true,
                Resolve: (s, i, choice, e) =>
                {
                    if (choice is { } c && c != ManaColor.Colorless)
                        AddPlaneswalkerMana(s, i.ControllerId, c, 1, e);
                })
        ];

        map["Jace"] =
        [
            new ActivatedAbilityDefinition(0, "-1: Surveil 1", LoyaltyDelta: -1, SorcerySpeedOnly: true,
                Resolve: (s, i, _, e) => CardChoiceManager.QueueSurveil(s, i.ControllerId, "Jace", 1, e)),
            new ActivatedAbilityDefinition(1, "-3: Robar 1 carta", LoyaltyDelta: -3, SorcerySpeedOnly: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))
        ];
    }

    public static void RegisterTriggers(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["As Foretold"] =
        [
            new TriggerDefinition("as_foretold_upkeep", TriggerKind.Upkeep, "Upkeep: poner un contador Time",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.Upkeep }
                    && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId,
                (s, i, e) =>
                {
                    if (s.Cards.TryGetValue(i.SourceInstanceId, out var c) && c.CurrentZone == Zone.Battlefield)
                        PermanentLifecycleHelper.AddCounters(c, i.ControllerId, CounterType.Time, 1, e);
                })
        ];

        map["Ichormoon Gauntlet"] =
        [
            new TriggerDefinition("ichormoon_noncreature_counter", TriggerKind.SpellCast,
                "Hechizo no criatura: añadir un contador a permanente objetivo",
                (s, self, ev) => ev is SpellPutOnStackEvent sp && sp.ControllerId == self.ControllerId
                    && NewDeckCommanderTriggerRules.IsNotCopy(s, sp)
                    && !CardTypeHelper.IsCreature(s.GetCard(sp.CardInstanceId).Definition),
                (s, i, e) =>
                {
                    var hasCountered = s.Battlefield.Any(id =>
                        s.GetCard(id).Counters.Values.Any(v => v > 0)
                        && SpellTargetValidator.IsTargetStillLegal(s, i.ControllerId, TargetKind.Permanent, id));
                    if (!hasCountered) return;
                    TargetChoiceManager.Queue(
                        s, i.ControllerId, i.SourceInstanceId, "Ichormoon Gauntlet",
                        "Elige un permanente con contadores para poner uno adicional",
                        TargetKind.Permanent, TargetChoiceEffectKind.IchormoonAddCounter, 1, isOptional: false, e,
                        cardFilter: id => s.GetCard(id).Counters.Values.Any(v => v > 0));
                })
        ];

        map["Oath of Teferi"] =
        [
            new TriggerDefinition("oath_teferi_etb", TriggerKind.EntersBattlefield,
                "ETB: exiliar otro permanente propio hasta el próximo End Step",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) =>
                {
                    var hasOther = s.Battlefield.Any(id => id != i.SourceInstanceId && s.GetCard(id).ControllerId == i.ControllerId);
                    if (!hasOther) return;
                    TargetChoiceManager.Queue(
                        s, i.ControllerId, i.SourceInstanceId, "Oath of Teferi",
                        "Elige otro permanente que controles para exiliar hasta el próximo End Step",
                        TargetKind.Permanent, TargetChoiceEffectKind.OathOfTeferiFlicker, 0, isOptional: false, e,
                        cardFilter: id => id != i.SourceInstanceId && s.GetCard(id).ControllerId == i.ControllerId);
                })
        ];

        map["The Meathook Massacre"] =
        [
            new TriggerDefinition("meathook_etb", TriggerKind.EntersBattlefield, "ETB: todas las criaturas -X/-X",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, _) =>
                {
                    var x = s.Cards.TryGetValue(i.SourceInstanceId, out var c) ? c.EnteredXValue : 0;
                    if (x <= 0) return;
                    foreach (var id in s.Battlefield)
                    {
                        var perm = s.GetCard(id);
                        if (!CardCharacteristicEvaluator.IsCreature(s, perm)) continue;
                        perm.UntilEndOfTurnPowerBonus -= x;
                        perm.UntilEndOfTurnToughnessBonus -= x;
                    }
                }),
            new TriggerDefinition("meathook_creature_dies", TriggerKind.Dies, "Muere criatura: drenaje / vida",
                (s, self, ev) => ev is ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } zc
                    && CardTypeHelper.IsCreature(s.GetCard(zc.CardInstanceId).Definition),
                (s, i, e) =>
                {
                    if (i.TriggeredPlayerId == i.ControllerId)
                    {
                        foreach (var opp in s.Players.Where(p => p.PlayerId != i.ControllerId && !p.HasLost))
                            ResourceEffectHandlers.AdjustLife(opp, -1, e);
                    }
                    else
                    {
                        ResourceEffectHandlers.AdjustLife(s, s.GetPlayer(i.ControllerId), 1, e);
                    }
                })
        ];

        map["Way of the Mentor"] = [EmpowerJaceEtb("way_mentor_etb", 5)];
        map["Way of the Necromancer"] =
        [
            EmpowerJaceEtb("way_necromancer_etb", 2),
            new TriggerDefinition("way_necromancer_dies", TriggerKind.Dies, "Muere criatura propia: +1 lealtad a tus PWs",
                (s, self, ev) => ev is ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } zc
                    && s.GetCard(zc.CardInstanceId).LastBattlefieldControllerId == self.ControllerId
                    && CardTypeHelper.IsCreature(s.GetCard(zc.CardInstanceId).Definition),
                (s, i, e) => AddLoyaltyToAllControlledPlaneswalkers(s, i.ControllerId, e))
        ];
        map["Way of the Pyromancer"] = [EmpowerJaceEtb("way_pyromancer_etb", 2)];
    }

    public static IReadOnlyList<ActivatedAbilityDefinition> AppendGrantedPlaneswalkerAbilities(
        GameState state, CardInstance card, IReadOnlyList<ActivatedAbilityDefinition> current)
    {
        if (!CardFaceHelper.IsPlaneswalker(card)) return current;
        var list = current.ToList();
        var nextIndex = list.Select(a => a.Index).DefaultIfEmpty(-1).Max() + 1;
        if (ControlsCard(state, card.ControllerId, "Ichormoon Gauntlet"))
        {
            list.Add(new ActivatedAbilityDefinition(nextIndex++, "0: Proliferar (Ichormoon Gauntlet)", LoyaltyDelta: 0, SorcerySpeedOnly: true,
                Resolve: (s, i, _, e) => ProliferateAllControlled(s, i.ControllerId, e)));
            list.Add(new ActivatedAbilityDefinition(nextIndex++, "-12: Turno extra (Ichormoon Gauntlet)", LoyaltyDelta: -12, SorcerySpeedOnly: true,
                Resolve: (s, i, _, _) => s.ExtraTurnPlayerIds.Add(i.ControllerId)));
        }
        if (ControlsCard(state, card.ControllerId, "Way of the Pyromancer"))
        {
            list.Add(new ActivatedAbilityDefinition(nextIndex++, "+1: Añadir {R} (Way of the Pyromancer)", LoyaltyDelta: 1, SorcerySpeedOnly: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Red, 1, e)));
        }
        return list;
    }

    public static bool ControlsCard(GameState state, int controllerId, string cardName) =>
        state.Battlefield.Any(id =>
            state.GetCard(id).ControllerId == controllerId
            && CardFaceHelper.GetName(state.GetCard(id)).Equals(cardName, StringComparison.OrdinalIgnoreCase));

    public static int GetMaxLoyaltyActivationsPerTurn(GameState state, int controllerId) =>
        ControlsCard(state, controllerId, "Oath of Teferi") ? 2 : 1;

    public static void HandleDynamicLifeGainAndEndStep(GameState state, GameEvent ev, List<GameEvent> events)
    {
        if (ev is LifeChangedEvent lc && lc.NewLife > lc.OldLife && ControlsCard(state, lc.PlayerId, "Way of the Mentor"))
            AddLoyaltyToAllControlledPlaneswalkers(state, lc.PlayerId, events);

        if (ev is PhaseChangedEvent { Step: TurnStep.EndStep })
        {
            foreach (var player in state.Players)
            {
                foreach (var cardId in player.OathOfTeferiReturnCardIds.ToArray())
                {
                    player.OathOfTeferiReturnCardIds.Remove(cardId);
                    if (!state.Cards.TryGetValue(cardId, out var c) || c.CurrentZone != Zone.Exile) continue;
                    state.MoveCardZone(cardId, Zone.Battlefield);
                    c.ControllerId = c.OwnerId;
                    PermanentLifecycleHelper.InitializeEntersBattlefieldCounters(c, 0, state);
                    events.Add(new ZoneChangedEvent(cardId, Zone.Exile, Zone.Battlefield));
                    events.Add(new PermanentEnteredBattlefieldEvent(cardId, CardFaceHelper.GetName(c), c.ControllerId, c.IsTapped));
                }
            }
        }
    }

    public static void AddPlaneswalkerMana(GameState state, int playerId, ManaColor color, int amount, List<GameEvent> events)
    {
        if (amount <= 0) return;
        state.GetPlayer(playerId).PlaneswalkerSpellManaPool.Add(color, amount);
        events.Add(new ManaAddedEvent(playerId, color, amount));
    }

    public static void AddLegendaryMana(GameState state, int playerId, ManaColor color, int amount, List<GameEvent> events)
    {
        if (amount <= 0) return;
        state.GetPlayer(playerId).LegendarySpellManaPool.Add(color, amount);
        events.Add(new ManaAddedEvent(playerId, color, amount));
    }

    private static TriggerDefinition EmpowerJaceEtb(string key, int loyalty) =>
        new(key, TriggerKind.EntersBattlefield, $"ETB: Empower Jace {loyalty}",
            (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
            (s, i, e) => MultiverseLandRules.EmpowerJace(s, i.ControllerId, loyalty, e));

    private static void AddLoyaltyToAllControlledPlaneswalkers(GameState state, int controllerId, List<GameEvent> events) =>
        MultiverseLandRules.AddLoyaltyToAllControlledPlaneswalkers(state, controllerId, events);

    private static void ProliferateAllControlled(GameState state, int controllerId, List<GameEvent> events) =>
        MultiverseLandRules.ProliferateAllControlled(state, controllerId, events);
}
