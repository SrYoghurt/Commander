using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: Aplica objetivos interactivos elegidos para los modos de Season of Gathering y Rootcast Apprenticeship.
/// </summary>
internal static class YgraTargetChoiceRules
{
    public static bool TryApply(
        GameState state, PendingTargetChoice choice, int targetId, bool isPlayer, List<GameEvent> events)
    {
        switch (choice.EffectKind)
        {
            case TargetChoiceEffectKind.SeasonBuffControlledCreature when !isPlayer:
                ApplySeasonBuff(state, choice.PlayerId, targetId, choice.Amount, events);
                return true;
            case TargetChoiceEffectKind.RootcastTwoCounters when !isPlayer:
                ApplyRootcastCounters(state, choice.PlayerId, targetId, choice.Amount, events);
                return true;
            case TargetChoiceEffectKind.RootcastCopyControlledToken when !isPlayer:
                ApplyRootcastCopyToken(state, choice.PlayerId, targetId, choice.Amount, events);
                return true;
            case TargetChoiceEffectKind.RootcastPlayerSquirrelToken when isPlayer:
                ApplyRootcastSquirrel(state, choice.PlayerId, targetId, choice.Amount, events);
                return true;
            case TargetChoiceEffectKind.RootcastOpponentSacrificeArtifact when isPlayer:
                ApplyRootcastOpponentSacrifice(state, choice.PlayerId, targetId, choice.Amount, events);
                return true;
            default:
                return false;
        }
    }

    private static void ApplySeasonBuff(GameState state, int controllerId, int targetId, int remainingPawprints, List<GameEvent> events)
    {
        if (state.Cards.TryGetValue(targetId, out var target) && target.CurrentZone == Zone.Battlefield)
        {
            PermanentLifecycleHelper.AddCounters(target, controllerId, CounterType.PlusOnePlusOne, 1, events);
            target.UntilEndOfTurnKeywords.Add("Vigilance");
            target.UntilEndOfTurnKeywords.Add("Trample");
        }
        if (remainingPawprints > 0)
            YgraCompletionOptionRules.StartSeasonOfGathering(state, controllerId, remainingPawprints, events);
    }

    private static void ApplyRootcastCounters(GameState state, int controllerId, int targetId, int remaining, List<GameEvent> events)
    {
        if (state.Cards.TryGetValue(targetId, out var creature) && creature.CurrentZone == Zone.Battlefield)
            PermanentLifecycleHelper.AddCounters(creature, controllerId, CounterType.PlusOnePlusOne, 2, events);
        if (remaining > 0)
            YgraCompletionOptionRules.StartRootcastApprenticeship(state, controllerId, remaining, events);
    }

    private static void ApplyRootcastCopyToken(GameState state, int controllerId, int targetId, int remaining, List<GameEvent> events)
    {
        if (state.Cards.TryGetValue(targetId, out var token)
            && token.CurrentZone == Zone.Battlefield && token.IsToken && token.ControllerId == controllerId)
        {
            ResourceEffectHandlers.CreateTokenCopies(state, controllerId, token, 1, events);
        }
        if (remaining > 0)
            YgraCompletionOptionRules.StartRootcastApprenticeship(state, controllerId, remaining, events);
    }

    private static void ApplyRootcastSquirrel(GameState state, int controllerId, int targetPlayerId, int remaining, List<GameEvent> events)
    {
        if (!state.GetPlayer(targetPlayerId).HasLost)
        {
            ResourceEffectHandlers.CreateToken(state, targetPlayerId, "Squirrel", 1, 1, events,
                "Creature Token — Squirrel", colorIdentity: ["G"]);
        }
        if (remaining > 0)
            YgraCompletionOptionRules.StartRootcastApprenticeship(state, controllerId, remaining, events);
    }

    private static void ApplyRootcastOpponentSacrifice(
        GameState state, int controllerId, int opponentId, int remaining, List<GameEvent> events)
    {
        var nontokenArtifactIds = state.Battlefield.Select(state.GetCard)
            .Where(c => c.ControllerId == opponentId && !c.IsToken && CardFaceHelper.HasType(c, "Artifact"))
            .Select(c => c.InstanceId)
            .ToArray();
        if (nontokenArtifactIds.Length > 0)
        {
            CardChoiceManager.Queue(
                state, opponentId, "Rootcast Apprenticeship",
                "Elige un artefacto no ficha que controles para sacrificar",
                Zone.Battlefield, CardChoiceScope.Own,
                new CardChoiceFilter(Types: ["Artifact"], IncludeCardIds: nontokenArtifactIds, OnlyIncludedIds: true),
                CardChoiceOperation.Sacrifice, 1, 1, events);
        }
        if (remaining > 0)
            YgraCompletionOptionRules.StartRootcastApprenticeship(state, controllerId, remaining, events);
    }
}
