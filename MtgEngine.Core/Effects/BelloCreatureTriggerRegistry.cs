using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Disparadores de criaturas del mazo Bello (P-21): Expend 4/8 (Muerra, Teapot Slinger, Trailtracker Scout,
/// Wandertale Mentor), Coati Scavenger (Descend 4), Giggling Skitterspike, Skitterbeam Battalion y Offspring.
/// </summary>
internal static class BelloCreatureTriggerRegistry
{
    public static void Register(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        // P-21: Muerra, Trash Tactician — maná en Main 1 por Raccoons, Expend 4 (+3 vida), Expend 8 (exilio jugable).
        map["Muerra, Trash Tactician"] =
        [
            new TriggerDefinition("muerra_main1_mana", TriggerKind.PrecombatMain, "Main 1: Añadir {R} o {G} por cada Raccoon",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.Main1 }
                    && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId,
                ResolveMuerraMain1),
            new TriggerDefinition("muerra_expend4", TriggerKind.ManaExpended, "Expend 4: Ganar 3 vidas",
                (_, self, ev) => MatchesExpend(self.ControllerId, ev, 4),
                (s, i, e) => ResourceEffectHandlers.AdjustLife(s, s.GetPlayer(i.ControllerId), 3, e)),
            new TriggerDefinition("muerra_expend8", TriggerKind.ManaExpended, "Expend 8: Exiliar top 2 jugables hasta tu próximo fin de turno",
                (_, self, ev) => MatchesExpend(self.ControllerId, ev, 8),
                (s, i, e) => PermanentLifecycleHelper.ExileTopPlayable(
                    s, i.ControllerId, 2, ExilePlayExpiry.EndOfAllowedPlayerNextTurn, e))
        ];

        // P-21: Teapot Slinger — Expend 4 hace 2 de daño a cada oponente.
        map["Teapot Slinger"] =
        [
            new TriggerDefinition("teapot_slinger_expend4", TriggerKind.ManaExpended, "Expend 4: 2 daño a cada oponente",
                (_, self, ev) => MatchesExpend(self.ControllerId, ev, 4),
                (s, i, e) => TriggerHandlers.DamageEachOpponent(s, i.SourceInstanceId, i.ControllerId, 2, e))
        ];

        // P-21: Trailtracker Scout — Expend 8 devuelve hasta 1 carta de permanente del cementerio a la mano.
        map["Trailtracker Scout"] =
        [
            new TriggerDefinition("trailtracker_scout_expend8", TriggerKind.ManaExpended, "Expend 8: Devolver permanente del cementerio a mano",
                (_, self, ev) => MatchesExpend(self.ControllerId, ev, 8),
                (s, i, e) => CardChoiceManager.Queue(
                    s, i.ControllerId, "Trailtracker Scout",
                    "Elige hasta 1 carta de permanente de tu cementerio para devolverla a tu mano",
                    Zone.Graveyard, CardChoiceScope.Own, new CardChoiceFilter(ExcludeTypes: ["Instant", "Sorcery"]),
                    CardChoiceOperation.ReturnToHand, 0, 1, e))
        ];

        // P-21: Wandertale Mentor — Expend 4 pone un contador +1/+1.
        map["Wandertale Mentor"] =
        [
            new TriggerDefinition("wandertale_mentor_expend4", TriggerKind.ManaExpended, "Expend 4: +1/+1 counter",
                (_, self, ev) => MatchesExpend(self.ControllerId, ev, 4),
                (s, i, e) =>
                {
                    if (s.Cards.TryGetValue(i.SourceInstanceId, out var mentor) && mentor.CurrentZone == Zone.Battlefield)
                        PermanentLifecycleHelper.AddCounters(mentor, i.ControllerId, CounterType.PlusOnePlusOne, 1, e);
                })
        ];

        // P-21: Coati Scavenger — Descend 4 al entrar devuelve carta de permanente de cementerio a mano.
        map["Coati Scavenger"] =
        [
            new TriggerDefinition("coati_scavenger_descend4", TriggerKind.EntersBattlefield, "Descend 4: Devolver permanente del cementerio a mano",
                (s, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId
                    && CountPermanentCardsInGraveyard(s, self.ControllerId) >= 4,
                (s, i, e) =>
                {
                    if (CountPermanentCardsInGraveyard(s, i.ControllerId) < 4) return;
                    CardChoiceManager.Queue(
                        s, i.ControllerId, "Coati Scavenger",
                        "Elige 1 carta de permanente de tu cementerio para devolverla a tu mano",
                        Zone.Graveyard, CardChoiceScope.Own, new CardChoiceFilter(ExcludeTypes: ["Instant", "Sorcery"]),
                        CardChoiceOperation.ReturnToHand, 1, 1, e);
                })
        ];

        // P-21: Giggling Skitterspike — al atacar, bloquear o ser objetivo de un hechizo, daña por su fuerza a cada oponente.
        map["Giggling Skitterspike"] =
        [
            new TriggerDefinition("giggling_skitterspike_attack", TriggerKind.Attacks, "Ataque: Daño igual a su fuerza a cada oponente",
                (_, self, ev) => ev is AttackersDeclaredEvent ad && ad.AttackerToDefenderMap.ContainsKey(self.InstanceId),
                ResolveGigglingSkitterspikeDamage),
            new TriggerDefinition("giggling_skitterspike_block", TriggerKind.Blocks, "Bloqueo: Daño igual a su fuerza a cada oponente",
                (_, self, ev) => ev is BlockersDeclaredEvent bd && bd.BlockerToAttackerMap.ContainsKey(self.InstanceId),
                ResolveGigglingSkitterspikeDamage),
            new TriggerDefinition("giggling_skitterspike_targeted", TriggerKind.Targeted, "Objetivo de hechizo: Daño igual a su fuerza a cada oponente",
                (_, self, ev) => ev is SpellPutOnStackEvent sp && sp.TargetIds.Contains(self.InstanceId),
                ResolveGigglingSkitterspikeDamage)
        ];

        // P-21: Skitterbeam Battalion — al entrar si fue lanzado, crea dos fichas copia de sí mismo (incluye Prototype).
        map["Skitterbeam Battalion"] =
        [
            new TriggerDefinition("skitterbeam_battalion_etb", TriggerKind.EntersBattlefield, "ETB (si se lanzó): Crear 2 fichas copia",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId && self.WasCastFromStack,
                (s, i, e) =>
                {
                    if (s.Cards.TryGetValue(i.SourceInstanceId, out var self))
                        ResourceEffectHandlers.CreateTokenCopies(s, i.ControllerId, self, 2, e);
                })
        ];

        // P-21: Prosperous Bandit — añadir disparador de Offspring {1} al trigger de combate existente.
        var existingBandit = map.TryGetValue("Prosperous Bandit", out var banditTriggers) ? banditTriggers : [];
        map["Prosperous Bandit"] =
        [
            .. existingBandit,
            new TriggerDefinition("prosperous_bandit_offspring", TriggerKind.EntersBattlefield, "Offspring: Crear ficha copia 1/1",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId && self.EnteredWithOffspring,
                ResolveOffspringToken)
        ];
    }

    private static bool MatchesExpend(int controllerId, GameEvent ev, int threshold) =>
        ev is ManaExpendedEvent me && me.PlayerId == controllerId && me.PreviousTotal < threshold && me.NewTotal >= threshold;

    private static int CountPermanentCardsInGraveyard(GameState state, int playerId) =>
        state.GetPlayer(playerId).Graveyard.Count(id => !CardTypeHelper.IsInstantOrSorcery(state.GetCard(id).Definition));

    private static void ResolveMuerraMain1(GameState state, StackItem item, List<GameEvent> events)
    {
        var raccoonCount = state.Battlefield.Count(id =>
        {
            var card = state.GetCard(id);
            return card.ControllerId == item.ControllerId
                && CardCharacteristicEvaluator.IsCreature(state, card)
                && CardCharacteristicEvaluator.GetEffectiveSubtypes(state, card)
                    .Any(sub => sub.Equals("Raccoon", StringComparison.OrdinalIgnoreCase));
        });
        BelloOptionChoiceRules.QueueMuerraManaChoice(state, item.ControllerId, raccoonCount, events);
    }

    private static void ResolveGigglingSkitterspikeDamage(GameState state, StackItem item, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(item.SourceInstanceId, out var source)) return;
        var power = Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(state, source));
        if (power > 0)
            TriggerHandlers.DamageEachOpponent(state, source.InstanceId, item.ControllerId, power, events);
    }

    private static void ResolveOffspringToken(GameState state, StackItem item, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(item.SourceInstanceId, out var source)) return;
        var oneOneDef = source.BaseDefinition with { BasePower = "1", BaseToughness = "1" };
        var tempCopy = new CardInstance(source.InstanceId, oneOneDef, source.OwnerId, Zone.Battlefield)
        {
            CopiedDefinition = oneOneDef
        };
        ResourceEffectHandlers.CreateTokenCopies(state, item.ControllerId, tempCopy, 1, events);
    }
}
