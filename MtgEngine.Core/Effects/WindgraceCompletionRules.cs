using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: Cartas de cierre para lord_windgrace.txt (Burgeoning, Craterhoof Behemoth, Dread Presence,
/// Druid of Purification, Moraug, Szarel, Tiller Engine, Will of the Sultai y ETB completo de Spelunking).
/// </summary>
internal static class WindgraceCompletionRules
{
    public const string DreadPresenceOptionKey = "windgrace_dread_presence";
    public const string TillerEngineOptionKey = "windgrace_tiller_engine";
    public const string SpelunkingLandKey = "windgrace_spelunking_land";

    public static void RegisterSpells(Dictionary<string, SpellEffectDefinition> map)
    {
        map["Will of the Sultai"] = new(
            TargetKind.None, string.Empty, (_, _, _) => { },
            Modes:
            [
                new SpellModeDefinition(
                    "Jugador objetivo muele 3; devuelve todas las tierras de tu cementerio giradas",
                    TargetKind.Player, "Elige jugador objetivo que molerá 3 cartas",
                    ResolveWillOfTheSultaiMill),
                new SpellModeDefinition(
                    "Poner X contadores +1/+1 en criatura objetivo y Trample (X = tus tierras)",
                    TargetKind.Creature, "Elige criatura objetivo para contadores +1/+1 y Trample",
                    ResolveWillOfTheSultaiCounters)
            ],
            AllowMultipleModesIfControlsCommander: true);
    }

    public static void RegisterTriggers(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Burgeoning"] =
        [
            new TriggerDefinition("burgeoning_opp_land", TriggerKind.Landfall, "Oponente juega tierra: poner tierra de mano",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent { PlayedAsLand: true } pe && pe.ControllerId != self.ControllerId,
                (s, i, e) => CardChoiceManager.Queue(
                    s, i.ControllerId, "Burgeoning", "Puedes poner una tierra de tu mano en el campo de batalla",
                    Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(Types: ["Land"]),
                    CardChoiceOperation.ReturnToBattlefield, 0, 1, e))
        ];

        map["Craterhoof Behemoth"] =
        [
            new TriggerDefinition("craterhoof_etb", TriggerKind.EntersBattlefield, "ETB: criaturas propias +X/+X y Trample",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                ResolveCraterhoofEtb)
        ];

        map["Dread Presence"] =
        [
            new TriggerDefinition("dread_presence_swamp", TriggerKind.Landfall, "Entra Swamp propio: robar o drenar 2",
                (s, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.ControllerId == self.ControllerId
                    && CardCharacteristicEvaluator.GetEffectiveSubtypes(s, s.GetCard(pe.PermanentId))
                        .Any(st => st.Equals("Swamp", StringComparison.OrdinalIgnoreCase)),
                (s, i, e) => OptionChoiceManager.Queue(
                    s, i.ControllerId, "Dread Presence", "Elige modo de Dread Presence",
                    ["Robar 1 carta y perder 1 vida", "Hacer 2 daño a cualquier objetivo y ganar 2 vidas"],
                    new OptionChoiceContinuation(DreadPresenceOptionKey, i.ControllerId, [i.SourceInstanceId]), e))
        ];

        map["Druid of Purification"] =
        [
            new TriggerDefinition("druid_purification_etb", TriggerKind.EntersBattlefield, "ETB: cada jugador elige artefacto/encantamiento rival para destruir",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                ResolveDruidOfPurificationEtb)
        ];

        map["Moraug, Fury of Akoum"] =
        [
            new TriggerDefinition("moraug_landfall", TriggerKind.Landfall, "Landfall en fase principal propia: combate adicional",
                (s, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.ControllerId == self.ControllerId
                    && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId
                    && s.CurrentStep is TurnStep.Main1 or TurnStep.Main2,
                (s, _, _) => s.ExtraCombatPhasesAfterMain++)
        ];

        map["Szarel, Genesis Shepherd"] =
        [
            new TriggerDefinition("szarel_sacrifice", TriggerKind.Sacrificed, "Sacrificio propio en tu turno: +1/+1 igual a fuerza de Szarel",
                (s, self, ev) => ev is PermanentSacrificedEvent ps && ps.ControllerId == self.ControllerId
                    && ps.PermanentId != self.InstanceId
                    && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId
                    && s.Cards.TryGetValue(ps.PermanentId, out var sac) && !sac.IsToken,
                ResolveSzarelSacrifice)
        ];

        map["Tiller Engine"] =
        [
            new TriggerDefinition("tiller_engine_tapped_land", TriggerKind.Landfall, "Tierra propia entra girada: enderezarla o girar no tierra rival",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent { Tapped: true } pe && pe.ControllerId == self.ControllerId,
                (s, i, e) => OptionChoiceManager.Queue(
                    s, i.ControllerId, "Tiller Engine", "Elige modo de Tiller Engine",
                    ["Enderezar esa tierra", "Girar permanente no tierra objetivo de un oponente"],
                    new OptionChoiceContinuation(TillerEngineOptionKey, i.ControllerId, [i.SourceInstanceId, i.TargetIds.Count > 0 ? i.TargetIds[0] : 0]), e))
        ];
    }

    public static void ResolveSpelunkingEtb(GameState state, StackItem item, List<GameEvent> events)
    {
        ResourceEffectHandlers.DrawCards(state, item.ControllerId, 1, 0, events);
        CardChoiceManager.Queue(
            state, item.ControllerId, "Spelunking", "Puedes poner una carta de tierra de tu mano en el campo de batalla",
            Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(Types: ["Land"]),
            CardChoiceOperation.ReturnToBattlefield, 0, 1, events,
            new CardChoiceContinuation(SpelunkingLandKey, item.ControllerId, []));
    }

    public static bool TryResolveOption(
        GameState state, OptionChoiceContinuation continuation, int selectedOptionIndex, List<GameEvent> events)
    {
        if (continuation.Key == DreadPresenceOptionKey)
        {
            if (selectedOptionIndex == 0) { ResourceEffectHandlers.DrawCards(state, continuation.ControllerId, 1, 1, events); return true; }
            var sourceId = continuation.Args.Count > 0 ? continuation.Args[0] : 0;
            ResourceEffectHandlers.AdjustLife(state, state.GetPlayer(continuation.ControllerId), 2, events);
            TargetChoiceManager.Queue(state, continuation.ControllerId, sourceId, "Dread Presence",
                "Elige cualquier objetivo para 2 puntos de daño", TargetKind.CreatureOrPlayer, TargetChoiceEffectKind.DealDamage, 2, false, events);
            return true;
        }
        if (continuation.Key != TillerEngineOptionKey) return false;
        var teSource = continuation.Args.Count > 0 ? continuation.Args[0] : 0;
        var landId = continuation.Args.Count > 1 ? continuation.Args[1] : 0;
        if (selectedOptionIndex == 0)
        {
            if (state.Cards.TryGetValue(landId, out var land) && land.CurrentZone == Zone.Battlefield && land.IsTapped)
            { land.IsTapped = false; events.Add(new PermanentTappedEvent(landId, false)); }
            return true;
        }
        TargetChoiceManager.Queue(state, continuation.ControllerId, teSource, "Tiller Engine",
            "Elige permanente no tierra objetivo de un oponente para girar", TargetKind.NonlandPermanent, TargetChoiceEffectKind.TillerEngineTap, 0, false, events,
            cardFilter: id => state.GetCard(id).ControllerId != continuation.ControllerId);
        return true;
    }

    public static bool TryApplyTargetChoice(
        GameState state, PendingTargetChoice choice, int targetId, bool isPlayer, List<GameEvent> events)
    {
        if (isPlayer || !state.Cards.TryGetValue(targetId, out var target) || target.CurrentZone != Zone.Battlefield) return false;
        if (choice.EffectKind == TargetChoiceEffectKind.SzarelPutCounters)
        {
            if (choice.Amount > 0) PermanentLifecycleHelper.AddCounters(target, choice.PlayerId, CounterType.PlusOnePlusOne, choice.Amount, events);
            return true;
        }
        if (choice.EffectKind != TargetChoiceEffectKind.TillerEngineTap) return false;
        if (!target.IsTapped) { target.IsTapped = true; events.Add(new PermanentTappedEvent(targetId, true)); }
        return true;
    }

    public static bool TryRunCardChoiceContinuation(CardChoiceContinuationContext ctx)
    {
        if (ctx.Continuation.Key != SpelunkingLandKey) return false;
        if (ctx.ChosenCardIds.Count > 0 && ctx.State.Cards.TryGetValue(ctx.ChosenCardIds[0], out var land)
            && land.Definition.Subtypes.Any(st => st.Equals("Cave", StringComparison.OrdinalIgnoreCase)))
            ResourceEffectHandlers.AdjustLife(ctx.State, ctx.State.GetPlayer(ctx.ControllerId), 4, ctx.Events);
        return true;
    }

    private static void ResolveWillOfTheSultaiMill(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count > 0 && state.Players.Any(p => p.PlayerId == item.TargetIds[0] && !p.HasLost))
            PermanentLifecycleHelper.MillCards(state, item.TargetIds[0], 3, events);
        foreach (var landId in state.GetPlayer(item.ControllerId).Graveyard
                     .Where(id => CardTypeHelper.IsLand(state.GetCard(id).Definition)).ToArray())
            PermanentLifecycleHelper.ReturnCardFromGraveyardToBattlefield(state, landId, item.ControllerId, true, events);
    }

    private static void ResolveWillOfTheSultaiCounters(GameState state, StackItem item, List<GameEvent> events)
    {
        var targetId = item.TargetIds.FirstOrDefault(id => state.Cards.TryGetValue(id, out var c) && c.CurrentZone == Zone.Battlefield);
        if (targetId <= 0 || !state.Cards.TryGetValue(targetId, out var creature)) return;
        var landCount = state.Battlefield.Count(id => state.GetCard(id).ControllerId == item.ControllerId && CardFaceHelper.IsLand(state.GetCard(id)));
        if (landCount > 0)
            PermanentLifecycleHelper.AddCounters(creature, item.ControllerId, CounterType.PlusOnePlusOne, landCount, events);
        if (!creature.UntilEndOfTurnKeywords.Contains("Trample", StringComparer.OrdinalIgnoreCase))
            creature.UntilEndOfTurnKeywords.Add("Trample");
    }

    private static void ResolveCraterhoofEtb(GameState state, StackItem item, List<GameEvent> events)
    {
        var creatures = state.Battlefield
            .Select(state.GetCard)
            .Where(c => c.ControllerId == item.ControllerId && CardCharacteristicEvaluator.IsCreature(state, c))
            .ToArray();
        var count = creatures.Length;
        foreach (var c in creatures)
        {
            c.UntilEndOfTurnPowerBonus += count;
            c.UntilEndOfTurnToughnessBonus += count;
            if (!c.UntilEndOfTurnKeywords.Contains("Trample", StringComparer.OrdinalIgnoreCase))
                c.UntilEndOfTurnKeywords.Add("Trample");
        }
    }

    private static void ResolveDruidOfPurificationEtb(GameState state, StackItem item, List<GameEvent> events)
    {
        var eligible = state.Battlefield
            .Where(id =>
            {
                var c = state.GetCard(id);
                return c.ControllerId != item.ControllerId
                    && (CardFaceHelper.HasType(c, "Artifact") || CardFaceHelper.HasType(c, "Enchantment"));
            }).ToArray();
        if (eligible.Length == 0) return;

        var alivePlayers = state.Players.Where(p => !p.HasLost).ToArray();
        var startIdx = Array.FindIndex(alivePlayers, p => p.PlayerId == item.ControllerId);
        if (startIdx < 0) startIdx = 0;
        for (var offset = 0; offset < alivePlayers.Length; offset++)
        {
            var chooser = alivePlayers[(startIdx + offset) % alivePlayers.Length];
            CardChoiceManager.Queue(
                state, chooser.PlayerId, "Druid of Purification",
                "Puedes elegir un artefacto o encantamiento que no controle el dueño de Druid of Purification para destruirlo",
                Zone.Battlefield, CardChoiceScope.AnyPlayer,
                new CardChoiceFilter(IncludeCardIds: eligible, OnlyIncludedIds: true),
                CardChoiceOperation.Destroy, 0, 1, events);
        }
    }

    private static void ResolveSzarelSacrifice(GameState state, StackItem item, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(item.SourceInstanceId, out var szarel) || szarel.CurrentZone != Zone.Battlefield) return;
        var power = Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(state, szarel));
        if (power <= 0) return;
        TargetChoiceManager.Queue(
            state, item.ControllerId, szarel.InstanceId, "Szarel, Genesis Shepherd",
            $"Puedes poner {power} contadores +1/+1 en otra criatura objetivo",
            TargetKind.Creature, TargetChoiceEffectKind.SzarelPutCounters, power, isOptional: true, events,
            cardFilter: id => id != szarel.InstanceId);
    }
}
