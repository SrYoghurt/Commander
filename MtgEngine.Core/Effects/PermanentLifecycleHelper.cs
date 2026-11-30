using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Operaciones reutilizables sobre permanentes en mesa (sacrificio, anexado de equipo, contadores iniciales y cementerio).
/// </summary>
public static class PermanentLifecycleHelper
{
    public static void SacrificePermanent(GameState state, int permanentId, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(permanentId, out var card) || card.CurrentZone != Zone.Battlefield)
        {
            return;
        }

        var controllerId = card.ControllerId;
        var cardName = CardFaceHelper.GetName(card);
        var wasLand = CardFaceHelper.IsLand(card);

        state.MoveCardZone(permanentId, Zone.Graveyard);
        events.Add(new ZoneChangedEvent(permanentId, Zone.Battlefield, Zone.Graveyard));
        events.Add(new PermanentSacrificedEvent(permanentId, controllerId, cardName, wasLand));
    }

    public static void AttachEquipment(GameState state, int equipmentId, int targetCreatureId, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(equipmentId, out var equipment)
            || !state.Cards.TryGetValue(targetCreatureId, out var target)
            || equipment.CurrentZone != Zone.Battlefield
            || target.CurrentZone != Zone.Battlefield)
        {
            return;
        }

        if (equipment.AttachedToId is int prevId && state.Cards.TryGetValue(prevId, out var prevHost))
        {
            prevHost.Attachments.Remove(equipmentId);
        }

        equipment.AttachedToId = targetCreatureId;
        if (!target.Attachments.Contains(equipmentId))
        {
            target.Attachments.Add(equipmentId);
        }

        events.Add(new EquipmentAttachedEvent(equipmentId, targetCreatureId));
    }

    public static void InitializeEntersBattlefieldCounters(CardInstance card)
    {
        if (CardFaceHelper.IsPlaneswalker(card)
            && int.TryParse(CardFaceHelper.GetBaseLoyalty(card), out var loyalty)
            && loyalty > 0)
        {
            card.Counters[CounterType.Loyalty] = loyalty;
        }

        if (card.Definition.Name.Equals("Dark Depths", StringComparison.OrdinalIgnoreCase))
        {
            card.Counters[CounterType.Ice] = 10;
        }

        if (card.Definition.Name.Equals("Baloth Prime", StringComparison.OrdinalIgnoreCase))
        {
            card.IsTapped = true;
            card.Counters[CounterType.Stun] = 6;
        }
    }

    public static bool ReturnCardFromGraveyardToBattlefield(
        GameState state,
        int cardId,
        int controllerId,
        bool entersTapped,
        List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(cardId, out var card) || card.CurrentZone != Zone.Graveyard)
        {
            return false;
        }

        state.MoveCardZone(cardId, Zone.Battlefield);
        card.ControllerId = controllerId;
        var isLand = CardFaceHelper.IsLand(card);
        card.IsTapped = isLand && LandEntryRules.HasUntapOverrideOnBattlefield(state, controllerId) ? false : entersTapped;
        card.HasSummoningSickness = CardFaceHelper.IsCreature(card)
            && !CardCharacteristicEvaluator.HasKeyword(state, card, "Haste");
        InitializeEntersBattlefieldCounters(card);

        events.Add(new ZoneChangedEvent(cardId, Zone.Graveyard, Zone.Battlefield));
        events.Add(new PermanentEnteredBattlefieldEvent(cardId, CardFaceHelper.GetName(card), controllerId, card.IsTapped));
        return true;
    }

    public static void ExileAndReturnTransformed(GameState state, CardInstance card, List<GameEvent> events)
    {
        if (card.CurrentZone != Zone.Battlefield || card.Definition.BackFace is null) return;
        var controllerId = card.ControllerId;
        state.MoveCardZone(card.InstanceId, Zone.Exile);
        events.Add(new ZoneChangedEvent(card.InstanceId, Zone.Battlefield, Zone.Exile));
        state.MoveCardZone(card.InstanceId, Zone.Battlefield);
        card.ControllerId = controllerId;
        card.IsTransformed = true;
        card.HasSummoningSickness = CardFaceHelper.IsCreature(card) && !CardCharacteristicEvaluator.HasKeyword(state, card, "Haste");
        InitializeEntersBattlefieldCounters(card);
        events.Add(new ZoneChangedEvent(card.InstanceId, Zone.Exile, Zone.Battlefield));
        events.Add(new PermanentEnteredBattlefieldEvent(card.InstanceId, CardFaceHelper.GetName(card), controllerId, false));
        events.Add(new PermanentTransformedEvent(card.InstanceId, CardFaceHelper.GetName(card)));
    }

    public static int MillCards(GameState state, int playerId, int count, List<GameEvent> events)
    {
        var player = state.GetPlayer(playerId);
        var milled = 0;
        for (var i = 0; i < count; i++)
        {
            if (player.Library.Count == 0)
            {
                break;
            }

            var topId = player.Library[^1];
            state.MoveCardZone(topId, Zone.Graveyard);
            events.Add(new ZoneChangedEvent(topId, Zone.Library, Zone.Graveyard));
            milled++;
        }

        return milled;
    }
}
