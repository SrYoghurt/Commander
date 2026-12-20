using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: Reglas de Torrential Gearhulk, Emet-Selch, Fandaniel y Jin-Gitaxias // The Great Synthesis para neko waifu.txt.
/// </summary>
internal static class NekoWaifuSagaAndWizardRules
{
    public static void RegisterActivatedAbilities(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Jin-Gitaxias // The Great Synthesis"] =
        [
            new ActivatedAbilityDefinition(0, "{3}{U}: Exiliar y devolver transformado como The Great Synthesis (7+ cartas en mano)",
                ManaCost: "{3}{U}", SorcerySpeedOnly: true,
                ExtraValidator: (s, c) => !c.IsTransformed && s.GetPlayer(c.ControllerId).Hand.Count >= 7
                    ? null : "Requiere 7 o más cartas en mano y estar en su cara frontal.",
                Resolve: ResolveJinGitaxiasTransform)
        ];
    }

    public static void RegisterTriggers(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Torrential Gearhulk"] =
        [
            new TriggerDefinition("torrential_gearhulk_etb", TriggerKind.EntersBattlefield, "ETB: lanzar instantáneo del cementerio gratis",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => CardChoiceManager.Queue(s, i.ControllerId, "Torrential Gearhulk",
                    "Puedes elegir un instantáneo de tu cementerio para lanzarlo gratis",
                    Zone.Graveyard, CardChoiceScope.Own, new CardChoiceFilter(Types: ["Instant"]),
                    CardChoiceOperation.SelectOnly, 0, 1, e,
                    new CardChoiceContinuation(NekoWaifuSpellRegistry.TorrentialGearhulkCastKey, i.ControllerId, [])))
        ];

        map["Emet-Selch of the Third Seat"] =
        [
            new TriggerDefinition("emet_selch_life_lost", TriggerKind.OpponentLostLife, "Oponente pierde vida (1/turno): lanzar instantáneo/conjuro del cementerio",
                (s, self, ev) => ev is LifeChangedEvent lc && lc.NewLife < lc.OldLife
                    && lc.PlayerId != self.ControllerId && !s.GetPlayer(self.ControllerId).EmetSelchTriggeredThisTurn,
                ResolveEmetSelchTrigger)
        ];

        map["Fandaniel, Telophoroi Ascian"] =
        [
            new TriggerDefinition("fandaniel_surveil", TriggerKind.SpellCast, "Lanzar instantáneo/conjuro: Surveil 1",
                (s, self, ev) => ev is SpellPutOnStackEvent sp && sp.ControllerId == self.ControllerId
                    && CardTypeHelper.IsInstantOrSorcery(s.GetCard(sp.CardInstanceId).Definition),
                (s, i, e) => CardChoiceManager.QueueSurveil(s, i.ControllerId, "Fandaniel, Telophoroi Ascian", 1, e)),
            new TriggerDefinition("fandaniel_endstep", TriggerKind.EndStep, "End Step: cada oponente sacrifica criatura no-ficha o pierde vida",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.EndStep } && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId,
                ResolveFandanielEndStep)
        ];

