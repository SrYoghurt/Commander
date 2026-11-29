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
        var cardName = card.Definition.Name;
        var wasLand = CardTypeHelper.IsLand(card.Definition);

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
        if (CardTypeHelper.HasType(card.Definition, "Planeswalker")
            && int.TryParse(card.Definition.BaseLoyalty, out var loyalty)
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
        card.IsTapped = entersTapped;
        card.HasSummoningSickness = CardTypeHelper.IsCreature(card.Definition)
            && !CardCharacteristicEvaluator.HasKeyword(state, card, "Haste");
        InitializeEntersBattlefieldCounters(card);

        events.Add(new ZoneChangedEvent(cardId, Zone.Graveyard, Zone.Battlefield));
        events.Add(new PermanentEnteredBattlefieldEvent(cardId, card.Definition.Name, controllerId, card.IsTapped));
        return true;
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
