using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: Permanentes, habilidades activadas y disparadores de cierre para Korvold.txt
/// (Chthonian Nightmare, Deathrite Shaman, Nissa Resurgent Animist, Rain of Filth,
/// Ruthless Technomancer, Rydia, Shifting Woodland, Skittering Precursor, Squandered Resources, Warrior's Oath).
/// </summary>
internal static class KorvoldCompletionPermanentRules
{
    public static void RegisterActivatedAbilities(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Chthonian Nightmare"] =
        [
            new ActivatedAbilityDefinition(
                0, "Pagar X {E}, Sacrificar criatura, Devolver a mano: Reanimar criatura (MV <= {E})",
                SacrificeControlledType: "Creature", ReturnSelfToHand: true, SorcerySpeedOnly: true,
                TargetKind: TargetKind.CreatureInGraveyard,
                ExtraValidator: (s, c) => s.GetPlayer(c.ControllerId).Graveyard.Any(id =>
                    CardTypeHelper.IsCreature(s.GetCard(id).Definition)
                    && (int)s.GetCard(id).Definition.ManaValue <= s.GetPlayer(c.ControllerId).EnergyCounters)
                    ? null : "Energía insuficiente para reanimar una criatura de tu cementerio.",
                Resolve: ResolveChthonianNightmare)
        ];

        map["Deathrite Shaman"] =
        [
            new ActivatedAbilityDefinition(0, "{T}: Exiliar tierra de cementerio y añadir 1 maná de cualquier color",
                RequiresTap: true, RequiresManaColorChoice: true, TargetKind: TargetKind.CardInGraveyard,
                Resolve: ResolveDeathriteMana),
            new ActivatedAbilityDefinition(1, "{B}, {T}: Exiliar instantáneo/conjuro de cementerio; cada oponente pierde 2 vidas",
                ManaCost: "{B}", RequiresTap: true, TargetKind: TargetKind.CardInGraveyard,
                Resolve: ResolveDeathriteDrain),
            new ActivatedAbilityDefinition(2, "{G}, {T}: Exiliar criatura de cementerio y ganar 2 vidas",
                ManaCost: "{G}", RequiresTap: true, TargetKind: TargetKind.CreatureInGraveyard,
                Resolve: ResolveDeathriteLife)
        ];

        map["Ruthless Technomancer"] =
        [
            new ActivatedAbilityDefinition(0, "{2}{B}, Sacrificar X artefactos: Reanimar criatura (fuerza <= X)",
                ManaCost: "{2}{B}", SacrificeControlledType: "Artifact", SacrificeCountEqualsX: true,
                TargetKind: TargetKind.CreatureInGraveyard,
                Resolve: ResolveTechnomancerReanimate)
        ];

        map["Rydia, Summoner of Mist"] =
        [
            new ActivatedAbilityDefinition(0, "{X}, {T}: Reanimar Saga del cementerio con contador Finality y Haste",
                RequiresTap: true, SorcerySpeedOnly: true, TargetKind: TargetKind.CardInGraveyard,
                Resolve: ResolveRydiaSummon)
        ];

        map["Shifting Woodland"] =
        [
            new ActivatedAbilityDefinition(0, "Delirium — {2}{G}{G}: Copiar permanente del cementerio hasta fin de turno",
                ManaCost: "{2}{G}{G}", TargetKind: TargetKind.NonlandPermanentInOwnGraveyard,
                ExtraValidator: (s, c) => StaticPermissionRules.HasDelirium(s, c.ControllerId)
                    ? null : "Shifting Woodland requiere Delirium (4+ tipos en tu cementerio).",
                Resolve: ResolveShiftingWoodlandCopy)
        ];

        map["Squandered Resources"] =
        [
            new ActivatedAbilityDefinition(0, "Sacrificar una tierra: Añadir 1 maná de un color que produzca",
                SacrificeControlledType: "Land", IsManaAbility: true, RequiresManaColorChoice: true,
                Resolve: (s, i, choice, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, choice ?? ManaColor.Green, 1, e))
        ];
    }

