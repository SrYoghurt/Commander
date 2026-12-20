using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: Disparadores y continuaciones de permanentes de rootha_casino mage.txt (bloque A).
/// </summary>
internal static class RoothaPermanentRulesA
{
    public const string AlaniaOptionKey = "rootha_alania_opt";
    public const string AshlingLootKey = "rootha_ashling_loot";
    public const string AshlingTransformKey = "rootha_ashling_transform";
    public const string BrudicladCopyKey = "rootha_brudiclad_copy";
    public const string CursedMirrorCopyKey = "rootha_cursed_mirror_copy";
    public const string GoliathDreamCastKey = "rootha_goliath_dream_cast";

    public static void RegisterTriggers(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Abstract Paintmage"] =
        [
            new("abstract_paintmage_main1", TriggerKind.PrecombatMain, "Main 1: añadir {U}{R}",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.Main1 } && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId,
                (s, i, e) => { ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Blue, 1, e); ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Red, 1, e); })
        ];

        map["Alania, Divergent Storm"] =
        [
            new("alania_copy_spell", TriggerKind.SpellCast, "1.er instant/conjuro/Otter: oponente roba 1 para copiar hechizo",
                MatchesAlaniaCast, ResolveAlaniaTrigger,
                GetTargetIds: (_, _, ev) => ev is SpellPutOnStackEvent sp ? [sp.CardInstanceId] : [])
        ];

        map["Arcane Bombardment"] =
        [
            new("arcane_bombardment_cast", TriggerKind.SpellCast, "1.er instantáneo/conjuro del turno: exiliar y copiar cartas exiliadas",
                (s, self, ev) => ev is SpellPutOnStackEvent sp && sp.ControllerId == self.ControllerId
                    && CardTypeHelper.IsInstantOrSorcery(s.GetCard(sp.CardInstanceId).Definition)
                    && s.GetPlayer(self.ControllerId).InstantSorceryCastThisTurn == 1,
                ResolveArcaneBombardment)
        ];

        map["Ashling, Rekindled // Ashling, Rimebound"] =
        [
            new("ashling_etb", TriggerKind.EntersBattlefield, "ETB: descartar 1 opcional para robar 1",
                (_, self, ev) => !self.IsTransformed && ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                QueueAshlingLoot),
            new("ashling_main1", TriggerKind.PrecombatMain, "Main 1: pagar {U}/{R} para transformar y añadir maná en Rimebound",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.Main1 } && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId,
                ResolveAshlingMain1)
        ];

        map["Brudiclad, Telchor Engineer"] =
        [
            new("brudiclad_combat", TriggerKind.BeginningOfCombat, "Inicio de combate: crear Myr 2/1 y copiar ficha elegida",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.BeginningOfCombat } && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId,
                ResolveBrudicladCombat)
        ];

        map["Cursed Mirror"] =
        [
            new("cursed_mirror_etb", TriggerKind.EntersBattlefield, "ETB: copiar criatura del campo hasta fin de turno con Haste",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) =>
                {
                    var creatures = s.Battlefield.Where(id => id != i.SourceInstanceId && CardCharacteristicEvaluator.IsCreature(s, s.GetCard(id))).ToArray();
                    if (creatures.Length == 0) return;
                    CardChoiceManager.Queue(s, i.ControllerId, "Cursed Mirror", "Puedes elegir una criatura para que Cursed Mirror la copie hasta fin de turno con Haste",
                        Zone.Battlefield, CardChoiceScope.AnyPlayer, new CardChoiceFilter(IncludeCardIds: creatures, OnlyIncludedIds: true),
                        CardChoiceOperation.SelectOnly, 0, 1, e, new CardChoiceContinuation(CursedMirrorCopyKey, i.ControllerId, [i.SourceInstanceId]));
                })
        ];

        map["Dirgur Focusmage // Braingeyser"] =
        [
            new("dirgur_prepare", TriggerKind.SpellCast, "Instantáneo/conjuro MV >= 5 desde mano: preparar",
                (s, self, ev) => ev is SpellPutOnStackEvent sp && sp.ControllerId == self.ControllerId && sp.FromZone == Zone.Hand
                    && CardTypeHelper.IsInstantOrSorcery(s.GetCard(sp.CardInstanceId).Definition)
                    && s.GetCard(sp.CardInstanceId).Definition.ManaValue >= 5,
                (s, i, _) => { if (s.Cards.TryGetValue(i.SourceInstanceId, out var c)) c.IsPrepared = true; })
        ];

        map["Galazeth Prismari"] =
        [
            new("galazeth_etb", TriggerKind.EntersBattlefield, "ETB: crear ficha Treasure",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Treasure", 0, 0, e, "Artifact Token — Treasure"))
        ];

        map["Creative Technique"] = [DemonstrateTrigger("creative_demo", "Creative Technique")];
        map["Replication Technique"] = [DemonstrateTrigger("replication_demo", "Replication Technique")];
        map["Volcanic Torrent"] =
        [
            new("volcanic_torrent_cascade", TriggerKind.SpellCast, "Cascade (MV < 5)",
                (s, self, ev) => ev is SpellPutOnStackEvent sp && sp.CardInstanceId == self.InstanceId
                    && !s.Stack.Any(x => x.StackItemId == sp.StackItemId && x.IsCopy),
                (s, i, e) => RoothaContinuations.ResolveCascadeOrDiscover(s, i.ControllerId, 5, "Volcanic Torrent (Cascade)", false, true, e, out _))
        ];

        RoothaPermanentRulesB.RegisterTriggers(map);
    }

    public static bool TryResolveOption(GameState state, OptionChoiceContinuation cont, int selectedIndex, List<GameEvent> events)
    {
        if (cont.Key == AlaniaOptionKey && cont.Args.Count >= 2)
        {
            if (selectedIndex != 0) return true;
            ResourceEffectHandlers.DrawCards(state, cont.Args[1], 1, 0, events);
            TargetChoiceManager.CastSpellCopyOnStack(state, cont.ControllerId, cont.Args[0], [], "Alania, Divergent Storm", events);
            return true;
        }
        if (cont.Key == AshlingTransformKey && cont.Args.Count >= 1)
        {
            if (selectedIndex != 0 || !state.Cards.TryGetValue(cont.Args[0], out var ash) || ash.CurrentZone != Zone.Battlefield) return true;
            var cost = ash.IsTransformed ? ManaCostParser.Parse("{R}") : ManaCostParser.Parse("{U}");
            if (!ManaPaymentSolver.TryPay(state.GetPlayer(cont.ControllerId).ManaPool, cost)) return true;
            ash.IsTransformed = !ash.IsTransformed;
            if (ash.IsTransformed) ResourceEffectHandlers.AddMana(state, cont.ControllerId, ManaColor.Red, 2, events);
            else QueueAshlingLoot(state, new StackItem { StackItemId = 0, SourceInstanceId = ash.InstanceId, ControllerId = cont.ControllerId }, events);
            return true;
        }
        return false;
    }

    public static bool TryRunCardChoiceContinuation(CardChoiceContinuationContext ctx)
    {
        var (state, cont, chosen, events) = (ctx.State, ctx.Continuation, ctx.ChosenCardIds, ctx.Events);
        switch (cont.Key)
        {
            case AshlingLootKey:
                if (chosen.Count > 0) ResourceEffectHandlers.DrawCards(state, cont.ControllerId, 1, 0, events);
                return true;
            case BrudicladCopyKey:
                if (chosen.Count == 0 || !state.Cards.TryGetValue(chosen[0], out var template)) return true;
                foreach (var id in state.Battlefield)
                {
                    var tok = state.GetCard(id);
                    if (tok.ControllerId == cont.ControllerId && tok.IsToken && tok.InstanceId != template.InstanceId)
                        tok.CopiedDefinition = template.Definition;
                }
                return true;
            case CursedMirrorCopyKey when cont.Args.Count > 0:
                if (chosen.Count > 0 && state.Cards.TryGetValue(cont.Args[0], out var mirror) && state.Cards.TryGetValue(chosen[0], out var target))
                {
                    mirror.CopiedDefinition = target.Definition;
                    mirror.CopiedDefinitionExpiresAtEndOfTurn = true;
                    mirror.UntilEndOfTurnKeywords.Add("Haste");
                    mirror.HasSummoningSickness = false;
                }
                return true;
            case GoliathDreamCastKey:
                if (chosen.Count > 0 && state.Cards.TryGetValue(chosen[0], out var card) && card.CurrentZone == Zone.Exile)
                    FreeCastPromptRules.CastExiledCardFreeOnStack(state, cont.ControllerId, card, [], events);
                return true;
            default:
                return false;
        }
    }

    private static TriggerDefinition DemonstrateTrigger(string key, string name) =>
        new(key, TriggerKind.SpellCast, "Demonstrate: puedes copiar el hechizo y dar copia a un oponente",
            (s, self, ev) => ev is SpellPutOnStackEvent sp && sp.CardInstanceId == self.InstanceId
                && !s.Stack.Any(x => x.StackItemId == sp.StackItemId && x.IsCopy),
            (s, i, e) =>
            {
                var opp = s.Players.FirstOrDefault(p => p.PlayerId != i.ControllerId && !p.HasLost);
                if (opp is null) return;
                OptionChoiceManager.Queue(s, i.ControllerId, $"{name} (Demonstrate)", "¿Usar Demonstrate (tú y un oponente copian el hechizo)?",
                    ["Sí, copiar ambos", "No usar Demonstrate"],
                    new OptionChoiceContinuation(RoothaSpellRegistryB.DemonstrateOptionKey, i.ControllerId, [i.SourceInstanceId, opp.PlayerId]), e);
            });

    private static bool MatchesAlaniaCast(GameState state, CardInstance self, GameEvent ev)
    {
        if (ev is not SpellPutOnStackEvent sp || sp.ControllerId != self.ControllerId || sp.CardInstanceId == self.InstanceId) return false;
        var p = state.GetPlayer(self.ControllerId);
        var def = state.GetCard(sp.CardInstanceId).Definition;
        if (CardTypeHelper.HasType(def, "Instant") && !p.AlaniaCopiedInstantThisTurn) { p.AlaniaCopiedInstantThisTurn = true; return true; }
        if (CardTypeHelper.HasType(def, "Sorcery") && !p.AlaniaCopiedSorceryThisTurn) { p.AlaniaCopiedSorceryThisTurn = true; return true; }
        if (def.Subtypes.Any(st => st.Equals("Otter", StringComparison.OrdinalIgnoreCase)) && !p.AlaniaCopiedOtterThisTurn) { p.AlaniaCopiedOtterThisTurn = true; return true; }
        return false;
    }

    private static void ResolveAlaniaTrigger(GameState state, StackItem item, List<GameEvent> events)
    {
        var opp = state.Players.FirstOrDefault(p => p.PlayerId != item.ControllerId && !p.HasLost);
        if (opp is null || item.TargetIds.Count == 0) return;
        OptionChoiceManager.Queue(state, item.ControllerId, "Alania, Divergent Storm",
            $"¿Hacer que {opp.Name} robe 1 carta para copiar tu hechizo?",
            ["Sí, copiar hechizo", "No copiar"],
            new OptionChoiceContinuation(AlaniaOptionKey, item.ControllerId, [item.TargetIds[0], opp.PlayerId]), events);
    }

    private static void ResolveArcaneBombardment(GameState state, StackItem item, List<GameEvent> events)
    {
        var gySpells = state.GetPlayer(item.ControllerId).Graveyard
            .Where(id => CardTypeHelper.IsInstantOrSorcery(state.GetCard(id).Definition)).ToArray();
        if (gySpells.Length == 0) return;
        var exiled = state.GetCard(gySpells[0]);
        state.MoveCardZone(exiled.InstanceId, Zone.Exile);
        exiled.AttachedToId = item.SourceInstanceId;
        events.Add(new ZoneChangedEvent(exiled.InstanceId, Zone.Graveyard, Zone.Exile));
        foreach (var card in state.Cards.Values.Where(c => c.CurrentZone == Zone.Exile && c.AttachedToId == item.SourceInstanceId).ToArray())
            TargetChoiceManager.CastSpellCopyOnStack(state, item.ControllerId, card.InstanceId, [], "Arcane Bombardment", events);
    }

    private static void QueueAshlingLoot(GameState state, StackItem item, List<GameEvent> events)
    {
        if (state.GetPlayer(item.ControllerId).Hand.Count == 0) return;
        CardChoiceManager.Queue(state, item.ControllerId, "Ashling, Rekindled", "Puedes descartar 1 carta para robar 1 carta",
            Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(), CardChoiceOperation.Discard, 0, 1, events,
            new CardChoiceContinuation(AshlingLootKey, item.ControllerId, []));
    }

    private static void ResolveAshlingMain1(GameState state, StackItem item, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(item.SourceInstanceId, out var ash) || ash.CurrentZone != Zone.Battlefield) return;
        if (ash.IsTransformed) ResourceEffectHandlers.AddMana(state, item.ControllerId, ManaColor.Red, 2, events);
        var costText = ash.IsTransformed ? "{R}" : "{U}";
        if (!ManaPaymentSolver.CanPay(state.GetPlayer(item.ControllerId).ManaPool, ManaCostParser.Parse(costText))) return;
        OptionChoiceManager.Queue(state, item.ControllerId, CardFaceHelper.GetName(ash), $"¿Pagar {costText} para transformar a Ashling?",
            [$"Pagar {costText} y transformar", "No transformar"],
            new OptionChoiceContinuation(AshlingTransformKey, item.ControllerId, [ash.InstanceId]), events);
    }

    private static void ResolveBrudicladCombat(GameState state, StackItem item, List<GameEvent> events)
    {
        ResourceEffectHandlers.CreateToken(state, item.ControllerId, "Phyrexian Myr", 2, 1, events,
            "Artifact Creature Token — Phyrexian Myr", colors: ["U"]);
        var tokens = state.Battlefield.Where(id => state.GetCard(id).ControllerId == item.ControllerId && state.GetCard(id).IsToken).ToArray();
        if (tokens.Length < 2) return;
        CardChoiceManager.Queue(state, item.ControllerId, "Brudiclad, Telchor Engineer",
            "Puedes elegir una ficha propia para que todas tus demás fichas se conviertan en copias de ella",
            Zone.Battlefield, CardChoiceScope.Own, new CardChoiceFilter(IncludeCardIds: tokens, OnlyIncludedIds: true),
            CardChoiceOperation.SelectOnly, 0, 1, events, new CardChoiceContinuation(BrudicladCopyKey, item.ControllerId, []));
    }
}
