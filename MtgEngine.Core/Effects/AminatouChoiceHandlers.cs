using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: Continuaciones de elección, Saga Summon: Bahamut, Manifest dread, Mobilize y eventos diferidos de Aminatou.
/// </summary>
internal static class AminatouChoiceHandlers
{
    public const string ManifestDreadKey = "aminatou_manifest_dread";
    public const string MalcolmDiscardKey = "aminatou_malcolm_discard";
    public const string MalcolmFreeCastOptionKey = "aminatou_malcolm_free_cast";
    public const string RaffineConniveKey = "aminatou_raffine_connive";

    private static readonly CardDefinition ManifestedCreatureDef = new()
    {
        OracleId = "manifested-2-2",
        ScryfallId = "manifested-2-2",
        Name = "Manifested Creature",
        Types = ["Creature"],
        BasePower = "2",
        BaseToughness = "2"
    };

    public static bool TryRunCardChoiceContinuation(CardChoiceContinuationContext ctx)
    {
        if (ctx.Continuation.Key == ManifestDreadKey) { ResolveManifestDread(ctx); return true; }
        if (ctx.Continuation.Key == MalcolmDiscardKey) { ResolveMalcolmDiscard(ctx); return true; }
        if (ctx.Continuation.Key == RaffineConniveKey && ctx.Args.Count > 0)
        {
            var nonlands = ctx.ChosenCardIds.Count(id => !CardTypeHelper.IsLand(ctx.State.GetCard(id).Definition));
            if (nonlands > 0 && ctx.State.Cards.TryGetValue(ctx.Args[0], out var target) && target.CurrentZone == Zone.Battlefield)
                PermanentLifecycleHelper.AddCounters(target, ctx.ControllerId, CounterType.PlusOnePlusOne, nonlands, ctx.Events);
            return true;
        }
        return false;
    }

    public static bool TryResolveOption(
        GameState state, OptionChoiceContinuation continuation, int selectedOptionIndex, List<GameEvent> events)
    {
        if (continuation.Key != MalcolmFreeCastOptionKey) return false;
        if (selectedOptionIndex != 0 || continuation.Args.Count == 0) return true;
        if (!state.Cards.TryGetValue(continuation.Args[0], out var card) || card.CurrentZone != Zone.Graveyard) return true;
        if (CardTypeHelper.IsLand(card.Definition)) return true;

        state.GetPlayer(continuation.ControllerId).SpellsCastThisTurn++;
        state.MoveCardZone(card.InstanceId, Zone.Stack);
        events.Add(new ZoneChangedEvent(card.InstanceId, Zone.Graveyard, Zone.Stack));
        var item = new StackItem
        {
            StackItemId = state.AllocateStackItemId(),
            SourceInstanceId = card.InstanceId,
            ControllerId = continuation.ControllerId,
            IsSpell = true,
            CastFromZone = Zone.Graveyard
        };
        state.Stack.Add(item);
        events.Add(new SpellPutOnStackEvent(item.StackItemId, card.InstanceId, continuation.ControllerId, [], Zone.Graveyard, NoManaSpent: true));
        return true;
    }

    public static void HandleDynamicPhaseEvents(GameState state, GameEvent ev, List<GameEvent> events)
    {
        if (ev is PhaseChangedEvent { Step: TurnStep.Upkeep })
            AminatouSpellRegistry.QueuePactOfNegationUpkeep(state, state.Players[state.ActivePlayerIndex], events);

        if (ev is not PhaseChangedEvent { Step: TurnStep.EndStep }) return;
        foreach (var player in state.Players)
        {
            foreach (var cardId in player.NezahalReturnTappedCardIds.ToArray())
            {
                player.NezahalReturnTappedCardIds.Remove(cardId);
                if (!state.Cards.TryGetValue(cardId, out var c) || c.CurrentZone != Zone.Exile) continue;
                state.MoveCardZone(cardId, Zone.Battlefield);
                c.ControllerId = c.OwnerId;
                c.IsTapped = true;
                PermanentLifecycleHelper.InitializeEntersBattlefieldCounters(c, 0, state);
                events.Add(new ZoneChangedEvent(cardId, Zone.Exile, Zone.Battlefield));
                events.Add(new PermanentEnteredBattlefieldEvent(cardId, CardFaceHelper.GetName(c), c.ControllerId, true));
            }
        }

        var toSac = state.Battlefield.Where(id => state.GetCard(id).SacrificeAtNextEndStep).ToArray();
        if (toSac.Length > 0) PermanentLifecycleHelper.SacrificePermanents(state, toSac, events);
    }

