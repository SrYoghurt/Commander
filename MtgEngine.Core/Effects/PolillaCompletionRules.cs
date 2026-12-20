using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: Cartas de cierre para polilla.txt (Enchanter's Bane, Fate Unraveler, Karazikar, Mogis,
/// Painful Quandary, Persistent Constrictor, Pestilence, The Red Terror, Temple of Malice,
/// Sulfuric Vortex y The Lord of Pain).
/// </summary>
internal static class PolillaCompletionRules
{
    public const string EnchantersBaneOptionKey = "polilla_enchanters_bane";
    public const string MogisOptionKey = "polilla_mogis";
    public const string PainfulQuandaryOptionKey = "polilla_painful_quandary";

    public static void ApplyDevotionTypeRemoval(GameState state, CardInstance card, List<string> types)
    {
        if (card.CurrentZone != Zone.Battlefield) return;
        if (!CardFaceHelper.GetName(card).Equals("Mogis, God of Slaughter", StringComparison.OrdinalIgnoreCase)) return;
        var devotion = StaticPermissionRules.CountDevotion(state, card.ControllerId, ManaColor.Black)
            + StaticPermissionRules.CountDevotion(state, card.ControllerId, ManaColor.Red);
        if (devotion < 7)
            types.RemoveAll(t => t.Equals("Creature", StringComparison.OrdinalIgnoreCase));
    }

    public static void RegisterActivatedAbilities(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Pestilence"] =
        [
            new ActivatedAbilityDefinition(0, "{B}: 1 daño a cada criatura y a cada jugador", ManaCost: "{B}",
                Resolve: ResolvePestilenceDamage)
        ];
    }

    public static void RegisterTriggers(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Enchanter's Bane"] =
        [
            new TriggerDefinition("enchanters_bane_endstep", TriggerKind.EndStep, "End Step: daño o sacrificio de encantamiento",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.EndStep } && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId,
                (s, i, e) => TargetChoiceManager.Queue(s, i.ControllerId, i.SourceInstanceId, "Enchanter's Bane",
                    "Elige encantamiento objetivo", TargetKind.Permanent, TargetChoiceEffectKind.EnchantersBaneChoice,
                    0, false, e, cardFilter: id => CardFaceHelper.HasType(s.GetCard(id), "Enchantment")))
        ];

        map["Fate Unraveler"] =
        [
            new TriggerDefinition("fate_unraveler_draw", TriggerKind.CardDrawn, "Oponente roba: 1 daño",
                (_, self, ev) => ev is CardDrawnEvent cd && cd.PlayerId != self.ControllerId,
                (s, i, e) => { if (i.TriggeredPlayerId is int pid) DealDamageToPlayer(s, i.SourceInstanceId, pid, 1, e); })
        ];

        map["Karazikar, the Eye Tyrant"] =
        [
            new TriggerDefinition("karazikar_own_attack", TriggerKind.Attacks, "Al atacar: girar criatura defensora",
                (s, self, ev) => ev is AttackersDeclaredEvent ad && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId && ad.AttackerToDefenderMap.Count > 0,
                (s, i, e) =>
                {
                    var defenders = s.Combat.AttackerToDefender.Values.Distinct().ToHashSet();
                    TargetChoiceManager.Queue(s, i.ControllerId, i.SourceInstanceId, "Karazikar, the Eye Tyrant",
                        "Elige criatura objetivo del jugador atacado para girar", TargetKind.Creature,
                        TargetChoiceEffectKind.KarazikarTap, 0, false, e, cardFilter: id => defenders.Contains(s.GetCard(id).ControllerId));
                }),
            new TriggerDefinition("karazikar_opp_attack_opp", TriggerKind.Attacks, "Oponente ataca a otro oponente: ambos roban y pierden 1 vida",
                (s, self, ev) => ev is AttackersDeclaredEvent ad && s.Players[s.ActivePlayerIndex].PlayerId != self.ControllerId
                    && ad.AttackerToDefenderMap.Values.Any(defId => defId != self.ControllerId),
                (s, i, e) => { ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 1, e); ResourceEffectHandlers.DrawCards(s, s.Players[s.ActivePlayerIndex].PlayerId, 1, 1, e); })
        ];

        map["Mogis, God of Slaughter"] =
        [
            new TriggerDefinition("mogis_upkeep", TriggerKind.Upkeep, "Upkeep rival: sacrificar criatura o 2 daño",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.Upkeep } && s.Players[s.ActivePlayerIndex].PlayerId != self.ControllerId,
                ResolveMogisUpkeep)
        ];

        map["Painful Quandary"] =
        [
            new TriggerDefinition("painful_quandary_cast", TriggerKind.SpellCast, "Hechizo rival: descartar o perder 5 vidas",
                (s, self, ev) => ev is SpellPutOnStackEvent sp && sp.ControllerId != self.ControllerId && NewDeckCommanderTriggerRules.IsNotCopy(s, sp),
                ResolvePainfulQuandary)
        ];

        map["Persistent Constrictor"] =
        [
            new TriggerDefinition("constrictor_upkeep", TriggerKind.Upkeep, "Upkeep rival: -1 vida y -1/-1 a criatura rival",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.Upkeep } && s.Players[s.ActivePlayerIndex].PlayerId != self.ControllerId,
                (s, i, e) =>
                {
                    var oppId = s.Players[s.ActivePlayerIndex].PlayerId;
                    ResourceEffectHandlers.AdjustLife(s.GetPlayer(oppId), -1, e);
                    TargetChoiceManager.Queue(s, i.ControllerId, i.SourceInstanceId, "Persistent Constrictor",
                        "Puedes poner un contador -1/-1 en una criatura del oponente", TargetKind.Creature,
                        TargetChoiceEffectKind.PersistentConstrictorCounter, 1, true, e, cardFilter: id => s.GetCard(id).ControllerId == oppId);
                }),
            new TriggerDefinition("constrictor_persist", TriggerKind.Dies, "Persist: volver con contador -1/-1",
                (_, self, ev) => ev is ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } zc && zc.CardInstanceId == self.InstanceId && !self.HadMinusOneCounterOnLastDeath,
                (s, i, e) =>
                {
                    if (!s.Cards.TryGetValue(i.SourceInstanceId, out var c) || c.CurrentZone != Zone.Graveyard) return;
                    PermanentLifecycleHelper.ReturnCardFromGraveyardToBattlefield(s, c.InstanceId, c.OwnerId, false, e);
                    PermanentLifecycleHelper.AddCounters(c, c.OwnerId, CounterType.MinusOneMinusOne, 1, e);
                })
        ];

        map["Pestilence"] =
        [
            new TriggerDefinition("pestilence_endstep_sac", TriggerKind.EndStep, "End Step sin criaturas: sacrificar",
                (s, _, ev) => ev is PhaseChangedEvent { Step: TurnStep.EndStep } && !s.Battlefield.Any(id => CardCharacteristicEvaluator.IsCreature(s, s.GetCard(id))),
                (s, i, e) => { if (s.Cards.TryGetValue(i.SourceInstanceId, out var c) && c.CurrentZone == Zone.Battlefield) PermanentLifecycleHelper.SacrificePermanent(s, c.InstanceId, e); })
        ];

        map["The Red Terror"] =
        [
            new TriggerDefinition("red_terror_damage", TriggerKind.DamageDealt, "Daño de fuente roja propia: +1/+1",
                (s, self, ev) => ev is DamageDealtEvent { Amount: > 0 } dd && s.Cards.TryGetValue(dd.SourceId, out var src) && src.ControllerId == self.ControllerId && CardTypeHelper.HasColor(src.Definition, "R"),
                (s, i, e) => { if (s.Cards.TryGetValue(i.SourceInstanceId, out var c) && c.CurrentZone == Zone.Battlefield) PermanentLifecycleHelper.AddCounters(c, i.ControllerId, CounterType.PlusOnePlusOne, 1, e); })
        ];

        map["Temple of Malice"] = [new("temple_malice_scry", TriggerKind.EntersBattlefield, "ETB: Scry 1",
            (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
            (s, i, e) => CardChoiceManager.QueueScry(s, i.ControllerId, "Temple of Malice", 1, e))];

        map["Sulfuric Vortex"] = [new("sulfuric_vortex_upkeep", TriggerKind.Upkeep, "Upkeep: 2 daño al jugador activo",
            (_, _, ev) => ev is PhaseChangedEvent { Step: TurnStep.Upkeep },
            (s, i, e) => DealDamageToPlayer(s, i.SourceInstanceId, s.Players[s.ActivePlayerIndex].PlayerId, 2, e))];

        map["The Lord of Pain"] = [new("lord_of_pain_first_spell", TriggerKind.SpellCast, "Primer hechizo del turno: daño igual a MV a otro jugador",
            (s, _, ev) => ev is SpellPutOnStackEvent sp && NewDeckCommanderTriggerRules.IsNotCopy(s, sp) && s.GetPlayer(sp.ControllerId).SpellsCastThisTurn == 1,
            (s, i, e) =>
            {
                if (i.TriggerValue <= 0 || i.TriggeredPlayerId is not int casterId) return;
                TargetChoiceManager.Queue(s, i.ControllerId, i.SourceInstanceId, "The Lord of Pain",
                    $"Elige otro jugador para recibir {i.TriggerValue} puntos de daño", TargetKind.Player,
                    TargetChoiceEffectKind.DealDamage, i.TriggerValue, false, e, playerFilter: pid => pid != casterId);
            })];
    }

    public static bool TryResolveOption(
        GameState state, OptionChoiceContinuation cont, int selectedOptionIndex, List<GameEvent> events)
    {
        if (cont.Key == EnchantersBaneOptionKey && cont.Args.Count >= 2)
        {
            var enchId = cont.Args[0];
            if (!state.Cards.TryGetValue(enchId, out var ench) || ench.CurrentZone != Zone.Battlefield) return true;
            if (selectedOptionIndex == 0) PermanentLifecycleHelper.SacrificePermanent(state, enchId, events);
            else DealDamageToPlayer(state, enchId, cont.ControllerId, (int)ench.Definition.ManaValue, events);
            return true;
        }
        if (cont.Key == MogisOptionKey && cont.Args.Count >= 1)
        {
            if (selectedOptionIndex == 0)
                CardChoiceManager.Queue(state, cont.ControllerId, "Mogis, God of Slaughter", "Elige 1 criatura para sacrificar",
                    Zone.Battlefield, CardChoiceScope.Own, new CardChoiceFilter(Types: ["Creature"]), CardChoiceOperation.Sacrifice, 1, 1, events);
            else DealDamageToPlayer(state, cont.Args[0], cont.ControllerId, 2, events);
            return true;
        }
        if (cont.Key == PainfulQuandaryOptionKey)
        {
            if (selectedOptionIndex == 0)
                CardChoiceManager.Queue(state, cont.ControllerId, "Painful Quandary", "Elige 1 carta para descartar",
                    Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(), CardChoiceOperation.Discard, 1, 1, events);
            else ResourceEffectHandlers.AdjustLife(state.GetPlayer(cont.ControllerId), -5, events);
            return true;
        }
        return false;
    }

    public static bool TryApplyTargetChoice(
        GameState state, PendingTargetChoice choice, int targetId, bool isPlayer, List<GameEvent> events)
    {
        if (isPlayer || !state.Cards.TryGetValue(targetId, out var target) || target.CurrentZone != Zone.Battlefield) return false;
        if (choice.EffectKind == TargetChoiceEffectKind.EnchantersBaneChoice)
        {
            OptionChoiceManager.Queue(state, target.ControllerId, "Enchanter's Bane",
                $"¿Sacrificar {target.Definition.Name} o recibir {(int)target.Definition.ManaValue} daño?",
                [$"Sacrificar {target.Definition.Name}", $"Recibir {(int)target.Definition.ManaValue} daño"],
                new OptionChoiceContinuation(EnchantersBaneOptionKey, target.ControllerId, [targetId, choice.SourceInstanceId]), events);
            return true;
        }
        if (choice.EffectKind == TargetChoiceEffectKind.KarazikarTap)
        {
            if (!target.IsTapped) { target.IsTapped = true; events.Add(new PermanentTappedEvent(targetId, true)); }
            return true;
        }
        if (choice.EffectKind == TargetChoiceEffectKind.PersistentConstrictorCounter)
        {
            PermanentLifecycleHelper.AddCounters(target, choice.PlayerId, CounterType.MinusOneMinusOne, 1, events);
            return true;
        }
        return false;
    }

    private static void ResolvePestilenceDamage(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        var source = state.Cards.GetValueOrDefault(item.SourceInstanceId);
        foreach (var id in state.Battlefield.ToArray())
        {
            var c = state.GetCard(id);
            if (!CardCharacteristicEvaluator.IsCreature(state, c)) continue;
            var dmg = DamageReplacementCalculator.ComputeModifiedDamage(state, source, c.ControllerId, 1, false);
            if (dmg > 0) { c.DamageMarked += dmg; events.Add(new DamageDealtEvent(item.SourceInstanceId, id, dmg, false, false)); }
        }
        foreach (var p in state.Players.Where(p => !p.HasLost))
            DealDamageToPlayer(state, item.SourceInstanceId, p.PlayerId, 1, events);
    }

    private static void ResolveMogisUpkeep(GameState state, StackItem item, List<GameEvent> events)
    {
        var oppId = state.Players[state.ActivePlayerIndex].PlayerId;
        var hasCreature = state.Battlefield.Any(id => state.GetCard(id).ControllerId == oppId && CardCharacteristicEvaluator.IsCreature(state, state.GetCard(id)));
        if (!hasCreature) { DealDamageToPlayer(state, item.SourceInstanceId, oppId, 2, events); return; }
        OptionChoiceManager.Queue(state, oppId, "Mogis, God of Slaughter", "¿Sacrificar una criatura o recibir 2 daño?",
            ["Sacrificar una criatura", "Recibir 2 daño"],
            new OptionChoiceContinuation(MogisOptionKey, oppId, [item.SourceInstanceId]), events);
    }

    private static void ResolvePainfulQuandary(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TriggeredPlayerId is not int oppId || state.GetPlayer(oppId).HasLost) return;
        if (state.GetPlayer(oppId).Hand.Count == 0) { ResourceEffectHandlers.AdjustLife(state.GetPlayer(oppId), -5, events); return; }
        OptionChoiceManager.Queue(state, oppId, "Painful Quandary", "¿Descartar 1 carta o perder 5 vidas?",
            ["Descartar 1 carta", "Perder 5 vidas"],
            new OptionChoiceContinuation(PainfulQuandaryOptionKey, oppId, []), events);
    }

    private static void DealDamageToPlayer(GameState state, int sourceId, int playerId, int amount, List<GameEvent> events)
    {
        var player = state.GetPlayer(playerId);
        if (player.HasLost) return;
        var dmg = DamageReplacementCalculator.ComputeModifiedDamage(state, state.Cards.GetValueOrDefault(sourceId), playerId, amount, false, true);
        if (dmg <= 0) return;
        ResourceEffectHandlers.ApplyDamageLifeLoss(player, dmg, events);
        events.Add(new DamageDealtEvent(sourceId, playerId, dmg, false, false));
    }
}
