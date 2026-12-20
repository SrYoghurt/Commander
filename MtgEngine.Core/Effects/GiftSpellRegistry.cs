using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Registro declarativo de los 6 instantáneos y conjuros con Gift (CR 702.174).
/// </summary>
internal static class GiftSpellRegistry
{
    public static void Register(Dictionary<string, SpellEffectDefinition> map)
    {
        map["Bilbo's Gambit"] = new(
            TargetKind.SpellOnStack, "Elige hechizo en la pila",
            ResolveBilbosGambit);

        map["Peerless Recycling"] = new(
            TargetKind.CardInGraveyard, "Elige carta de permanente en tu cementerio",
            ResolvePeerlessRecycling,
            ExtraTargetCheck: RequireOwnPermanentInGraveyard,
            GiftTargetSlots:
            [
                new(TargetKind.CardInGraveyard, "Elige 1.ª carta de permanente en tu cementerio", RequireOwnPermanentInGraveyard),
                new(TargetKind.CardInGraveyard, "Elige 2.ª carta de permanente en tu cementerio", RequireOwnPermanentInGraveyard)
            ]);

        map["Perch Protection"] = new(
            TargetKind.None, string.Empty,
            ResolvePerchProtection,
            ExileOnResolve: true);

        map["Sazacap's Brew"] = new(
            TargetKind.Player, "Elige jugador objetivo que robará 2 cartas",
            ResolveSazacapsBrew,
            AdditionalCost: SpellAdditionalCostKind.DiscardCard,
            ExtraCastCheck: SpellCastRules.RequireOtherCardInHand,
            GiftTargetSlots:
            [
                new(TargetKind.Player, "Elige jugador objetivo que robará 2 cartas"),
                new(TargetKind.ControlledCreature, "Elige criatura controlada que ganará +2/+0")
            ]);

        map["Starfall Invocation"] = new(
            TargetKind.None, string.Empty,
            ResolveStarfallInvocation);

        map["Wear Down"] = new(
            TargetKind.ArtifactOrEnchantment, "Elige artefacto o encantamiento objetivo",
            ResolveWearDown,
            GiftTargetSlots:
            [
                new(TargetKind.ArtifactOrEnchantment, "Elige 1.er artefacto o encantamiento objetivo"),
                new(TargetKind.ArtifactOrEnchantment, "Elige 2.º artefacto o encantamiento objetivo")
            ]);

        map["Into the Flood Maw"] = new(
            TargetKind.Creature, "Elige criatura objetivo que controle un oponente",
            ResolveIntoTheFloodMaw,
            ExtraTargetCheck: SpellCastRules.RequireOpponentControl,
            GiftTargetSlots:
            [
                new(TargetKind.NonlandPermanent, "Elige permanente no tierra objetivo que controle un oponente",
                    SpellCastRules.RequireOpponentControl)
            ]);
    }

    private static string? RequireOwnPermanentInGraveyard(GameState state, int casterId, int cardId) =>
        state.Cards.TryGetValue(cardId, out var c)
        && c.CurrentZone == Zone.Graveyard
        && c.OwnerId == casterId
        && !CardTypeHelper.IsInstantOrSorcery(c.Definition)
            ? null
            : "Debes elegir una carta de permanente de tu propio cementerio.";

    private static void ResolveBilbosGambit(GameState state, StackItem item, List<GameEvent> events)
    {
        var gifted = GiftRules.TryDeliverPromisedGift(state, item, GiftKind.Treasure, events);
        if (item.TargetIds.Count > 0)
        {
            var spell = state.Stack.FirstOrDefault(s => s.StackItemId == item.TargetIds[0]);
            if (spell is not null)
            {
                state.Stack.Remove(spell);
                if (!spell.IsCopy)
                {
                    var destination = spell.GetZoneWhenLeavingStack(Zone.Hand);
                    state.MoveCardZone(spell.SourceInstanceId, destination);
                    events.Add(new ZoneChangedEvent(spell.SourceInstanceId, Zone.Stack, destination));
                }
            }
        }

        if (gifted) state.SpellsCantBeCastThisTurn = true;
    }

