using System.Collections.Generic;
using System.Linq;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Mana;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

/// <summary>
/// Administra el flujo multi-paso de habilidades activadas (color de maná, costes y objetivo).
/// </summary>
public sealed class TableAbilityPromptFlow
{
    public PendingAbilityTargetPrompt? Target { get; private set; }
    public PendingAbilityDiscardPrompt? Discard { get; private set; }
    public (CardView Card, ActivatedAbilityView Ability, List<ManaColor> SelectedColors,
        int[] CostCardIds, int[] TargetIds)? Mana { get; private set; }

    public bool HasPending => Target is not null || Discard is not null || Mana is not null;

    public void Clear()
    {
        Target = null;
        Discard = null;
        Mana = null;
    }

    public void Sync(PlayerViewState state)
    {
        if (Discard is { } ad && !state.Battlefield.Any(c => c.InstanceId == ad.Card.InstanceId)) Discard = null;
        if (Mana is { } am && !state.Battlefield.Any(c => c.InstanceId == am.Card.InstanceId)) Mana = null;
        if (Target is { } at && !TablePromptHelpers.IsSourcePresent(state, at)) Target = null;
    }

    public PlayerAction? SelectPermanentAbility(int viewerId, CardView card, int abilityIndex)
    {
        var ab = card.AvailableAbilities.FirstOrDefault(a => a.AbilityIndex == abilityIndex);
        if (ab is null || !ab.CanActivateNow) return null;
        if (NeedsCardCost(ab)) { Discard = new(card, ab, []); return null; }
        if (ab.RequiresManaColorChoice)
        {
            if (ab.UsesManaChoiceDistribution && ab.ManaChoiceCount == 0)
                return new ActivateAbilityAction(viewerId, card.InstanceId, ab.AbilityIndex, ManaChoices: []);
            Mana = (card, ab, [], [], []);
            return null;
        }
        if (ab.RequiredTargetKind != TargetKind.None) { Target = new(card, ab, false); return null; }
        return new ActivateAbilityAction(viewerId, card.InstanceId, ab.AbilityIndex);
    }

    public PlayerAction? SelectHandAbility(int viewerId, CardView card, int abilityIndex)
    {
        var ha = card.AvailableHandAbilities.FirstOrDefault(a => a.AbilityIndex == abilityIndex);
        if (ha is null || !ha.CanActivateNow) return null;
        if (ha.RequiredTargetKind != TargetKind.None) { Target = new(card, ha, true); return null; }
        return new ActivateHandAbilityAction(viewerId, card.InstanceId, ha.AbilityIndex);
    }

    public PlayerAction? SelectManaColor(int viewerId, ManaColor color)
    {
        if (Mana is not { } am) return null;
        if (am.Ability.UsesManaChoiceDistribution)
        {
            if (am.SelectedColors.Count >= am.Ability.ManaChoiceCount) return null;
            am.SelectedColors.Add(color);
            if (am.SelectedColors.Count < am.Ability.ManaChoiceCount) return null;
            var choices = am.SelectedColors.ToArray();
            return CompleteManaChoice(viewerId, am, choices, null);
        }

        return CompleteManaChoice(viewerId, am, null, color);
    }

    public PlayerAction? SelectCostCard(int viewerId, int costCardId)
    {
        if (Discard is not { } ad || ad.ChosenCardIds.Contains(costCardId)) return null;
        ad.ChosenCardIds.Add(costCardId);
        if (ad.Ability.ForageCost) return null;
        var required = GetRequiredCostCardCount(ad.Ability);
        if (ad.ChosenCardIds.Count < required) return null;
        return CompleteCostSelection(viewerId, ad.Card, ad.Ability, ad.ChosenCardIds.ToArray());
    }

    public PlayerAction? ConfirmAbilityCost(int viewerId)
    {
        if (Discard is not { Ability.ForageCost: true } ad || ad.ChosenCardIds.Count is not (1 or 3)) return null;
        return CompleteCostSelection(viewerId, ad.Card, ad.Ability, ad.ChosenCardIds.ToArray());
    }

    public PlayerAction? SelectTarget(int viewerId, int targetId)
    {
        if (Target is not { } at) return null;
        if (at.IsHandAbility)
        {
            Clear();
            return new ActivateHandAbilityAction(viewerId, at.Card.InstanceId, at.Ability.AbilityIndex, [targetId]);
        }
        if (at.Ability.RequiresManaColorChoice)
        {
            if (at.Ability.UsesManaChoiceDistribution && at.Ability.ManaChoiceCount == 0)
            {
                Clear();
                return new ActivateAbilityAction(viewerId, at.Card.InstanceId, at.Ability.AbilityIndex, [targetId],
                    CostCardIds: at.CostCardIds, ManaChoices: []);
            }
            Clear();
            Mana = (at.Card, at.Ability, [], at.CostCardIds ?? [], [targetId]);
            return null;
        }
        Clear();
        return new ActivateAbilityAction(viewerId, at.Card.InstanceId, at.Ability.AbilityIndex, [targetId], CostCardIds: at.CostCardIds);
    }

    private PlayerAction? CompleteCostSelection(int viewerId, CardView card, ActivatedAbilityView ability, int[] costs)
    {
        Clear();
        if (ability.RequiredTargetKind != TargetKind.None)
        {
            Target = new(card, ability, false, costs);
            return null;
        }
        if (ability.RequiresManaColorChoice)
        {
            if (ability.UsesManaChoiceDistribution && ability.ManaChoiceCount == 0)
                return new ActivateAbilityAction(viewerId, card.InstanceId, ability.AbilityIndex,
                    CostCardIds: costs, ManaChoices: []);
            Mana = (card, ability, [], costs, []);
            return null;
        }
        return new ActivateAbilityAction(viewerId, card.InstanceId, ability.AbilityIndex, CostCardIds: costs);
    }

    private PlayerAction CompleteManaChoice(
        int viewerId,
        (CardView Card, ActivatedAbilityView Ability, List<ManaColor> SelectedColors, int[] CostCardIds, int[] TargetIds) prompt,
        IReadOnlyList<ManaColor>? choices,
        ManaColor? color)
    {
        Clear();
        return new ActivateAbilityAction(viewerId, prompt.Card.InstanceId, prompt.Ability.AbilityIndex,
            prompt.TargetIds, color, prompt.CostCardIds.Length == 0 ? null : prompt.CostCardIds, ManaChoices: choices);
    }

    private static bool NeedsCardCost(ActivatedAbilityView ability) =>
        ability.ForageCost || ability.DiscardFromHandCount > 0
        || !string.IsNullOrWhiteSpace(ability.SacrificeControlledType)
        || !string.IsNullOrWhiteSpace(ability.TapControlledTypeCost);

    private static int GetRequiredCostCardCount(ActivatedAbilityView ability) =>
        !string.IsNullOrWhiteSpace(ability.SacrificeControlledType) ? ability.SacrificeControlledCount
        : !string.IsNullOrWhiteSpace(ability.TapControlledTypeCost) ? ability.TapControlledTypeCount
        : ability.DiscardFromHandCount;
}
