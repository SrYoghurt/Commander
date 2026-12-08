using MtgEngine.Core.Actions;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Networking;

/// <summary>
/// Resuelve automáticamente decisiones pendientes (búsquedas, elecciones de cartas y objetivos)
/// para asientos controlados por bots en modo Solo/Host.
/// </summary>
internal static class BotDecisionResolver
{
    public static void ResolveAll(GameEngine engine, HashSet<int> botSeats, List<GameEvent> collectedEvents)
    {
        if (botSeats.Count == 0) return;
        for (var guard = 0; guard < 16; guard++)
        {
            if (TryResolveCommanderReplacement(engine, botSeats, collectedEvents)) continue;
            if (TryResolveLibrarySearch(engine, botSeats, collectedEvents)) continue;
            if (TryResolveCardChoice(engine, botSeats, collectedEvents)) continue;
            if (TryResolveOptionChoice(engine, botSeats, collectedEvents)) continue;
            if (TryResolveTargetChoice(engine, botSeats, collectedEvents)) continue;
            return;
        }
    }

    private static bool TryResolveCommanderReplacement(GameEngine engine, HashSet<int> botSeats, List<GameEvent> collectedEvents)
    {
        var pending = engine.State.PendingCommanderReplacements.FirstOrDefault(p => botSeats.Contains(p.PlayerId));
        if (pending is null) return false;
        var res = engine.ExecuteAction(new ChooseCommanderZoneReplacementAction(pending.PlayerId, pending.CardInstanceId, MoveToCommandZone: true));
        if (!res.IsSuccess) return false;
        collectedEvents.AddRange(res.Events);
        return true;
    }

    private static bool TryResolveLibrarySearch(GameEngine engine, HashSet<int> botSeats, List<GameEvent> collectedEvents)
    {
        var botSearch = engine.State.PendingLibrarySearches.FirstOrDefault(s => botSeats.Contains(s.PlayerId));
        if (botSearch is null) return false;
        var picks = botSearch.EligibleCardInstanceIds.Take(botSearch.MaxSelect).ToArray();
        var res = engine.ExecuteAction(new ResolveLibrarySearchAction(botSearch.PlayerId, botSearch.SearchId, picks));
        if (!res.IsSuccess) return false;
        collectedEvents.AddRange(res.Events);
        return true;
    }

    private static bool TryResolveCardChoice(GameEngine engine, HashSet<int> botSeats, List<GameEvent> collectedEvents)
    {
        var botChoice = engine.State.PendingCardChoices.FirstOrDefault(c => botSeats.Contains(c.PlayerId));
        if (botChoice is null) return false;
        var picks = SelectCardChoicePicks(botChoice);
        var res = engine.ExecuteAction(new ResolveCardChoiceAction(botChoice.PlayerId, botChoice.ChoiceId, picks));
        if (!res.IsSuccess) return false;
        collectedEvents.AddRange(res.Events);
        return true;
    }

    private static bool TryResolveTargetChoice(GameEngine engine, HashSet<int> botSeats, List<GameEvent> collectedEvents)
    {
        var botTarget = engine.State.PendingTargetChoices.FirstOrDefault(t => botSeats.Contains(t.PlayerId));
        if (botTarget is null) return false;

        var (targetId, isPlayer) = SelectTargetPick(engine.State, botTarget);
        var res = engine.ExecuteAction(new ResolveTargetChoiceAction(botTarget.PlayerId, botTarget.ChoiceId, targetId, isPlayer));
        if (!res.IsSuccess) return false;
        collectedEvents.AddRange(res.Events);
        return true;
    }

    private static bool TryResolveOptionChoice(GameEngine engine, HashSet<int> botSeats, List<GameEvent> collectedEvents)
    {
        var choice = engine.State.PendingOptionChoices.FirstOrDefault(pending => botSeats.Contains(pending.PlayerId));
        if (choice is null) return false;
        var result = engine.ExecuteAction(new ResolveOptionChoiceAction(choice.PlayerId, choice.ChoiceId, 0));
        if (!result.IsSuccess) return false;
        collectedEvents.AddRange(result.Events);
        return true;
    }

    private static int[] SelectCardChoicePicks(PendingCardChoice choice)
    {
        var desiredCount = choice.MinSelect > 0
            ? choice.MinSelect
            : choice.Operation is CardChoiceOperation.Sacrifice or CardChoiceOperation.Discard
                or CardChoiceOperation.PutIntoGraveyard
                or CardChoiceOperation.PutOnTopOfLibrary or CardChoiceOperation.PutOnBottomOfLibrary
                ? (choice.Then?.Key == CardChoiceContinuations.SacrificeSourceUnlessChosen ? Math.Min(1, choice.MaxSelect) : 0)
                : choice.MaxSelect;
        return choice.EligibleCardInstanceIds.Take(desiredCount).ToArray();
    }

    private static (int? TargetId, bool TargetIsPlayer) SelectTargetPick(GameState state, PendingTargetChoice choice)
    {
        var rivals = choice.EligiblePlayerIds
            .Where(id => id != choice.PlayerId)
            .Select(state.GetPlayer)
            .Where(p => !p.HasLost)
            .ToArray();

        if (choice.EffectKind == TargetChoiceEffectKind.ExilePlayerGraveyard && rivals.Length > 0)
        {
            var topGy = rivals.OrderByDescending(p => p.Graveyard.Count).First();
            return (topGy.PlayerId, true);
        }

        if (rivals.Length > 0)
        {
            var topLife = rivals.OrderByDescending(p => p.Life).First();
            return (topLife.PlayerId, true);
        }

        if (choice.IsOptional) return (null, true);
        if (choice.EligiblePlayerIds.Count > 0) return (choice.EligiblePlayerIds[0], true);
        if (choice.EligibleCardIds.Count > 0)
        {
            var rivalCard = choice.EligibleCardIds.FirstOrDefault(id =>
                state.Cards.TryGetValue(id, out var c) && c.ControllerId != choice.PlayerId);
            return (rivalCard > 0 ? rivalCard : choice.EligibleCardIds[0], false);
        }
        return (null, true);
    }
}
