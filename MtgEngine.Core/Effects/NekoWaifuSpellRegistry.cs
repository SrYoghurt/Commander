using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: Hechizos, elecciones interactivas y lanzamientos gratuitos/desde cementerio para neko waifu.txt
/// (Censor, Mana Leak, Disallow, Into the Story, White Auracite, Torrential Gearhulk, Emet-Selch, Fandaniel, The Great Synthesis).
/// </summary>
internal static class NekoWaifuSpellRegistry
{
    public const string CounterUnlessPayKey = "neko_counter_unless_pay";
    public const string CuriosityDrawKey = "neko_curiosity_draw";
    public const string WhiteAuraciteExileKey = "neko_white_auracite_exile";
    public const string TorrentialGearhulkCastKey = "neko_torrential_gearhulk_cast";
    public const string EmetSelchCastKey = "neko_emet_selch_cast";
    public const string FandanielSacOrLoseKey = "neko_fandaniel_sac_or_lose";
    public const string GreatSynthesisFreeCastKey = "neko_great_synthesis_free_cast";
    public const string PartnerShuffleKey = "neko_partner_shuffle";

    public static void Register(Dictionary<string, SpellEffectDefinition> map)
    {
        map["Censor"] = new SpellEffectDefinition(
            TargetKind.SpellOnStack, "Elige hechizo objetivo en la pila",
            (s, i, e) => QueueCounterUnlessPays(s, i, 1, "Censor", e));

        map["Mana Leak"] = new SpellEffectDefinition(
            TargetKind.SpellOnStack, "Elige hechizo objetivo en la pila",
            (s, i, e) => QueueCounterUnlessPays(s, i, 3, "Mana Leak", e));

        map["Disallow"] = new SpellEffectDefinition(
            TargetKind.StackItem, "Elige hechizo o habilidad activada/disparada objetivo en la pila",
            ResolveDisallow);

        map["Into the Story"] = new SpellEffectDefinition(
            TargetKind.None, string.Empty,
            (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 4, 0, e));
    }

    public static bool TryResolveOption(
        GameState state, OptionChoiceContinuation cont, int selectedIndex, List<GameEvent> events)
    {
        if (cont.Key == CounterUnlessPayKey && cont.Args.Count >= 3)
        {
            var stackItemId = cont.Args[0];
            var genericCost = cont.Args[1];
            var counterControllerId = cont.Args[2];
            var targetItem = state.Stack.FirstOrDefault(x => x.StackItemId == stackItemId);
            if (targetItem is null) return true;
            var owner = state.GetPlayer(targetItem.ControllerId);
            if (selectedIndex == 0 && ManaPaymentSolver.TryPay(owner.ManaPool, new ManaCost { Generic = genericCost }))
                return true;
            CounterStackSpellDirect(state, targetItem, counterControllerId, events);
            return true;
        }

        if (cont.Key == CuriosityDrawKey)
        {
            if (selectedIndex == 0) ResourceEffectHandlers.DrawCards(state, cont.ControllerId, 1, 0, events);
            return true;
        }

        return false;
    }

    public static bool TryRunCardChoiceContinuation(CardChoiceContinuationContext context)
    {
        var (state, cont, selectedIds, events) = (context.State, context.Continuation, context.ChosenCardIds, context.Events);
        switch (cont.Key)
        {
            case WhiteAuraciteExileKey when cont.Args.Count > 0:
                if (selectedIds.Count > 0 && state.Cards.TryGetValue(selectedIds[0], out var exiled) && exiled.CurrentZone == Zone.Exile)
                    exiled.AttachedToId = cont.Args[0];
                return true;

            case PartnerShuffleKey:
                ResourceEffectHandlers.ShuffleList(state.GetPlayer(cont.ControllerId).Library);
                return true;

            case FandanielSacOrLoseKey when cont.Args.Count >= 2:
                if (selectedIds.Count == 0 && cont.Args[1] > 0)
                    ResourceEffectHandlers.AdjustLife(state.GetPlayer(cont.Args[0]), -cont.Args[1], events);
                return true;

            case TorrentialGearhulkCastKey:
                if (selectedIds.Count > 0)
                    BeginCastFromZone(state, cont.ControllerId, selectedIds[0], mode: 1, "Torrential Gearhulk", events);
                return true;

            case EmetSelchCastKey:
                if (selectedIds.Count > 0)
                    BeginCastFromZone(state, cont.ControllerId, selectedIds[0], mode: 2, "Emet-Selch of the Third Seat", events);
                return true;

            case GreatSynthesisFreeCastKey:
                foreach (var cardId in selectedIds)
                    BeginCastFromZone(state, cont.ControllerId, cardId, mode: 0, "The Great Synthesis", events);
                if (cont.Args.Count > 0 && state.Cards.TryGetValue(cont.Args[0], out var saga) && saga.CurrentZone == Zone.Battlefield)
                    ReturnGreatSynthesisFrontFace(state, saga, events);
                return true;

            default:
                return false;
        }
    }

