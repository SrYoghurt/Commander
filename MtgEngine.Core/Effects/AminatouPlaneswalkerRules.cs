using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

internal static class AminatouPlaneswalkerRules
{
    public static void ResolvePlusOne(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        var source = state.GetCard(item.SourceInstanceId);
        ResourceEffectHandlers.DrawCards(state, item.ControllerId, 1, 0, events);
        if (state.GetPlayer(item.ControllerId).Hand.Count == 0) return;

        CardChoiceManager.Queue(state, item.ControllerId, source.Definition.Name,
            "Elige una carta de tu mano para ponerla en la parte superior de tu biblioteca",
            Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(), CardChoiceOperation.PutOnTopOfLibrary,
            1, 1, events);
    }

    public static void ResolveMinusOne(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var permanent)
            || permanent.CurrentZone != Zone.Battlefield || permanent.OwnerId != item.ControllerId)
            return;

        var permanentId = permanent.InstanceId;
        state.MoveCardZone(permanentId, Zone.Exile);
        events.Add(new ZoneChangedEvent(permanentId, Zone.Battlefield, Zone.Exile));
        if (permanent.IsToken) return;

        state.MoveCardZone(permanentId, Zone.Battlefield);
        permanent.ControllerId = item.ControllerId;
        permanent.HasSummoningSickness = CardFaceHelper.IsCreature(permanent)
            && !CardCharacteristicEvaluator.HasKeyword(state, permanent, "Haste");
        PermanentLifecycleHelper.InitializeEntersBattlefieldCounters(permanent, state: state);
        events.Add(new ZoneChangedEvent(permanentId, Zone.Exile, Zone.Battlefield));
        events.Add(new PermanentEnteredBattlefieldEvent(
            permanentId, CardFaceHelper.GetName(permanent), item.ControllerId, permanent.IsTapped));
    }

    public static void ResolveMinusSix(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        var source = state.GetCard(item.SourceInstanceId);
        OptionChoiceManager.Queue(state, item.ControllerId, source.Definition.Name,
            "Elige la dirección en la que se transferirá el control de los permanentes",
            ["Izquierda", "Derecha"],
            new OptionChoiceContinuation(OptionChoiceContinuations.AminatouControlShift,
                item.ControllerId, [item.SourceInstanceId]), events);
    }

    public static void ApplyDirectionalControlShift(
        GameState state, OptionChoiceContinuation continuation, int directionChoice, List<GameEvent> events)
    {
        if (directionChoice is < 0 or > 1 || continuation.Args.Count == 0) return;
        var activePlayers = state.Players.Where(player => !player.HasLost).Select(player => player.PlayerId).ToArray();
        if (activePlayers.Length < 2) return;

        var direction = directionChoice == 0 ? 1 : -1;
        var newControllerByCurrentController = new Dictionary<int, int>();
        for (var index = 0; index < activePlayers.Length; index++)
        {
            var newIndex = (index - direction + activePlayers.Length) % activePlayers.Length;
            newControllerByCurrentController[activePlayers[index]] = activePlayers[newIndex];
        }

        var sourceId = continuation.Args[0];
        foreach (var permanentId in state.Battlefield.ToArray())
        {
            var permanent = state.GetCard(permanentId);
            if (permanentId == sourceId
                || LayerEvaluator.Evaluate(state, permanent).Types.Any(type => type.Equals("Land", StringComparison.OrdinalIgnoreCase))
                || !newControllerByCurrentController.TryGetValue(permanent.ControllerId, out var newControllerId)
                || newControllerId == permanent.ControllerId)
                continue;

            var oldControllerId = permanent.ControllerId;
            permanent.ControllerId = newControllerId;
            events.Add(new PermanentControlChangedEvent(permanentId, oldControllerId, newControllerId));
        }
    }
}