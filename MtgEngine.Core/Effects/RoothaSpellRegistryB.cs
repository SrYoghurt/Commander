using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: Hechizos grandes, Cascade/Discover/Demonstrate/Exilio de cierre para rootha_casino mage.txt (bloque B).
/// </summary>
internal static class RoothaSpellRegistryB
{
    public const string BlatantStealKey = "rootha_blatant_steal";
    public const string ExpressiveHandKey = "rootha_expressive_hand";
    public const string ExpressiveExileKey = "rootha_expressive_exile";
    public const string FlowStateBottomKey = "rootha_flow_state_bottom";
    public const string AbstractPileOptionKey = "rootha_abstract_pile_opt";
    public const string AbstractCastFreeKey = "rootha_abstract_cast_free";
    public const string FloodPutPermanentKey = "rootha_flood_put_perm";
    public const string RecklessChoiceOptionKey = "rootha_reckless_opt";
    public const string DemonstrateOptionKey = "rootha_demonstrate_opt";

    public static void Register(Dictionary<string, SpellEffectDefinition> map)
    {
        map["Abstract Performance"] = new(TargetKind.None, string.Empty, ResolveAbstractPerformance);
        map["Aminatou's Augury"] = new(TargetKind.None, string.Empty, ResolveAminatousAugury);
        map["Creative Technique"] = new(TargetKind.None, string.Empty, ResolveCreativeTechnique);
        map["Replication Technique"] = new(TargetKind.Permanent, "Elige permanente propio objetivo para copiar",
            (s, i, e) => { if (i.TargetIds.Count > 0 && s.Cards.TryGetValue(i.TargetIds[0], out var c) && c.CurrentZone == Zone.Battlefield) ResourceEffectHandlers.CreateTokenCopies(s, i.ControllerId, c, 1, e); });
        map["Flood of Tears"] = new(TargetKind.None, string.Empty, ResolveFloodOfTears);
        map["Hit the Mother Lode"] = new(TargetKind.None, string.Empty, ResolveHitTheMotherLode);
        map["Magma Opus"] = new(TargetKind.CreatureOrPlayer, "Elige objetivo para los 4 daños de Magma Opus", ResolveMagmaOpus);
        map["Mnemonic Deluge"] = new(TargetKind.CardInGraveyard, "Elige instantáneo o conjuro en cementerio", ResolveMnemonicDeluge,
            ExtraTargetCheck: (s, _, tid) => s.Cards.TryGetValue(tid, out var c) && CardTypeHelper.IsInstantOrSorcery(c.Definition) ? null : "El objetivo debe ser un instantáneo o conjuro.",
            ExileOnResolve: true);
        map["Reckless Endeavor"] = new(TargetKind.None, string.Empty, ResolveRecklessEndeavor);
        map["Rousing Refrain"] = new(TargetKind.Player, "Elige oponente objetivo", ResolveRousingRefrain,
            ExtraTargetCheck: SpellCastRules.RequireOpponentPlayer, ExileOnResolve: true);
        map["Surge to Victory"] = new(TargetKind.CardInGraveyard, "Elige instantáneo o conjuro de tu cementerio", ResolveSurgeToVictory,
            ExtraTargetCheck: (s, casterId, tid) => s.Cards.TryGetValue(tid, out var c) && c.OwnerId == casterId && CardTypeHelper.IsInstantOrSorcery(c.Definition) ? null : "Debe ser un instantáneo o conjuro en tu cementerio.");
        map["Volcanic Torrent"] = new(TargetKind.None, string.Empty, ResolveVolcanicTorrent);
    }

    public static void ResolveExpressiveIteration(GameState state, StackItem item, List<GameEvent> events)
    {
        var lib = state.GetPlayer(item.ControllerId).Library;
        var take = Math.Min(3, lib.Count);
        if (take == 0) return;
        var topIds = Enumerable.Range(1, take).Select(off => lib[^off]).ToArray();
        CardChoiceManager.Queue(state, item.ControllerId, "Expressive Iteration",
            "Elige 1 carta para poner en tu mano", Zone.Library, CardChoiceScope.Own,
            new CardChoiceFilter(IncludeCardIds: topIds, OnlyIncludedIds: true), CardChoiceOperation.ReturnToHand, 1, 1, events,
            new CardChoiceContinuation(ExpressiveHandKey, item.ControllerId, topIds));
    }

