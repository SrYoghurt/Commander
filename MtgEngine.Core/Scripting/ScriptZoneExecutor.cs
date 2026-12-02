using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Scripting;

/// <summary>
/// Ejecuta movimientos de zonas, copias, excavación y surveil para <see cref="ScriptStepExecutor"/>.
/// </summary>
internal static class ScriptZoneExecutor
{
    public static void ExecuteMoveAllMatching(GameState state, StackItem item, ScriptStep step, Zone destination, List<GameEvent> events)
    {
        foreach (var id in state.Battlefield.ToArray())
        {
            var card = state.GetCard(id);
            if (!ScriptPermanentExecutor.MatchesFilter(state, card, item.ControllerId, step.PermanentFilter)) continue;
            state.MoveCardZone(id, destination);
            events.Add(new ZoneChangedEvent(id, Zone.Battlefield, destination));
        }
    }

    public static void ExecuteBounceOrTuck(GameState state, StackItem item, ScriptStep step, bool toLibrary, List<GameEvent> events)
    {
        var target = ScriptPermanentExecutor.ResolveBattlefieldTarget(state, item, step);
        if (target is null) return;
        if (toLibrary) state.MoveCardToBottomOfLibrary(target.InstanceId);
        else state.MoveCardZone(target.InstanceId, Zone.Hand);
        events.Add(new ZoneChangedEvent(target.InstanceId, Zone.Battlefield, toLibrary ? Zone.Library : Zone.Hand));
    }

    public static void ExecuteBounceSpellOnStack(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0) return;
        var targetSpell = state.Stack.FirstOrDefault(s => s.StackItemId == item.TargetIds[0]);
        if (targetSpell is null || !targetSpell.IsSpell) return;
        state.Stack.Remove(targetSpell);
        state.MoveCardZone(targetSpell.SourceInstanceId, Zone.Hand);
        events.Add(new ZoneChangedEvent(targetSpell.SourceInstanceId, Zone.Stack, Zone.Hand));
    }

    public static void ExecuteExileFromGraveyard(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var card) || card.CurrentZone != Zone.Graveyard) return;
        state.MoveCardZone(card.InstanceId, Zone.Exile);
        events.Add(new ZoneChangedEvent(card.InstanceId, Zone.Graveyard, Zone.Exile));
    }

    public static void ExecuteExilePlayerGraveyard(GameState state, StackItem item, List<GameEvent> events)
    {
        var playerId = item.TargetIds.Count > 0 ? item.TargetIds[0] : item.ControllerId;
        var player = state.Players.FirstOrDefault(p => p.PlayerId == playerId && !p.HasLost);
        if (player is null) return;
        foreach (var cardId in player.Graveyard.ToArray())
        {
            state.MoveCardZone(cardId, Zone.Exile);
            events.Add(new ZoneChangedEvent(cardId, Zone.Graveyard, Zone.Exile));
        }
    }

    public static void ExecutePutLandFromHand(GameState state, StackItem item, bool entersTapped, List<GameEvent> events)
    {
        var player = state.GetPlayer(item.ControllerId);
        var landId = player.Hand.FirstOrDefault(id => CardTypeHelper.IsLand(state.GetCard(id).Definition));
        if (landId == 0) return;
        var land = state.GetCard(landId);
        state.MoveCardZone(landId, Zone.Battlefield);
        land.ControllerId = item.ControllerId;
        land.IsTapped = entersTapped;
        events.Add(new ZoneChangedEvent(landId, Zone.Hand, Zone.Battlefield));
        events.Add(new PermanentEnteredBattlefieldEvent(landId, land.Definition.Name, item.ControllerId, entersTapped));
    }

    public static void ExecuteCopyPermanent(GameState state, StackItem item, ScriptStep step, List<GameEvent> events)
    {
        var target = ScriptPermanentExecutor.ResolveBattlefieldTarget(state, item, step, fallbackSelf: true);
        if (target is null) return;
        var copies = Math.Max(1, ScriptPermanentExecutor.ResolveAmount(state, item, step));
        var kws = target.Definition.Keywords.Concat(step.Keywords).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var pow = Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(state, target));
        var tgh = Math.Max(0, CardCharacteristicEvaluator.GetEffectiveToughness(state, target));
        for (var i = 0; i < copies; i++)
            ResourceEffectHandlers.CreateToken(state, item.ControllerId, target.Definition.Name, pow, tgh, events, target.Definition.TypeLine, kws);
    }

    public static void ExecuteCopySpell(GameState state, StackItem item, ScriptStep step, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0) return;
        var original = state.Stack.FirstOrDefault(s => s.StackItemId == item.TargetIds[0]);
        if (original is null) return;
        var copies = Math.Max(1, ScriptPermanentExecutor.ResolveAmount(state, item, step));
        for (var i = 0; i < copies; i++)
        {
            var copy = original with { StackItemId = state.AllocateStackItemId(), ControllerId = item.ControllerId };
            state.Stack.Add(copy);
            events.Add(new SpellPutOnStackEvent(copy.StackItemId, copy.SourceInstanceId, copy.ControllerId, copy.TargetIds));
        }
    }

    public static void ExecuteDigUntil(GameState state, StackItem item, ScriptStep step, List<GameEvent> events)
    {
        var player = state.GetPlayer(item.ControllerId);
        var missed = new List<int>();
        CardInstance? found = null;
        while (player.Library.Count > 0)
        {
            var topId = player.Library[^1];
            var candidate = state.GetCard(topId);
            if (LibrarySearchFilterEvaluator.Matches(candidate.Definition, step.SearchFilterKind, step.SearchSubtypes, step.SearchMaxNumericValue))
            {
                found = candidate;
                break;
            }
            player.Library.RemoveAt(player.Library.Count - 1);
            missed.Add(topId);
        }

        if (found is not null) MoveFoundCard(state, item.ControllerId, found, step.SearchDestination, events);
        foreach (var id in missed) player.Library.Insert(0, id);
    }

    public static void ExecuteSurveil(GameState state, int playerId, int count, List<GameEvent> events)
    {
        var player = state.GetPlayer(playerId);
        for (var i = 0; i < count && player.Library.Count > 0; i++)
        {
            var topId = player.Library[^1];
            state.MoveCardZone(topId, Zone.Graveyard);
            events.Add(new ZoneChangedEvent(topId, Zone.Library, Zone.Graveyard));
        }
    }

    private static void MoveFoundCard(GameState state, int controllerId, CardInstance found, LibrarySearchDestination dest, List<GameEvent> events)
    {
        if (dest is LibrarySearchDestination.BattlefieldTapped or LibrarySearchDestination.BattlefieldUntapped)
        {
            state.MoveCardZone(found.InstanceId, Zone.Battlefield);
            found.ControllerId = controllerId;
            found.IsTapped = dest == LibrarySearchDestination.BattlefieldTapped;
            events.Add(new ZoneChangedEvent(found.InstanceId, Zone.Library, Zone.Battlefield));
            events.Add(new PermanentEnteredBattlefieldEvent(found.InstanceId, found.Definition.Name, controllerId, found.IsTapped));
            return;
        }
        state.MoveCardZone(found.InstanceId, Zone.Hand);
        events.Add(new ZoneChangedEvent(found.InstanceId, Zone.Library, Zone.Hand));
    }
}