    public static bool TryApplyTargetChoice(
        GameState state, PendingTargetChoice choice, int targetId, bool _, List<GameEvent> events)
    {
        if (choice.EffectKind != TargetChoiceEffectKind.NekoWaifuCastSpell) return false;
        if (!state.Cards.TryGetValue(choice.SourceInstanceId, out var card)) return true;
        PutSpellOnStackSpecial(state, choice.PlayerId, card, choice.Amount, [targetId], events);
        return true;
    }

    private static void BeginCastFromZone(
        GameState state, int controllerId, int cardId, int mode, string sourceName, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(cardId, out var card)) return;
        var expectedZone = mode == 0 ? Zone.Hand : Zone.Graveyard;
        if (card.CurrentZone != expectedZone) return;

        var spellDef = SpellEffectRegistry.GetDefinition(card.Definition.Name);
        var targetKind = spellDef?.TargetKind ?? (AuraRules.IsAura(card.Definition) ? AuraRules.GetEnchantTargetKind(card.Definition) : TargetKind.None);
        if (targetKind != TargetKind.None)
        {
            TargetChoiceManager.Queue(
                state, controllerId, card.InstanceId, sourceName,
                $"Elige objetivo para lanzar {card.Definition.Name}",
                targetKind, TargetChoiceEffectKind.NekoWaifuCastSpell, mode, isOptional: true, events);
            return;
        }