    private static void ResolvePeerlessRecycling(GameState state, StackItem item, List<GameEvent> events)
    {
        GiftRules.TryDeliverPromisedGift(state, item, GiftKind.Card, events);
        foreach (var cardId in item.TargetIds.Distinct())
        {
            if (RequireOwnPermanentInGraveyard(state, item.ControllerId, cardId) is not null) continue;
            state.MoveCardZone(cardId, Zone.Hand);
            events.Add(new ZoneChangedEvent(cardId, Zone.Graveyard, Zone.Hand));
        }
    }

    private static void ResolvePerchProtection(GameState state, StackItem item, List<GameEvent> events)
    {
        var gifted = GiftRules.TryDeliverPromisedGift(state, item, GiftKind.ExtraTurn, events);
        for (var i = 0; i < 4; i++)
            ResourceEffectHandlers.CreateToken(state, item.ControllerId, "Bird", 2, 2, events,
                "Creature Token — Bird", ["Flying"], colors: ["W"]);

        if (!gifted) return;
        var player = state.GetPlayer(item.ControllerId);
        player.LifeTotalCantChangeUntilNextTurn = true;
        player.HasProtectionFromEverythingUntilNextTurn = true;
    }

    private static void ResolveSazacapsBrew(GameState state, StackItem item, List<GameEvent> events)
    {
        var gifted = GiftRules.TryDeliverPromisedGift(state, item, GiftKind.TappedFish, events);
        if (item.TargetIds.Count > 0 && state.Players.Any(p => p.PlayerId == item.TargetIds[0] && !p.HasLost))
            ResourceEffectHandlers.DrawCards(state, item.TargetIds[0], 2, 0, events);

        if (gifted && item.TargetIds.Count > 1
            && state.Cards.TryGetValue(item.TargetIds[1], out var creature)
            && creature.CurrentZone == Zone.Battlefield)
        {
            creature.UntilEndOfTurnPowerBonus += 2;
        }
    }

    private static void ResolveStarfallInvocation(GameState state, StackItem item, List<GameEvent> events)
    {
        var gifted = GiftRules.TryDeliverPromisedGift(state, item, GiftKind.Card, events);
        var ownGraveyardBefore = state.GetPlayer(item.ControllerId).Graveyard.ToHashSet();

        InteractionEffectHandlers.DestroyAllMatching(state, c => CardCharacteristicEvaluator.IsCreature(state, c), events);
        if (!gifted) return;

        var newlyDiedOwnCreatures = state.GetPlayer(item.ControllerId).Graveyard
            .Where(id => !ownGraveyardBefore.Contains(id) && CardTypeHelper.IsCreature(state.GetCard(id).Definition))
            .ToArray();
        if (newlyDiedOwnCreatures.Length == 0) return;

        CardChoiceManager.Queue(
            state, item.ControllerId, "Starfall Invocation",
            "Puedes devolver al campo una carta de criatura que murió de esta forma",
            Zone.Graveyard, CardChoiceScope.Own,
            new CardChoiceFilter(IncludeCardIds: newlyDiedOwnCreatures, OnlyIncludedIds: true),
            CardChoiceOperation.ReturnToBattlefield, 0, 1, events);
    }

    private static void ResolveWearDown(GameState state, StackItem item, List<GameEvent> events)
    {
        GiftRules.TryDeliverPromisedGift(state, item, GiftKind.Card, events);
        foreach (var tid in item.TargetIds.Distinct())
        {
            if (SpellTargetValidator.IsTargetStillLegal(state, item.ControllerId, TargetKind.ArtifactOrEnchantment, tid))
                InteractionEffectHandlers.DestroyTarget(state, item with { TargetIds = [tid] }, false, false, 0, events);
        }
    }

    private static void ResolveIntoTheFloodMaw(GameState state, StackItem item, List<GameEvent> events)
    {
        var gifted = GiftRules.TryDeliverPromisedGift(state, item, GiftKind.TappedFish, events);
        if (item.TargetIds.Count == 0) return;
        var kind = gifted ? TargetKind.NonlandPermanent : TargetKind.Creature;
        var tid = item.TargetIds[0];
        if (!SpellTargetValidator.IsTargetStillLegal(state, item.ControllerId, kind, tid)
            || SpellCastRules.RequireOpponentControl(state, item.ControllerId, tid) is not null) return;
        DeckSpellHandlers.BounceTarget(state, item, 0, events);
    }
}
