using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: Permanentes, habilidades activadas y eventos dinámicos de cierre para Kuja.txt
/// (Dreadhorde Arcanist, Mishra's Bauble, Zealous Conscripts, Great Hall of the Biblioplex,
/// Hellish Rebuke, Rebound y exilio diferido de Twinflame).
/// </summary>
internal static class KujaCompletionPermanentRules
{
    public static void RegisterActivatedAbilities(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Mishra's Bauble"] =
        [
            new ActivatedAbilityDefinition(
                0, "{T}, Sacrificar: Ver carta superior de biblioteca objetivo y robar en el próximo Upkeep",
                RequiresTap: true, SacrificeSelf: true, TargetKind: TargetKind.Player,
                Resolve: (s, i, _, e) =>
                {
                    if (i.TargetIds.Count > 0 && s.Players.Any(p => p.PlayerId == i.TargetIds[0] && !p.HasLost))
                    {
                        var targetLib = s.GetPlayer(i.TargetIds[0]).Library;
                        if (targetLib.Count > 0)
                        {
                            var topId = targetLib[^1];
                            e.Add(new CardsRevealedEvent(i.ControllerId, [topId], [s.GetCard(topId).Definition.Name]));
                        }
                    }
                    s.GetPlayer(i.ControllerId).PendingNextUpkeepDraws++;
                })
        ];

        map["Great Hall of the Biblioplex"] =
        [
            new ActivatedAbilityDefinition(
                0, "{5}: Convertirse en criatura Wizard 2/4 (sigue siendo tierra)",
                ManaCost: "{5}",
                Resolve: (s, i, _, _) =>
                {
                    if (!s.Cards.TryGetValue(i.SourceInstanceId, out var c) || c.CurrentZone != Zone.Battlefield) return;
                    if (CardCharacteristicEvaluator.IsCreature(s, c)) return;
                    c.AnimationEffect = new PermanentAnimationEffect(2, 4, ["Wizard"], [], ExpiresAtEndOfTurn: false);
                })
        ];
    }

    public static void RegisterTriggers(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Dreadhorde Arcanist"] =
        [
            new TriggerDefinition("dreadhorde_arcanist_attack", TriggerKind.Attacks,
                "Ataque: lanzar instantáneo o conjuro del cementerio (MV <= fuerza) gratis",
                (s, self, ev) => ev is AttackersDeclaredEvent ad
                    && (ad.AttackerToDefenderMap.ContainsKey(self.InstanceId)
                        || s.Combat.AttackerToPlaneswalker.ContainsKey(self.InstanceId)),
                (s, i, e) =>
                {
                    if (!s.Cards.TryGetValue(i.SourceInstanceId, out var arc) || arc.CurrentZone != Zone.Battlefield) return;
                    var maxMv = Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(s, arc));
                    TargetChoiceManager.Queue(
                        s, i.ControllerId, arc.InstanceId, "Dreadhorde Arcanist",
                        $"Puedes lanzar un instantáneo o conjuro de tu cementerio (MV <= {maxMv}) sin pagar su coste",
                        TargetKind.InstantOrSorceryInOwnGraveyard, TargetChoiceEffectKind.DreadhordeArcanistCast, maxMv,
                        isOptional: true, e, cardFilter: id => (int)s.GetCard(id).Definition.ManaValue <= maxMv);
                })
        ];

        map["Zealous Conscripts"] =
        [
            new TriggerDefinition("zealous_conscripts_etb", TriggerKind.EntersBattlefield,
                "ETB: tomar control de permanente objetivo hasta fin de turno, enderezar y dar Haste",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => TargetChoiceManager.Queue(
                    s, i.ControllerId, i.SourceInstanceId, "Zealous Conscripts",
                    "Elige permanente objetivo para tomar su control hasta fin de turno",
                    TargetKind.Permanent, TargetChoiceEffectKind.ZealousConscriptsSteal, 0, isOptional: false, e))
        ];