    public static void ResolveFlowState(GameState state, StackItem item, List<GameEvent> events)
    {
        var p = state.GetPlayer(item.ControllerId);
        var take = Math.Min(3, p.Library.Count);
        if (take == 0) return;
        var topIds = Enumerable.Range(1, take).Select(off => p.Library[^off]).ToArray();
        var hasInstAndSorc = p.Graveyard.Any(id => CardTypeHelper.HasType(state.GetCard(id).Definition, "Instant"))
            && p.Graveyard.Any(id => CardTypeHelper.HasType(state.GetCard(id).Definition, "Sorcery"));
        var pick = Math.Min(hasInstAndSorc ? 2 : 1, topIds.Length);
        CardChoiceManager.Queue(state, item.ControllerId, "Flow State",
            $"Elige {pick} carta(s) para tu mano (el resto va al fondo)", Zone.Library, CardChoiceScope.Own,
            new CardChoiceFilter(IncludeCardIds: topIds, OnlyIncludedIds: true), CardChoiceOperation.ReturnToHand, pick, pick, events,
            new CardChoiceContinuation(FlowStateBottomKey, item.ControllerId, topIds));
    }

    private static void ResolveAbstractPerformance(GameState state, StackItem item, List<GameEvent> events)
    {
        var lib = state.GetPlayer(item.ControllerId).Library;
        var exiled = new List<int>();
        for (var k = 0; k < 8 && lib.Count > 0; k++) { var id = lib[^1]; state.MoveCardZone(id, Zone.Exile); events.Add(new ZoneChangedEvent(id, Zone.Library, Zone.Exile)); exiled.Add(id); }
        if (exiled.Count == 0) return;
        var split = Math.Min(4, exiled.Count);
        var opp = state.Players.FirstOrDefault(p => p.PlayerId != item.ControllerId && !p.HasLost);
        if (opp is null) return;
        OptionChoiceManager.Queue(state, opp.PlayerId, "Abstract Performance", "Elige qué pila enviar al cementerio",
            ["Pila 1 (bocabajo) al cementerio", "Pila 2 (bocarriba) al cementerio"],
            new OptionChoiceContinuation(AbstractPileOptionKey, opp.PlayerId, [item.ControllerId, split, .. exiled]), events);
    }

    private static void ResolveAminatousAugury(GameState state, StackItem item, List<GameEvent> events)
    {
        var lib = state.GetPlayer(item.ControllerId).Library;
        var exiled = new List<int>();
        for (var k = 0; k < 8 && lib.Count > 0; k++)
        {
            var id = lib[^1];
            var card = state.GetCard(id);
            state.MoveCardZone(id, Zone.Exile);
            events.Add(new ZoneChangedEvent(id, Zone.Library, Zone.Exile));
            if (!CardTypeHelper.IsLand(card.Definition))
                card.ExilePlayPermission = new PlayFromExilePermission(item.ControllerId, ExilePlayExpiry.EndOfCurrentTurn, state.TurnNumber, FreeCast: true);
            exiled.Add(id);
        }
        var lands = exiled.Where(id => CardTypeHelper.IsLand(state.GetCard(id).Definition)).ToArray();
        if (lands.Length > 0)
            CardChoiceManager.Queue(state, item.ControllerId, "Aminatou's Augury", "Puedes poner 1 tierra exiliada en el campo",
                Zone.Exile, CardChoiceScope.Own, new CardChoiceFilter(IncludeCardIds: lands, OnlyIncludedIds: true),
                CardChoiceOperation.ReturnToBattlefield, 0, 1, events);
    }

    private static void ResolveCreativeTechnique(GameState state, StackItem item, List<GameEvent> events)
    {
        ResourceEffectHandlers.ShuffleList(state.GetPlayer(item.ControllerId).Library);
        RoothaContinuations.ResolveCascadeOrDiscover(state, item.ControllerId, 99, "Creative Technique", false, false, events, out _);
    }

    private static void ResolveFloodOfTears(GameState state, StackItem item, List<GameEvent> events)
    {
        var ownNontoken = 0;
        foreach (var id in state.Battlefield.ToArray())
        {
            var c = state.GetCard(id);
            if (CardFaceHelper.IsLand(c)) continue;
            if (c.ControllerId == item.ControllerId && !c.IsToken) ownNontoken++;
            state.MoveCardZone(id, Zone.Hand);
            events.Add(new ZoneChangedEvent(id, Zone.Battlefield, Zone.Hand));
        }
        if (ownNontoken < 4) return;
        var perms = state.GetPlayer(item.ControllerId).Hand.Where(id => !CardTypeHelper.IsInstantOrSorcery(state.GetCard(id).Definition)).ToArray();
        if (perms.Length > 0)
            CardChoiceManager.Queue(state, item.ControllerId, "Flood of Tears", "Puedes poner 1 carta de permanente de tu mano en el campo",
                Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(IncludeCardIds: perms, OnlyIncludedIds: true),
                CardChoiceOperation.SelectOnly, 0, 1, events, new CardChoiceContinuation(FloodPutPermanentKey, item.ControllerId, []));
    }

