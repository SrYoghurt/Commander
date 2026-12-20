using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Operaciones reutilizables sobre permanentes en mesa (sacrificio, anexado de equipo, contadores iniciales y cementerio).
/// </summary>
public static class PermanentLifecycleHelper
{
    public static IReadOnlyList<int> ExileTopPlayable(
        GameState state, int controllerId, int count, ExilePlayExpiry expiry, List<GameEvent> events,
        Func<CardInstance, bool>? permissionFilter = null, bool freeCast = false, int? linkedSourceId = null)
    {
        var player = state.GetPlayer(controllerId);
        var exiledIds = new List<int>();
        for (var i = 0; i < count && player.Library.Count > 0; i++)
        {
            var topId = player.Library[^1];
            var card = state.GetCard(topId);
            state.MoveCardZone(topId, Zone.Exile);
            if (permissionFilter?.Invoke(card) != false)
                card.ExilePlayPermission = new PlayFromExilePermission(
                    controllerId, expiry, state.TurnNumber, FreeCast: freeCast, LinkedSourceId: linkedSourceId);
            events.Add(new ZoneChangedEvent(topId, Zone.Library, Zone.Exile));
            exiledIds.Add(topId);
        }
        return exiledIds;
    }

    public static void AddCounters(CardInstance card, int controllerId, CounterType type, int amount, List<GameEvent> events)
    {
        if (amount <= 0) return;
        card.Counters[type] = card.Counters.GetValueOrDefault(type, 0) + amount;
        events.Add(new CountersAddedEvent(card.InstanceId, controllerId, type, amount));
    }

    public static void SacrificePermanent(GameState state, int permanentId, List<GameEvent> events)
    {
        SacrificePermanents(state, [permanentId], events);
    }

    public static void SacrificePermanents(GameState state, IReadOnlyList<int> permanentIds, List<GameEvent> events)
    {
        var batchId = state.AllocateSacrificeBatchId();
        foreach (var permanentId in permanentIds)
        {
            if (!state.Cards.TryGetValue(permanentId, out var card) || card.CurrentZone != Zone.Battlefield) continue;

            var controllerId = card.ControllerId;
            var cardName = CardFaceHelper.GetName(card);
            var wasLand = CardFaceHelper.IsLand(card);
            var wasFood = CardCharacteristicEvaluator.GetEffectiveSubtypes(state, card)
                .Any(subtype => subtype.Equals("Food", StringComparison.OrdinalIgnoreCase));

            state.MoveCardZone(permanentId, Zone.Graveyard);
            events.Add(new ZoneChangedEvent(permanentId, Zone.Battlefield, Zone.Graveyard));
            events.Add(new PermanentSacrificedEvent(permanentId, controllerId, cardName, wasLand, wasFood, batchId));
        }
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

    public static void InitializeEntersBattlefieldCounters(CardInstance card, int xValue = 0, GameState? state = null)
    {
        if (CardFaceHelper.IsPlaneswalker(card)
            && int.TryParse(CardFaceHelper.GetBaseLoyalty(card), out var loyalty)
            && loyalty > 0)
        {
            var oathBonus = state is null ? 0 : state.Battlefield.Count(id =>
            {
                var p = state.GetCard(id);
                return p.ControllerId == card.ControllerId
                    && CardFaceHelper.GetName(p).Equals("Oath of Gideon", StringComparison.OrdinalIgnoreCase);
            });
            card.Counters[CounterType.Loyalty] = loyalty + oathBonus;
        }

        if (state is not null && ShouldEnterTappedByStaticRules(state, card))
            card.IsTapped = true;

        if (SplitAndSpecialMechanicsRules.EntersPrepared(card.Definition))
        {
            card.IsPrepared = true;
        }

        card.EnteredXValue = xValue;
        var name = card.Definition.Name;
        if (name.Equals("Dark Depths", StringComparison.OrdinalIgnoreCase))
            card.Counters[CounterType.Ice] = 10;
        else if (name.Equals("Astral Cornucopia", StringComparison.OrdinalIgnoreCase) && xValue > 0)
            card.Counters[CounterType.Charge] = xValue;
        else if (name.Equals("Baloth Prime", StringComparison.OrdinalIgnoreCase))
        {
            card.IsTapped = true;
            card.Counters[CounterType.Stun] = 6;
        }
        else if (name.Equals("Fated Firepower", StringComparison.OrdinalIgnoreCase) && xValue > 0)
        {
            card.Counters[CounterType.Fire] = xValue;
        }
        else if (name.Equals("Collective Inferno", StringComparison.OrdinalIgnoreCase)
            && string.IsNullOrWhiteSpace(card.ChosenCreatureType) && state is not null)
        {
            card.ChosenCreatureType = PickDefaultChosenCreatureType(state, card.ControllerId);
        }

        WishclawTalismanRules.InitializeCounters(card);
    }

    public static bool ShouldEnterTappedByStaticRules(GameState state, CardInstance card)
    {
        if (CardFaceHelper.GetName(card).Equals("Worn Powerstone", StringComparison.OrdinalIgnoreCase)
            || card.Definition.OracleText.Contains("This artifact enters tapped.", StringComparison.OrdinalIgnoreCase))
            return true;

        var isCreature = CardFaceHelper.IsCreature(card);
        var isArtifact = CardFaceHelper.HasType(card, "Artifact");
        if (!isCreature && !isArtifact) return false;

        foreach (var id in state.Battlefield)
        {
            var perm = state.GetCard(id);
            if (perm.ControllerId == card.ControllerId || perm.InstanceId == card.InstanceId) continue;
            var name = CardFaceHelper.GetName(perm);
            if (isCreature && name.Equals("Authority of the Consuls", StringComparison.OrdinalIgnoreCase)) return true;
            if ((isCreature || isArtifact) && name.Equals("Blind Obedience", StringComparison.OrdinalIgnoreCase)) return true;
        }

        return false;
    }

    private static string PickDefaultChosenCreatureType(GameState state, int controllerId)
    {
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var id in state.Battlefield)
        {
            var perm = state.GetCard(id);
            if (perm.ControllerId != controllerId || !CardCharacteristicEvaluator.IsCreature(state, perm)) continue;
            foreach (var sub in CardCharacteristicEvaluator.GetEffectiveSubtypes(state, perm))
                counts[sub] = counts.GetValueOrDefault(sub) + 1;
        }

        if (counts.Count > 0) return counts.OrderByDescending(kvp => kvp.Value).First().Key;

        var player = state.GetPlayer(controllerId);
        foreach (var cmdId in player.CommanderIds)
        {
            if (state.Cards.TryGetValue(cmdId, out var cmd) && cmd.Definition.Subtypes.Count > 0)
                return cmd.Definition.Subtypes[0];
        }

        return "Wizard";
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
        InitializeEntersBattlefieldCounters(card, state: state);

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
        InitializeEntersBattlefieldCounters(card, state: state);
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