    public static void RegisterTriggers(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Chthonian Nightmare"] =
        [
            new TriggerDefinition("chthonian_etb", TriggerKind.EntersBattlefield, "ETB: obtener 3 contadores de energía",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, _) => s.GetPlayer(i.ControllerId).EnergyCounters += 3)
        ];

        map["Nissa, Resurgent Animist"] =
        [
            new TriggerDefinition("nissa_resurgent_landfall", TriggerKind.Landfall, "Landfall: +1 maná y 2.ª vez revelar Elf/Elemental",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.ControllerId == self.ControllerId,
                KorvoldCompletionSpellRegistry.ResolveNissaLandfall)
        ];

        map["Ruthless Technomancer"] =
        [
            new TriggerDefinition("technomancer_etb", TriggerKind.EntersBattlefield, "ETB: sacrificar otra criatura para crear Treasures",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) =>
                {
                    var others = s.Battlefield.Where(id => id != i.SourceInstanceId && s.GetCard(id).ControllerId == i.ControllerId && CardCharacteristicEvaluator.IsCreature(s, s.GetCard(id))).ToArray();
                    if (others.Length == 0) return;
                    CardChoiceManager.Queue(s, i.ControllerId, "Ruthless Technomancer",
                        "Puedes sacrificar otra criatura para crear Treasures iguales a su fuerza",
                        Zone.Battlefield, CardChoiceScope.Own, new CardChoiceFilter(IncludeCardIds: others, OnlyIncludedIds: true),
                        CardChoiceOperation.Sacrifice, 0, 1, e,
                        new CardChoiceContinuation(KorvoldCompletionSpellRegistry.TechnomancerEtbSacKey, i.ControllerId, []));
                })
        ];

        map["Rydia, Summoner of Mist"] =
        [
            new TriggerDefinition("rydia_landfall", TriggerKind.Landfall, "Landfall: descartar opcional para robar 1",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.ControllerId == self.ControllerId,
                (s, i, e) => CardChoiceManager.Queue(s, i.ControllerId, "Rydia, Summoner of Mist",
                    "Puedes descartar 1 carta para robar 1 carta", Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(),
                    CardChoiceOperation.Discard, 0, 1, e,
                    new CardChoiceContinuation(KorvoldCompletionSpellRegistry.RydiaDiscardDrawKey, i.ControllerId, [])))
        ];

        map["Skittering Precursor"] =
        [
            new TriggerDefinition("skittering_precursor_sac", TriggerKind.Sacrificed, "Sacrificio no-ficha: crear Eldrazi Spawn 0/1",
                (s, self, ev) => ev is PermanentSacrificedEvent ps && ps.ControllerId == self.ControllerId
                    && s.Cards.TryGetValue(ps.PermanentId, out var c) && !c.IsToken,
                (s, i, e) => ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Eldrazi Spawn", 0, 1, e, "Creature Token — Eldrazi Spawn"))
        ];
    }

    public static IReadOnlyList<ActivatedAbilityDefinition> AppendRainOfFilthAbility(
        GameState state, CardInstance card, IReadOnlyList<ActivatedAbilityDefinition> current)
    {
        if (card.CurrentZone != Zone.Battlefield || !CardFaceHelper.IsLand(card)
            || !state.GetPlayer(card.ControllerId).RainOfFilthActiveThisTurn)
            return current;
        var nextIndex = current.Select(a => a.Index).DefaultIfEmpty(-1).Max() + 1;
        return [.. current, new ActivatedAbilityDefinition(nextIndex, "Sacrificar esta tierra: +{B} (Rain of Filth)",
            SacrificeSelf: true, IsManaAbility: true,
            Resolve: (s, i, _, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Black, 1, e))];
    }

    public static void HandleDynamicEvents(GameState state, GameEvent ev, List<GameEvent> events)
    {
        if (ev is not PhaseChangedEvent { Step: TurnStep.EndStep }) return;
        var active = state.Players[state.ActivePlayerIndex];
        if (!active.LoseAtThisTurnEndStep) return;
        active.LoseAtThisTurnEndStep = false;
        if (!active.HasLost && !active.CantLoseThisTurn)
        {
            active.HasLost = true;
            events.Add(new PlayerLostEvent(active.PlayerId, "Fin del turno extra de Warrior's Oath"));
        }
    }

    private static void ResolveChthonianNightmare(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target)
            || target.CurrentZone != Zone.Graveyard || target.OwnerId != item.ControllerId) return;
        var player = state.GetPlayer(item.ControllerId);
        var mv = (int)target.Definition.ManaValue;
        if (player.EnergyCounters < mv) return;
        player.EnergyCounters -= mv;
        PermanentLifecycleHelper.ReturnCardFromGraveyardToBattlefield(state, target.InstanceId, item.ControllerId, false, events);
    }

    private static void ResolveDeathriteMana(GameState state, StackItem item, ManaColor? choice, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target)
            || target.CurrentZone != Zone.Graveyard || !CardTypeHelper.IsLand(target.Definition)) return;
        state.MoveCardZone(target.InstanceId, Zone.Exile);
        events.Add(new ZoneChangedEvent(target.InstanceId, Zone.Graveyard, Zone.Exile));
        ResourceEffectHandlers.AddMana(state, item.ControllerId, choice ?? ManaColor.Green, 1, events);
    }

    private static void ResolveDeathriteDrain(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target)
            || target.CurrentZone != Zone.Graveyard || !CardTypeHelper.IsInstantOrSorcery(target.Definition)) return;
        state.MoveCardZone(target.InstanceId, Zone.Exile);
        events.Add(new ZoneChangedEvent(target.InstanceId, Zone.Graveyard, Zone.Exile));
        foreach (var opp in state.Players.Where(p => p.PlayerId != item.ControllerId && !p.HasLost))
            ResourceEffectHandlers.AdjustLife(opp, -2, events);
    }

    private static void ResolveDeathriteLife(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target)
            || target.CurrentZone != Zone.Graveyard || !CardTypeHelper.IsCreature(target.Definition)) return;
        state.MoveCardZone(target.InstanceId, Zone.Exile);
        events.Add(new ZoneChangedEvent(target.InstanceId, Zone.Graveyard, Zone.Exile));
        ResourceEffectHandlers.AdjustLife(state, state.GetPlayer(item.ControllerId), 2, events);
    }

    private static void ResolveTechnomancerReanimate(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        if (item.XValue <= 0 || item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target)
            || target.CurrentZone != Zone.Graveyard || target.OwnerId != item.ControllerId) return;
        var power = CharacteristicStatEvaluator.ResolveBaseStat(state, target, CardFaceHelper.GetBasePower(target));
        if (power > item.XValue) return;
        PermanentLifecycleHelper.ReturnCardFromGraveyardToBattlefield(state, target.InstanceId, item.ControllerId, false, events);
    }

    private static void ResolveRydiaSummon(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target)
            || target.CurrentZone != Zone.Graveyard || target.OwnerId != item.ControllerId
            || !target.Definition.Subtypes.Any(st => st.Equals("Saga", StringComparison.OrdinalIgnoreCase))) return;
        var mv = (int)target.Definition.ManaValue;
        if (mv > 0 && !ManaPaymentSolver.TryPay(state.GetPlayer(item.ControllerId).ManaPool, new ManaCost { Generic = mv })) return;
        PermanentLifecycleHelper.ReturnCardFromGraveyardToBattlefield(state, target.InstanceId, item.ControllerId, false, events);
        PermanentLifecycleHelper.AddCounters(target, item.ControllerId, CounterType.Finality, 1, events);
        if (!target.UntilEndOfTurnKeywords.Contains("Haste", StringComparer.OrdinalIgnoreCase))
            target.UntilEndOfTurnKeywords.Add("Haste");
        target.HasSummoningSickness = false;
    }

    private static void ResolveShiftingWoodlandCopy(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target)
            || target.CurrentZone != Zone.Graveyard || !state.Cards.TryGetValue(item.SourceInstanceId, out var woodland)
            || woodland.CurrentZone != Zone.Battlefield) return;
        woodland.CopiedDefinition = target.Definition;
        woodland.CopiedDefinitionExpiresAtEndOfTurn = true;
    }
}