        map["Great Hall of the Biblioplex"] =
        [
            new TriggerDefinition("biblioplex_wizard_pump", TriggerKind.SpellCast,
                "Instantáneo/conjuro propio (si es Wizard): +1/+0 hasta fin de turno",
                (s, self, ev) => ev is SpellPutOnStackEvent sp && sp.ControllerId == self.ControllerId
                    && CardCharacteristicEvaluator.IsCreature(s, self)
                    && CardTypeHelper.IsInstantOrSorcery(s.GetCard(sp.CardInstanceId).Definition),
                (s, i, _) =>
                {
                    if (s.Cards.TryGetValue(i.SourceInstanceId, out var c) && c.CurrentZone == Zone.Battlefield)
                        c.UntilEndOfTurnPowerBonus += 1;
                })
        ];
    }

    public static bool TryApplyTargetChoice(
        GameState state, PendingTargetChoice choice, int targetId, bool isPlayer, List<GameEvent> events)
    {
        if (isPlayer) return false;
        if (choice.EffectKind == TargetChoiceEffectKind.DreadhordeArcanistCast)
        {
            if (!state.Cards.TryGetValue(targetId, out var spellCard) || spellCard.CurrentZone != Zone.Graveyard) return true;
            state.GetPlayer(choice.PlayerId).SpellsCastThisTurn++;
            state.GetPlayer(choice.PlayerId).InstantSorceryCastThisTurn++;
            state.MoveCardZone(spellCard.InstanceId, Zone.Stack);
            events.Add(new ZoneChangedEvent(spellCard.InstanceId, Zone.Graveyard, Zone.Stack));
            var stackItem = new StackItem
            {
                StackItemId = state.AllocateStackItemId(),
                SourceInstanceId = spellCard.InstanceId,
                ControllerId = choice.PlayerId,
                IsSpell = true,
                CastOption = CastOptionKind.Flashback,
                CastFromZone = Zone.Graveyard
            };
            state.Stack.Add(stackItem);
            events.Add(new SpellPutOnStackEvent(stackItem.StackItemId, spellCard.InstanceId, choice.PlayerId, [], Zone.Graveyard, NoManaSpent: true));
            return true;
        }

        if (choice.EffectKind == TargetChoiceEffectKind.ZealousConscriptsSteal)
        {
            if (!state.Cards.TryGetValue(targetId, out var perm) || perm.CurrentZone != Zone.Battlefield) return true;
            if (perm.ControllerId != choice.PlayerId)
            {
                perm.ReturnControlAtEndOfTurnToPlayerId ??= perm.ControllerId;
                perm.ControllerId = choice.PlayerId;
            }
            if (perm.IsTapped) { perm.IsTapped = false; events.Add(new PermanentTappedEvent(perm.InstanceId, false)); }
            if (!perm.UntilEndOfTurnKeywords.Contains("Haste", StringComparer.OrdinalIgnoreCase))
                perm.UntilEndOfTurnKeywords.Add("Haste");
            perm.HasSummoningSickness = false;
            return true;
        }

        return false;
    }

    public static void HandleDynamicEvents(GameState state, GameEvent ev, List<GameEvent> events)
    {
        if (ev is DamageDealtEvent { Amount: > 0 } dd
            && state.Players.Any(p => p.PlayerId == dd.TargetId && p.HellishRebukeActiveThisTurn)
            && state.Cards.TryGetValue(dd.SourceId, out var src) && src.CurrentZone == Zone.Battlefield
            && src.ControllerId != dd.TargetId)
        {
            var oppId = src.ControllerId;
            PermanentLifecycleHelper.SacrificePermanent(state, src.InstanceId, events);
            ResourceEffectHandlers.AdjustLife(state.GetPlayer(oppId), -2, events);
        }

        if (ev is PhaseChangedEvent { Step: TurnStep.Upkeep })
        {
            foreach (var p in state.Players.Where(p => !p.HasLost && p.PendingNextUpkeepDraws > 0))
            {
                var draws = p.PendingNextUpkeepDraws;
                p.PendingNextUpkeepDraws = 0;
                ResourceEffectHandlers.DrawCards(state, p.PlayerId, draws, 0, events);
            }

            var active = state.Players[state.ActivePlayerIndex];
            foreach (var cardId in active.ReboundExiledCardIds.ToArray())
            {
                active.ReboundExiledCardIds.Remove(cardId);
                if (!state.Cards.TryGetValue(cardId, out var c) || c.CurrentZone != Zone.Exile) continue;
                OptionChoiceManager.Queue(
                    state, active.PlayerId, $"Rebound: {c.Definition.Name}",
                    $"¿Lanzar {c.Definition.Name} desde el exilio sin pagar su coste (Rebound)?",
                    [$"Lanzar {c.Definition.Name} gratis", "Dejar en el exilio"],
                    new OptionChoiceContinuation(KujaCompletionSpellRegistry.ReboundCastKey, active.PlayerId, [cardId]), events);
            }
        }

        if (ev is PhaseChangedEvent { Step: TurnStep.EndStep })
        {
            foreach (var id in state.Battlefield.Where(id => state.GetCard(id).ExileAtNextEndStep).ToArray())
            {
                state.MoveCardZone(id, Zone.Exile);
                events.Add(new ZoneChangedEvent(id, Zone.Battlefield, Zone.Exile));
            }
        }
    }
}
