using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: Permanentes, tierras, estáticos, costes y eventos dinámicos de rootha_casino mage.txt (bloque B).
/// </summary>
internal static class RoothaPermanentRulesB
{
    public static void RegisterActivatedAbilities(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Ferrous Lake"] =
        [
            new(0, "{1}, {T}: +{U}{R}", ManaCost: "{1}", RequiresTap: true, IsManaAbility: true,
                Resolve: (s, i, _, e) => { ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Blue, 1, e); ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Red, 1, e); })
        ];
        map["Prismari Campus"] =
        [
            new(0, "{4}, {T}: Scry 1", ManaCost: "{4}", RequiresTap: true,
                Resolve: (s, i, _, e) => CardChoiceManager.QueueScry(s, i.ControllerId, "Prismari Campus", 1, e))
        ];
        map["Spectacle Summit"] =
        [
            new(0, "{2}{U}{R}, {T}: Surveil 1", ManaCost: "{2}{U}{R}", RequiresTap: true,
                Resolve: (s, i, _, e) => CardChoiceManager.QueueSurveil(s, i.ControllerId, "Spectacle Summit", 1, e))
        ];
        map["Restless Spire"] =
        [
            new(0, "{U}{R}: Animar como Elemental 2/1 hasta fin de turno", ManaCost: "{U}{R}",
                Resolve: (s, i, _, _) => { if (s.Cards.TryGetValue(i.SourceInstanceId, out var c) && c.CurrentZone == Zone.Battlefield) c.AnimationEffect = new PermanentAnimationEffect(2, 1, ["Elemental"], [], ExpiresAtEndOfTurn: true); })
        ];
        map["Resonating Lute"] =
        [
            new(0, "{T}: Robar 1 carta (7+ cartas en mano)", RequiresTap: true,
                ExtraValidator: (s, c) => s.GetPlayer(c.ControllerId).Hand.Count >= 7 ? null : "Resonating Lute requiere 7 o más cartas en mano.",
                Resolve: (s, i, _, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))
        ];
        map["Thunderclap Drake"] =
        [
            new(0, "{2}{U}, Sacrificar: Copiar tu próximo instantáneo/conjuro por cada lanzamiento del comandante", ManaCost: "{2}{U}", SacrificeSelf: true,
                Resolve: (s, i, _, _) =>
                {
                    var p = s.GetPlayer(i.ControllerId);
                    var casts = Math.Max(1, p.CommanderCastCount.Values.Sum());
                    p.PendingNextSpellCopiesThisTurn += casts;
                })
        ];
    }

    public static void RegisterTriggers(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Temple of Epiphany"] =
        [
            new("temple_epiphany_etb", TriggerKind.EntersBattlefield, "ETB: Scry 1",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => CardChoiceManager.QueueScry(s, i.ControllerId, "Temple of Epiphany", 1, e))
        ];
        map["Restless Spire"] =
        [
            new("restless_spire_atk", TriggerKind.Attacks, "Ataque: Scry 1",
                (_, self, ev) => ev is AttackersDeclaredEvent ad && ad.AttackerToDefenderMap.ContainsKey(self.InstanceId),
                (s, i, e) => CardChoiceManager.QueueScry(s, i.ControllerId, "Restless Spire", 1, e))
        ];
        map["Goliath Daydreamer"] =
        [
            new("goliath_daydreamer_atk", TriggerKind.Attacks, "Ataque: lanzar carta exiliada con contador Dream gratis",
                (_, self, ev) => ev is AttackersDeclaredEvent ad && ad.AttackerToDefenderMap.ContainsKey(self.InstanceId),
                (s, i, e) =>
                {
                    var dreams = s.GetPlayer(i.ControllerId).Exile
                        .Where(id => s.GetCard(id).Counters.GetValueOrDefault(CounterType.Dream) > 0).ToArray();
                    if (dreams.Length == 0) return;
                    CardChoiceManager.Queue(s, i.ControllerId, "Goliath Daydreamer", "Puedes lanzar gratis una carta exiliada con contador Dream",
                        Zone.Exile, CardChoiceScope.Own, new CardChoiceFilter(IncludeCardIds: dreams, OnlyIncludedIds: true),
                        CardChoiceOperation.SelectOnly, 0, 1, e, new CardChoiceContinuation(RoothaPermanentRulesA.GoliathDreamCastKey, i.ControllerId, []));
                })
        ];
        map["Lutri, the Spellchaser"] =
        [
            new("lutri_etb_copy", TriggerKind.EntersBattlefield, "ETB: copiar instantáneo o conjuro propio en la pila",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) =>
                {
                    var ownSpell = s.Stack.LastOrDefault(x => x.IsSpell && x.ControllerId == i.ControllerId && CardTypeHelper.IsInstantOrSorcery(s.GetCard(x.SourceInstanceId).Definition));
                    if (ownSpell is not null) TargetChoiceManager.CastSpellCopyOnStack(s, i.ControllerId, ownSpell.SourceInstanceId, ownSpell.TargetIds, "Lutri, the Spellchaser", e);
                })
        ];
        map["Rain of Riches"] =
        [
            new("rain_riches_etb", TriggerKind.EntersBattlefield, "ETB: crear 2 fichas Treasure",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => ResourceEffectHandlers.CreateTokens(s, i.ControllerId, 2, "Treasure", 0, 0, e, "Artifact Token — Treasure")),
            new("rain_riches_cascade", TriggerKind.SpellCast, "1.er hechizo con maná de Treasure: Cascade",
                (s, self, ev) => ev is SpellPutOnStackEvent sp && sp.ControllerId == self.ControllerId
                    && s.GetPlayer(self.ControllerId).HasTreasureManaThisTurn && !s.GetPlayer(self.ControllerId).UsedRainOfRichesCascadeThisTurn,
                (s, i, e) => { s.GetPlayer(i.ControllerId).UsedRainOfRichesCascadeThisTurn = true; RoothaContinuations.ResolveCascadeOrDiscover(s, i.ControllerId, Math.Max(1, i.TriggerValue), "Rain of Riches (Cascade)", false, true, e, out _); })
        ];
        map["Redoubled Stormsinger"] =
        [
            new("redoubled_stormsinger_atk", TriggerKind.Attacks, "Ataque: duplicar fichas criatura que entraron este turno (sacrificar en End Step)",
                (_, self, ev) => ev is AttackersDeclaredEvent ad && ad.AttackerToDefenderMap.ContainsKey(self.InstanceId),
                ResolveRedoubledStormsinger)
        ];
        map["Shantotto, Tactician Magician"] =
        [
            new("shantotto_cast", TriggerKind.SpellCast, "No criatura: +X/+0 (X = maná gastado) y robar si X >= 4",
                (s, self, ev) => ev is SpellPutOnStackEvent sp && sp.ControllerId == self.ControllerId && !CardTypeHelper.IsCreature(s.GetCard(sp.CardInstanceId).Definition),
                ResolveShantotto, GetTriggerValue: GetManaSpentOrMv)
        ];
        map["Tellah, Great Sage"] =
        [
            new("tellah_cast", TriggerKind.SpellCast, "No criatura: crear Hero 1/1; X>=4 roba 2; X>=8 sacrifica y daña oponentes",
                (s, self, ev) => ev is SpellPutOnStackEvent sp && sp.ControllerId == self.ControllerId && !CardTypeHelper.IsCreature(s.GetCard(sp.CardInstanceId).Definition),
                ResolveTellah, GetTriggerValue: GetManaSpentOrMv)
        ];
    }

    public static int GetSelfCostReduction(GameState state, int casterId, CardInstance card)
    {
        if (card.Definition.Name.Equals("Furygale Flocking", StringComparison.OrdinalIgnoreCase))
            return state.GetPlayer(casterId).Graveyard.Count(id => CardTypeHelper.IsInstantOrSorcery(state.GetCard(id).Definition));
        if (card.Definition.Name.Equals("Volcanic Salvo", StringComparison.OrdinalIgnoreCase))
            return state.Battlefield.Select(state.GetCard)
                .Where(c => c.ControllerId == casterId && CardCharacteristicEvaluator.IsCreature(state, c))
                .Sum(c => Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(state, c)));
        return 0;
    }

    public static int GetControlledCostReduction(CardInstance perm, bool isInstantOrSorcery) =>
        isInstantOrSorcery && CardFaceHelper.GetName(perm) is "Goblin Electromancer" or "Dirgur Focusmage // Braingeyser" or "Dirgur Focusmage" or "Thunderclap Drake"
            ? 1 : 0;

    public static void ApplySelfKeywords(GameState state, CardInstance card, List<string> keywords)
    {
        if (card.IsToken && MultiverseCompletionPermanentRules.ControlsCard(state, card.ControllerId, "Brudiclad, Telchor Engineer")
            && !keywords.Any(k => k.Equals("Haste", StringComparison.OrdinalIgnoreCase)))
            keywords.Add("Haste");
        if (CardFaceHelper.GetName(card).Equals("Restless Spire", StringComparison.OrdinalIgnoreCase)
            && state.Players[state.ActivePlayerIndex].PlayerId == card.ControllerId
            && !keywords.Any(k => k.Equals("First strike", StringComparison.OrdinalIgnoreCase)))
            keywords.Add("First strike");
    }

    public static IReadOnlyList<ActivatedAbilityDefinition> AppendDynamicManaAbilities(
        GameState state, CardInstance card, IReadOnlyList<ActivatedAbilityDefinition> current)
    {
        if (card.CurrentZone != Zone.Battlefield) return current;
        var next = current.Select(a => a.Index).DefaultIfEmpty(-1).Max() + 1;
        if (CardCharacteristicEvaluator.HasType(state, card, "Artifact")
            && MultiverseCompletionPermanentRules.ControlsCard(state, card.ControllerId, "Galazeth Prismari"))
            current = [.. current, new ActivatedAbilityDefinition(next++, "{T}: +1 maná cualquier color (Galazeth Prismari)",
                RequiresTap: true, IsManaAbility: true, RequiresManaColorChoice: true,
                Resolve: (s, i, c, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, c ?? ManaColor.Blue, 1, e))];
        if (CardFaceHelper.IsLand(card)
            && MultiverseCompletionPermanentRules.ControlsCard(state, card.ControllerId, "Resonating Lute"))
            current = [.. current, new ActivatedAbilityDefinition(next++, "{T}: +2 maná de un color (Resonating Lute)",
                RequiresTap: true, IsManaAbility: true, RequiresManaColorChoice: true,
                Resolve: (s, i, c, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, c ?? ManaColor.Blue, 2, e))];
        return current;
    }

    public static void HandleDynamicEvents(GameState state, GameEvent ev, List<GameEvent> events)
    {
        if (ev is PhaseChangedEvent { Step: TurnStep.Upkeep })
        {
            var active = state.Players[state.ActivePlayerIndex];
            foreach (var id in active.Exile.ToArray())
            {
                var c = state.GetCard(id);
                var tc = c.Counters.GetValueOrDefault(CounterType.Time);
                if (tc <= 0 || !c.Definition.OracleText.Contains("Suspend", StringComparison.OrdinalIgnoreCase)) continue;
                c.Counters[CounterType.Time] = tc - 1;
                if (tc - 1 == 0) FreeCastPromptRules.QueueFreeCastPrompt(state, active.PlayerId, c, "Suspend", FreeCastDeclineDestination.StayInExile, events);
            }
        }
        if (ev is DamageDealtEvent { IsCombatDamage: true, Amount: > 0 } dd && state.Cards.TryGetValue(dd.SourceId, out var attacker)
            && state.Players.Any(p => p.PlayerId == dd.TargetId && p.PlayerId != attacker.ControllerId))
        {
            var exiledId = state.GetPlayer(attacker.ControllerId).SurgeToVictoryExiledCardId;
            if (exiledId is int cid && state.Cards.TryGetValue(cid, out var exiled) && exiled.CurrentZone == Zone.Exile)
                TargetChoiceManager.CastSpellCopyOnStack(state, attacker.ControllerId, cid, [], "Surge to Victory", events);
        }
    }

    private static int GetManaSpentOrMv(GameState state, CardInstance _, GameEvent ev)
    {
        if (ev is not SpellPutOnStackEvent sp) return 0;
        var item = state.Stack.FirstOrDefault(x => x.StackItemId == sp.StackItemId);
        return item is { ManaSpent: > 0 } ? item.ManaSpent : (int)state.GetCard(sp.CardInstanceId).Definition.ManaValue;
    }

    private static void ResolveRedoubledStormsinger(GameState state, StackItem item, List<GameEvent> events)
    {
        var defId = state.Combat.AttackerToDefender.GetValueOrDefault(item.SourceInstanceId,
            state.Players.FirstOrDefault(p => p.PlayerId != item.ControllerId && !p.HasLost)?.PlayerId ?? 1);
        foreach (var id in state.Battlefield.ToArray())
        {
            var tok = state.GetCard(id);
            if (!tok.IsToken || tok.ControllerId != item.ControllerId || tok.EnteredBattlefieldTurnNumber != state.TurnNumber
                || !CardCharacteristicEvaluator.IsCreature(state, tok)) continue;
            var before = state.Battlefield.Count;
            ResourceEffectHandlers.CreateTokenCopies(state, item.ControllerId, tok, 1, events);
            foreach (var copyId in state.Battlefield.Skip(before))
            {
                var copy = state.GetCard(copyId);
                copy.IsTapped = true;
                copy.SacrificeAtNextEndStep = true;
                state.Combat.AttackerToDefender[copy.InstanceId] = defId;
            }
        }
    }

    private static void ResolveShantotto(GameState state, StackItem item, List<GameEvent> events)
    {
        if (state.Cards.TryGetValue(item.SourceInstanceId, out var shan) && shan.CurrentZone == Zone.Battlefield)
            shan.UntilEndOfTurnPowerBonus += item.TriggerValue;
        if (item.TriggerValue >= 4) ResourceEffectHandlers.DrawCards(state, item.ControllerId, 1, 0, events);
    }

    private static void ResolveTellah(GameState state, StackItem item, List<GameEvent> events)
    {
        ResourceEffectHandlers.CreateToken(state, item.ControllerId, "Hero", 1, 1, events, "Creature Token — Hero", colorIdentity: []);
        if (item.TriggerValue >= 4) ResourceEffectHandlers.DrawCards(state, item.ControllerId, 2, 0, events);
        if (item.TriggerValue >= 8 && state.Cards.TryGetValue(item.SourceInstanceId, out var tellah) && tellah.CurrentZone == Zone.Battlefield)
        {
            PermanentLifecycleHelper.SacrificePermanent(state, tellah.InstanceId, events);
            TriggerHandlers.DamageEachOpponent(state, tellah.InstanceId, item.ControllerId, item.TriggerValue, events);
        }
    }
}