        map["Jin-Gitaxias // The Great Synthesis"] =
        [
            new TriggerDefinition("jin_gitaxias_draw", TriggerKind.SpellCast, "Hechizo no criatura MV >= 3: robar 1 carta",
                (s, self, ev) => !self.IsTransformed && ev is SpellPutOnStackEvent sp && sp.ControllerId == self.ControllerId
                    && !CardTypeHelper.IsCreature(s.GetCard(sp.CardInstanceId).Definition)
                    && s.GetCard(sp.CardInstanceId).Definition.ManaValue >= 3,
                (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e)),
            new TriggerDefinition("great_synthesis_chapter", TriggerKind.PrecombatMain, "The Great Synthesis: avanzar capítulo II / III",
                (s, self, ev) => self.IsTransformed && ev is PhaseChangedEvent { Step: TurnStep.Main1 }
                    && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId,
                ResolveGreatSynthesisNextChapter)
        ];
    }

    private static void ResolveEmetSelchTrigger(GameState state, StackItem item, List<GameEvent> events)
    {
        var player = state.GetPlayer(item.ControllerId);
        if (player.EmetSelchTriggeredThisTurn) return;
        player.EmetSelchTriggeredThisTurn = true;
        CardChoiceManager.Queue(state, item.ControllerId, "Emet-Selch of the Third Seat",
            "Puedes elegir un instantáneo o conjuro de tu cementerio para lanzarlo",
            Zone.Graveyard, CardChoiceScope.Own, new CardChoiceFilter(Types: ["Instant", "Sorcery"]),
            CardChoiceOperation.SelectOnly, 0, 1, events,
            new CardChoiceContinuation(NekoWaifuSpellRegistry.EmetSelchCastKey, item.ControllerId, []));
    }

    private static void ResolveFandanielEndStep(GameState state, StackItem item, List<GameEvent> events)
    {
        var spellCount = state.GetPlayer(item.ControllerId).Graveyard
            .Count(id => CardTypeHelper.IsInstantOrSorcery(state.GetCard(id).Definition));
        var lifeLoss = spellCount * 2;
        foreach (var opp in state.Players.Where(p => p.PlayerId != item.ControllerId && !p.HasLost))
        {
            var nontokenCreatures = state.Battlefield.Where(id =>
                state.GetCard(id).ControllerId == opp.PlayerId && !state.GetCard(id).IsToken
                && CardCharacteristicEvaluator.IsCreature(state, state.GetCard(id))).ToArray();
            if (nontokenCreatures.Length == 0)
            {
                if (lifeLoss > 0) ResourceEffectHandlers.AdjustLife(opp, -lifeLoss, events);
                continue;
            }
            CardChoiceManager.Queue(state, opp.PlayerId, "Fandaniel, Telophoroi Ascian",
                $"Puedes sacrificar una criatura no ficha o perder {lifeLoss} vidas",
                Zone.Battlefield, CardChoiceScope.Own,
                new CardChoiceFilter(IncludeCardIds: nontokenCreatures, OnlyIncludedIds: true),
                CardChoiceOperation.Sacrifice, 0, 1, events,
                new CardChoiceContinuation(NekoWaifuSpellRegistry.FandanielSacOrLoseKey, opp.PlayerId, [opp.PlayerId, lifeLoss]));
        }
    }

    private static void ResolveJinGitaxiasTransform(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(item.SourceInstanceId, out var jin) || jin.CurrentZone != Zone.Battlefield) return;
        state.MoveCardZone(jin.InstanceId, Zone.Exile);
        events.Add(new ZoneChangedEvent(jin.InstanceId, Zone.Battlefield, Zone.Exile));
        state.MoveCardZone(jin.InstanceId, Zone.Battlefield);
        jin.ControllerId = jin.OwnerId;
        jin.IsTransformed = true;
        jin.Counters[CounterType.Lore] = 1;
        events.Add(new ZoneChangedEvent(jin.InstanceId, Zone.Exile, Zone.Battlefield));
        events.Add(new PermanentEnteredBattlefieldEvent(jin.InstanceId, CardFaceHelper.GetName(jin), jin.ControllerId, false));
        var handCount = state.GetPlayer(jin.ControllerId).Hand.Count;
        if (handCount > 0) ResourceEffectHandlers.DrawCards(state, jin.ControllerId, handCount, 0, events);
    }

    private static void ResolveGreatSynthesisNextChapter(GameState state, StackItem item, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(item.SourceInstanceId, out var saga) || saga.CurrentZone != Zone.Battlefield) return;
        var nextLore = saga.Counters.GetValueOrDefault(CounterType.Lore, 1) + 1;
        saga.Counters[CounterType.Lore] = nextLore;
        if (nextLore == 2)
        {
            foreach (var id in state.Battlefield.ToArray())
            {
                var c = state.GetCard(id);
                if (!CardCharacteristicEvaluator.IsCreature(state, c)
                    || CardCharacteristicEvaluator.GetEffectiveSubtypes(state, c).Any(st => st.Equals("Phyrexian", StringComparison.OrdinalIgnoreCase)))
                    continue;
                state.MoveCardZone(id, Zone.Hand);
                events.Add(new ZoneChangedEvent(id, Zone.Battlefield, Zone.Hand));
            }
            return;
        }
        if (nextLore < 3) return;
        var castable = state.GetPlayer(item.ControllerId).Hand
            .Where(id => !CardTypeHelper.IsLand(state.GetCard(id).Definition)).ToArray();
        CardChoiceManager.Queue(state, item.ControllerId, "The Great Synthesis",
            "Capítulo III: elige cualquier cantidad de hechizos de tu mano para lanzarlos sin pagar su coste",
            Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(IncludeCardIds: castable, OnlyIncludedIds: true),
            CardChoiceOperation.SelectOnly, 0, castable.Length, events,
            new CardChoiceContinuation(NekoWaifuSpellRegistry.GreatSynthesisFreeCastKey, item.ControllerId, [saga.InstanceId]));
    }
}