    public static void ResolveManifestDreadTrigger(GameState state, StackItem item, List<GameEvent> events)
    {
        var lib = state.GetPlayer(item.ControllerId).Library;
        if (lib.Count == 0) return;
        var take = Math.Min(2, lib.Count);
        var topIds = Enumerable.Range(1, take).Select(offset => lib[^offset]).ToArray();
        CardChoiceManager.Queue(
            state, item.ControllerId, "Abhorrent Oculus",
            "Manifest dread: elige 1 carta para poner boca abajo como criatura 2/2 (la otra va al cementerio)",
            Zone.Library, CardChoiceScope.Own,
            new CardChoiceFilter(IncludeCardIds: topIds, OnlyIncludedIds: true),
            CardChoiceOperation.SelectOnly, 1, 1, events,
            new CardChoiceContinuation(ManifestDreadKey, item.ControllerId, topIds));
    }

    public static void ResolveMalcolmCombatTrigger(GameState state, StackItem item, List<GameEvent> events)
    {
        if (state.Cards.TryGetValue(item.SourceInstanceId, out var malcolm) && malcolm.CurrentZone == Zone.Battlefield)
            PermanentLifecycleHelper.AddCounters(malcolm, item.ControllerId, CounterType.Chorus, 1, events);
        ResourceEffectHandlers.DrawCards(state, item.ControllerId, 1, 0, events);
        CardChoiceManager.Queue(
            state, item.ControllerId, "Malcolm, Alluring Scoundrel",
            "Descarta 1 carta de tu mano",
            Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(), CardChoiceOperation.Discard, 1, 1, events,
            new CardChoiceContinuation(MalcolmDiscardKey, item.ControllerId, [item.SourceInstanceId]));
    }

    public static void ResolveOverlordFloodpitsDraw(GameState state, StackItem item, List<GameEvent> events)
    {
        ResourceEffectHandlers.DrawCards(state, item.ControllerId, 2, 0, events);
        CardChoiceManager.Queue(
            state, item.ControllerId, "Overlord of the Floodpits",
            "Descarta 1 carta de tu mano",
            Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(), CardChoiceOperation.Discard, 1, 1, events);
    }

    public static void ResolveRaffineAttackTrigger(GameState state, StackItem item, List<GameEvent> events)
    {
        var attackingIds = state.Combat.AttackerToDefender.Keys
            .Concat(state.Combat.AttackerToPlaneswalker.Keys).Distinct().ToArray();
        if (attackingIds.Length == 0) return;
        TargetChoiceManager.Queue(
            state, item.ControllerId, item.SourceInstanceId, "Raffine, Scheming Seer",
            $"Elige una criatura atacante para hacer Connive {attackingIds.Length}",
            TargetKind.ControlledCreature, TargetChoiceEffectKind.RaffineConnive, attackingIds.Length,
            isOptional: false, events, cardFilter: id => attackingIds.Contains(id));
    }