        PutSpellOnStackSpecial(state, controllerId, card, mode, [], events);
    }

    private static void PutSpellOnStackSpecial(
        GameState state, int controllerId, CardInstance card, int mode, IReadOnlyList<int> targetIds, List<GameEvent> events)
    {
        var fromZone = mode == 0 ? Zone.Hand : Zone.Graveyard;
        if (card.CurrentZone != fromZone) return;
        var player = state.GetPlayer(controllerId);
        var noManaSpent = mode != 2;
        if (mode == 2)
        {
            var cost = ManaCostParser.Parse(card.Definition.ManaCost);
            var (tax, reduction) = SpellCostCalculator.GetModifiers(state, player, card, Zone.Graveyard);
            if (!ManaPaymentSolver.TryPay(player.ManaPool, cost, tax, 0, reduction)) return;
            noManaSpent = false;
        }

        player.SpellsCastThisTurn++;
        if (CardTypeHelper.IsInstantOrSorcery(card.Definition))
        {
            player.InstantSorceryCastThisTurn++;
            player.MaxInstantSorceryManaValueThisTurn = Math.Max(player.MaxInstantSorceryManaValueThisTurn, (int)card.Definition.ManaValue);
        }
        if (!CardTypeHelper.IsCreature(card.Definition)) player.NoncreatureSpellsCastThisTurn++;
        if (CardTypeHelper.HasColor(card.Definition, "U") || CardTypeHelper.HasColor(card.Definition, "B"))
            player.CastBlueOrBlackSpellThisTurn = true;

        state.MoveCardZone(card.InstanceId, Zone.Stack);
        events.Add(new ZoneChangedEvent(card.InstanceId, fromZone, Zone.Stack));

        var stackItem = new StackItem
        {
            StackItemId = state.AllocateStackItemId(),
            SourceInstanceId = card.InstanceId,
            ControllerId = controllerId,
            IsSpell = true,
            CastOption = mode == 0 ? CastOptionKind.Normal : CastOptionKind.Flashback,
            TargetIds = [.. targetIds],
            CastFromZone = fromZone
        };
        state.Stack.Add(stackItem);
        events.Add(new SpellPutOnStackEvent(stackItem.StackItemId, card.InstanceId, controllerId, stackItem.TargetIds, fromZone, noManaSpent));
        StackManipulationRules.ConsumePendingSpellCopies(state, stackItem, events);
    }

    private static void ReturnGreatSynthesisFrontFace(GameState state, CardInstance saga, List<GameEvent> events)
    {
        state.MoveCardZone(saga.InstanceId, Zone.Exile);
        events.Add(new ZoneChangedEvent(saga.InstanceId, Zone.Battlefield, Zone.Exile));
        state.MoveCardZone(saga.InstanceId, Zone.Battlefield);
        saga.ControllerId = saga.OwnerId;
        saga.IsTransformed = false;
        saga.Counters.Remove(CounterType.Lore);
        saga.HasSummoningSickness = true;
        events.Add(new ZoneChangedEvent(saga.InstanceId, Zone.Exile, Zone.Battlefield));
        events.Add(new PermanentEnteredBattlefieldEvent(saga.InstanceId, CardFaceHelper.GetName(saga), saga.ControllerId, false));
    }

    private static void QueueCounterUnlessPays(
        GameState state, StackItem counterItem, int genericCost, string sourceName, List<GameEvent> events)
    {
        if (counterItem.TargetIds.Count == 0) return;
        var targetItem = state.Stack.FirstOrDefault(x => x.StackItemId == counterItem.TargetIds[0] && x.IsSpell);
        if (targetItem is null) return;
        var spellOwner = state.GetPlayer(targetItem.ControllerId);
        if (!ManaPaymentSolver.CanPay(spellOwner.ManaPool, new ManaCost { Generic = genericCost }))
        {
            CounterStackSpellDirect(state, targetItem, counterItem.ControllerId, events);
            return;
        }

        OptionChoiceManager.Queue(
            state, targetItem.ControllerId, sourceName,
            $"¿Pagar {{{genericCost}}} para evitar que tu hechizo sea contrarrestado?",
            [$"Pagar {{{genericCost}}}", "No pagar (hechizo contrarrestado)"],
            new OptionChoiceContinuation(CounterUnlessPayKey, targetItem.ControllerId, [targetItem.StackItemId, genericCost, counterItem.ControllerId]),
            events);
    }

    private static void ResolveDisallow(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0) return;
        var target = state.Stack.FirstOrDefault(x => x.StackItemId == item.TargetIds[0]);
        if (target is null) return;
        if (target.IsSpell) { CounterStackSpellDirect(state, target, item.ControllerId, events); return; }
        state.Stack.Remove(target);
        events.Add(new SpellCounteredEvent(target.StackItemId, item.ControllerId));
    }

    private static void CounterStackSpellDirect(
        GameState state, StackItem targetItem, int counterControllerId, List<GameEvent> events)
    {
        var spellCard = state.GetCard(targetItem.SourceInstanceId);
        if (spellCard.Definition.OracleText.Contains("can't be countered", StringComparison.OrdinalIgnoreCase)
            || state.GetPlayer(targetItem.ControllerId).SpellsCannotBeCounteredThisTurn) return;

        state.Stack.Remove(targetItem);
        if (!targetItem.IsCopy)
        {
            var dest = targetItem.GetZoneWhenLeavingStack(Zone.Graveyard);
            state.MoveCardZone(spellCard.InstanceId, dest);
            events.Add(new ZoneChangedEvent(spellCard.InstanceId, Zone.Stack, dest));
        }
        events.Add(new SpellCounteredEvent(targetItem.StackItemId, counterControllerId));
    }
}
