using System.Linq;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Effects;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

/// <summary>
/// Validaciones de presencia y resolución de prompts secundarios para <see cref="TableActionPromptState"/>.
/// </summary>
public static class TablePromptHelpers
{
    public static bool CanAttemptLandPlay(PlayerViewState state)
    {
        var viewer = state.Players.FirstOrDefault(p => p.PlayerId == state.ViewerPlayerId);
        return viewer is not null && state.ActivePlayerId == state.ViewerPlayerId
            && state.CurrentPhase is TurnPhase.PrecombatMain or TurnPhase.PostcombatMain
            && state.Stack.Count == 0 && viewer.LandsPlayedThisTurn < viewer.MaxLandsPerTurn;
    }

    public static bool IsSourcePresent(PlayerViewState state, PendingAbilityTargetPrompt at) =>
        at.IsHandAbility
            ? state.ViewerHand.Any(c => c.InstanceId == at.Card.InstanceId)
            : state.Battlefield.Any(c => c.InstanceId == at.Card.InstanceId);

    public static bool IsSpellCastable(PlayerViewState state, CardView card) =>
        state.ViewerHand.Any(c => c.InstanceId == card.InstanceId)
        || state.Players.Where(p => p.PlayerId == state.ViewerPlayerId).SelectMany(p => p.CommandZone).Any(c => c.InstanceId == card.InstanceId);

    public static PlayerAction? ResolveTargetClick(
        TableActionPromptState prompt,
        PlayerViewState state,
        CardView card)
    {
        if (prompt.PendingSpellCost is CardView costSpell
            && TableTargetFilter.IsValidAdditionalCostCard(card, costSpell, state.ViewerPlayerId))
        {
            return prompt.SelectCostCard(state.ViewerPlayerId, card.InstanceId);
        }

        if (prompt.PendingAbilityDiscard is { } ad
            && TableTargetFilter.IsValidAbilityCostCard(card, ad.Card, ad.Ability, state.ViewerPlayerId))
        {
            return prompt.SelectCostCard(state.ViewerPlayerId, card.InstanceId);
        }

        if (prompt.PendingSpellTarget is CardView spell
            && TableTargetFilter.IsCardValidTarget(card, spell.RequiredTargetKind, state.ViewerPlayerId))
        {
            var costId = prompt.ChosenSpellCostCardId;
            prompt.Clear();
            return new CastSpellAction(state.ViewerPlayerId, spell.InstanceId, [card.InstanceId], AdditionalCostCardId: costId);
        }

        if (prompt.PendingAbilityTarget is { } at
            && TableTargetFilter.IsCardValidTarget(card, at.Ability.RequiredTargetKind, state.ViewerPlayerId))
        {
            prompt.Clear();
            return at.IsHandAbility
                ? new ActivateHandAbilityAction(state.ViewerPlayerId, at.Card.InstanceId, at.Ability.AbilityIndex, [card.InstanceId])
                : new ActivateAbilityAction(state.ViewerPlayerId, at.Card.InstanceId, at.Ability.AbilityIndex, [card.InstanceId], CostCardIds: at.CostCardIds);
        }

        return null;
    }
}