    private static void ResolveHitTheMotherLode(GameState state, StackItem item, List<GameEvent> events)
    {
        RoothaContinuations.ResolveCascadeOrDiscover(state, item.ControllerId, 10, "Hit the Mother Lode", true, false, events, out var mv);
        var diff = Math.Max(0, 10 - mv);
        var before = state.Battlefield.Count;
        for (var i = 0; i < diff; i++)
            ResourceEffectHandlers.CreateToken(state, item.ControllerId, "Treasure", 0, 0, events, "Artifact Token — Treasure");
        foreach (var id in state.Battlefield.Skip(before)) state.GetCard(id).IsTapped = true;
    }

    private static void ResolveMagmaOpus(GameState state, StackItem item, List<GameEvent> events)
    {
        InteractionEffectHandlers.DamageTarget(state, item, 4, events);
        ResourceEffectHandlers.CreateToken(state, item.ControllerId, "Elemental", 4, 4, events, "Creature Token — Elemental", colors: ["U", "R"]);
        ResourceEffectHandlers.DrawCards(state, item.ControllerId, 2, 0, events);
    }

    private static void ResolveMnemonicDeluge(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var gyCard) || gyCard.CurrentZone != Zone.Graveyard) return;
        state.MoveCardZone(gyCard.InstanceId, Zone.Exile);
        events.Add(new ZoneChangedEvent(gyCard.InstanceId, Zone.Graveyard, Zone.Exile));
        for (var k = 0; k < 3; k++)
            TargetChoiceManager.CastSpellCopyOnStack(state, item.ControllerId, gyCard.InstanceId, [], "Mnemonic Deluge", events);
    }

    private static void ResolveRecklessEndeavor(GameState state, StackItem item, List<GameEvent> events)
    {
        var r1 = ((state.TurnNumber * 5 + item.StackItemId) % 12) + 1;
        var r2 = ((state.TurnNumber * 7 + item.SourceInstanceId + 3) % 12) + 1;
        OptionChoiceManager.Queue(state, item.ControllerId, "Reckless Endeavor", $"Dados: {r1} y {r2}. Elige cuál es daño y cuál Treasures",
            [$"{r1} daño a criaturas y {r2} Treasures", $"{r2} daño a criaturas y {r1} Treasures"],
            new OptionChoiceContinuation(RecklessChoiceOptionKey, item.ControllerId, [item.SourceInstanceId, r1, r2]), events);
    }

    private static void ResolveRousingRefrain(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count > 0)
        {
            var count = state.GetPlayer(item.TargetIds[0]).Hand.Count;
            if (count > 0) ResourceEffectHandlers.AddMana(state, item.ControllerId, ManaColor.Red, count, events);
        }
        state.GetPlayer(item.ControllerId).KeepsRedManaUntilEndOfTurn = true;
        if (state.Cards.TryGetValue(item.SourceInstanceId, out var self))
            PermanentLifecycleHelper.AddCounters(self, item.ControllerId, CounterType.Time, 3, events);
    }

    private static void ResolveSurgeToVictory(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var gyCard) || gyCard.CurrentZone != Zone.Graveyard) return;
        var x = (int)gyCard.Definition.ManaValue;
        state.MoveCardZone(gyCard.InstanceId, Zone.Exile);
        events.Add(new ZoneChangedEvent(gyCard.InstanceId, Zone.Graveyard, Zone.Exile));
        foreach (var id in state.Battlefield)
        {
            var c = state.GetCard(id);
            if (c.ControllerId == item.ControllerId && CardCharacteristicEvaluator.IsCreature(state, c))
                c.UntilEndOfTurnPowerBonus += x;
        }
        state.GetPlayer(item.ControllerId).SurgeToVictoryExiledCardId = gyCard.InstanceId;
    }

    private static void ResolveVolcanicTorrent(GameState state, StackItem item, List<GameEvent> events)
    {
        var dmg = Math.Max(1, state.GetPlayer(item.ControllerId).SpellsCastThisTurn);
        var source = state.Cards.GetValueOrDefault(item.SourceInstanceId);
        foreach (var id in state.Battlefield.ToArray())
        {
            var c = state.GetCard(id);
            if (c.ControllerId == item.ControllerId) continue;
            if (!CardCharacteristicEvaluator.IsCreature(state, c) && !CardFaceHelper.IsPlaneswalker(c)) continue;
            var finalDmg = DamageReplacementCalculator.ComputeModifiedDamage(state, source, c.ControllerId, dmg, false);
            if (CardCharacteristicEvaluator.IsCreature(state, c)) c.DamageMarked += finalDmg;
            if (CardFaceHelper.IsPlaneswalker(c)) c.Counters[CounterType.Loyalty] = Math.Max(0, c.Counters.GetValueOrDefault(CounterType.Loyalty, 0) - finalDmg);
            events.Add(new DamageDealtEvent(item.SourceInstanceId, id, finalDmg, false, false));
        }
    }
}