    public static void AdvanceBahamutChapter(GameState state, StackItem item, bool isEtb, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(item.SourceInstanceId, out var bahamut) || bahamut.CurrentZone != Zone.Battlefield) return;
        PermanentLifecycleHelper.AddCounters(bahamut, item.ControllerId, CounterType.Lore, 1, events);
        var chapter = bahamut.Counters.GetValueOrDefault(CounterType.Lore);
        if (isEtb && chapter != 1) return;
        if (chapter is 1 or 2)
        {
            TargetChoiceManager.Queue(
                state, item.ControllerId, bahamut.InstanceId, "Summon: Bahamut",
                $"Capítulo {chapter}: elige hasta 1 permanente no tierra objetivo para destruir",
                TargetKind.NonlandPermanent, TargetChoiceEffectKind.BahamutDestroy, 0, isOptional: true, events);
            return;
        }
        if (chapter == 3) { ResourceEffectHandlers.DrawCards(state, item.ControllerId, 2, 0, events); return; }
        if (chapter >= 4)
        {
            var totalMv = state.Battlefield
                .Where(id => id != bahamut.InstanceId && state.GetCard(id).ControllerId == item.ControllerId)
                .Sum(id => (int)state.GetCard(id).Definition.ManaValue);
            if (totalMv > 0) TriggerHandlers.DamageEachOpponent(state, bahamut.InstanceId, item.ControllerId, totalMv, events);
            PermanentLifecycleHelper.SacrificePermanent(state, bahamut.InstanceId, events);
        }
    }

    public static void ResolveMobilizeTwo(GameState state, StackItem item, List<GameEvent> events)
    {
        var hasDef = state.Combat.AttackerToDefender.TryGetValue(item.SourceInstanceId, out var defPlayerId);
        var hasPw = state.Combat.AttackerToPlaneswalker.TryGetValue(item.SourceInstanceId, out var defPwId);
        var beforeCount = state.Battlefield.Count;
        ResourceEffectHandlers.CreateTokens(
            state, item.ControllerId, 2, "Warrior", 1, 1, events, "Creature Token — Warrior", colors: ["R"]);
        for (var idx = beforeCount; idx < state.Battlefield.Count; idx++)
        {
            var token = state.GetCard(state.Battlefield[idx]);
            token.IsTapped = true;
            token.SacrificeAtNextEndStep = true;
            if (hasDef) state.Combat.AttackerToDefender[token.InstanceId] = defPlayerId;
            else if (hasPw) state.Combat.AttackerToPlaneswalker[token.InstanceId] = defPwId;
        }
    }

    private static void ResolveManifestDread(CardChoiceContinuationContext ctx)
    {
        if (ctx.ChosenCardIds.Count == 0) return;
        var manifestId = ctx.ChosenCardIds[0];
        var manifestCard = ctx.State.GetCard(manifestId);
        ctx.State.MoveCardZone(manifestId, Zone.Battlefield);
        manifestCard.ControllerId = ctx.ControllerId;
        manifestCard.IsFaceDownManifest = true;
        manifestCard.CopiedDefinition = ManifestedCreatureDef;
        manifestCard.HasSummoningSickness = true;
        ctx.Events.Add(new ZoneChangedEvent(manifestId, Zone.Library, Zone.Battlefield));
        ctx.Events.Add(new PermanentEnteredBattlefieldEvent(manifestId, manifestCard.Definition.Name, ctx.ControllerId, false));

        foreach (var otherId in ctx.Args.Where(id => id != manifestId))
        {
            if (ctx.State.Cards.TryGetValue(otherId, out var other) && other.CurrentZone == Zone.Library)
            {
                ctx.State.MoveCardZone(otherId, Zone.Graveyard);
                ctx.Events.Add(new ZoneChangedEvent(otherId, Zone.Library, Zone.Graveyard));
            }
        }
    }

    private static void ResolveMalcolmDiscard(CardChoiceContinuationContext ctx)
    {
        if (ctx.ChosenCardIds.Count == 0 || ctx.Args.Count == 0) return;
        if (!ctx.State.Cards.TryGetValue(ctx.Args[0], out var malcolm)) return;
        if (malcolm.Counters.GetValueOrDefault(CounterType.Chorus) < 4) return;
        var discarded = ctx.State.GetCard(ctx.ChosenCardIds[0]);
        if (discarded.CurrentZone != Zone.Graveyard || CardTypeHelper.IsLand(discarded.Definition)) return;
        OptionChoiceManager.Queue(
            ctx.State, ctx.ControllerId, "Malcolm, Alluring Scoundrel",
            $"¿Lanzar {discarded.Definition.Name} sin pagar su coste de maná?",
            [$"Lanzar {discarded.Definition.Name} gratis", "Dejar en el cementerio"],
            new OptionChoiceContinuation(MalcolmFreeCastOptionKey, ctx.ControllerId, [discarded.InstanceId]),
            ctx.Events);
    }
}
