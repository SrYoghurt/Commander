using System.Linq;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

/// <summary>
/// Estado local pendiente para maná, shocklands, habilidades (mesa/mano), costes de descarte y objetivos.
/// </summary>
public sealed class TableActionPromptState
{
    public CardView? PendingManaSource { get; private set; }
    public CardView? PendingSpellTarget { get; private set; }
    public CardView? PendingSpellCost { get; private set; }
    public int? ChosenSpellCostCardId { get; private set; }
    public CardView? PendingShockland { get; private set; }
    public CardView? PendingPermanentMenu { get; private set; }
    public CardView? PendingHandMenu { get; private set; }
    public PendingAbilityTargetPrompt? PendingAbilityTarget { get; private set; }
    public PendingAbilityDiscardPrompt? PendingAbilityDiscard { get; private set; }
    public (CardView Card, ActivatedAbilityView Ability)? PendingAbilityMana { get; private set; }

    public bool HasPendingPrompt =>
        PendingManaSource is not null || PendingSpellTarget is not null || PendingSpellCost is not null
        || PendingShockland is not null || PendingPermanentMenu is not null || PendingHandMenu is not null
        || PendingAbilityTarget is not null || PendingAbilityDiscard is not null || PendingAbilityMana is not null;

    public void Sync(PlayerViewState state)
    {
        if (state.IsInMulliganPhase || state.PriorityPlayerId != state.ViewerPlayerId) { Clear(); return; }
        if (PendingManaSource is not null && !state.Battlefield.Any(c => c.InstanceId == PendingManaSource.InstanceId && !c.IsTapped)) PendingManaSource = null;
        if (PendingPermanentMenu is not null && !state.Battlefield.Any(c => c.InstanceId == PendingPermanentMenu.InstanceId)) PendingPermanentMenu = null;
        if (PendingHandMenu is not null && !state.ViewerHand.Any(c => c.InstanceId == PendingHandMenu.InstanceId)) PendingHandMenu = null;
        if (PendingShockland is not null && !state.ViewerHand.Any(c => c.InstanceId == PendingShockland.InstanceId)) PendingShockland = null;
        if (PendingSpellCost is not null && !TablePromptHelpers.IsSpellCastable(state, PendingSpellCost)) PendingSpellCost = null;
        if (PendingSpellTarget is not null && !TablePromptHelpers.IsSpellCastable(state, PendingSpellTarget)) PendingSpellTarget = null;
        if (PendingAbilityDiscard is { } ad && !state.Battlefield.Any(c => c.InstanceId == ad.Card.InstanceId)) PendingAbilityDiscard = null;
        if (PendingAbilityMana is { } am && !state.Battlefield.Any(c => c.InstanceId == am.Card.InstanceId)) PendingAbilityMana = null;
        if (PendingAbilityTarget is { } at && !TablePromptHelpers.IsSourcePresent(state, at)) PendingAbilityTarget = null;
    }

    public void Clear()
    {
        PendingManaSource = null; PendingSpellTarget = null; PendingSpellCost = null; ChosenSpellCostCardId = null;
        PendingShockland = null; PendingPermanentMenu = null; PendingHandMenu = null;
        PendingAbilityTarget = null; PendingAbilityDiscard = null; PendingAbilityMana = null;
    }

    public bool TryResolveCardClick(PlayerViewState state, CardView card, out PlayerAction? immediateAction)
    {
        immediateAction = TablePromptHelpers.ResolveTargetClick(this, state, card);
        if (immediateAction is not null || PendingSpellTarget is not null || PendingAbilityTarget is not null || PendingAbilityDiscard?.ChosenCardIds.Count > 0) return true;
        if (card.CurrentZone == Zone.Hand && card.OwnerId == state.ViewerPlayerId)
        { if (card.AvailableHandAbilities.Count > 0 || card.CanPlayBackFaceAsLand) { Clear(); PendingHandMenu = card; return true; } return TryStartHandCardPlay(state, card); }
        if (card.CurrentZone == Zone.Battlefield && card.ControllerId == state.ViewerPlayerId)
        { if (card.AvailableAbilities.Count > 0) { Clear(); PendingPermanentMenu = card; return true; } return !card.IsTapped && TryHandleManaClick(state.ViewerPlayerId, card, out immediateAction); }
        if (TableTargetFilter.IsSpellCastSource(state.ViewerPlayerId, card) && card.RequiredTargetKind != TargetKind.None)
        { Clear(); PendingSpellTarget = card; return true; }
        return false;
    }

    public PlayerAction? SelectManaColor(int viewerId, ManaColor color)
    {
        if (PendingAbilityMana is { } am) { Clear(); return new ActivateAbilityAction(viewerId, am.Card.InstanceId, am.Ability.AbilityIndex, null, color); }
        var source = PendingManaSource ?? PendingPermanentMenu;
        if (source is null) return null;
        Clear();
        return new TapPermanentForManaAction(viewerId, source.InstanceId, color);
    }

    public PlayerAction? SelectShocklandPayment(int viewerId, bool payLife)
    {
        if (PendingShockland is null) return null;
        var cardId = PendingShockland.InstanceId; Clear();
        return new PlayLandAction(viewerId, cardId, payLife);
    }

    public PlayerAction? SelectAbility(int viewerId, int abilityIndex)
    {
        if (PendingHandMenu is CardView hc)
        {
            var ha = hc.AvailableHandAbilities.FirstOrDefault(a => a.AbilityIndex == abilityIndex);
            if (ha is null || !ha.CanActivateNow) return null;
            Clear();
            if (ha.RequiredTargetKind != TargetKind.None) { PendingAbilityTarget = new(hc, ha, true); return null; }
            return new ActivateHandAbilityAction(viewerId, hc.InstanceId, ha.AbilityIndex);
        }
        if (PendingPermanentMenu is not CardView card) return null;
        var ab = card.AvailableAbilities.FirstOrDefault(a => a.AbilityIndex == abilityIndex);
        if (ab is null || !ab.CanActivateNow) return null;
        Clear();
        if (ab.RequiresManaColorChoice) { PendingAbilityMana = (card, ab); return null; }
        if (ab.DiscardFromHandCount > 0 || !string.IsNullOrWhiteSpace(ab.SacrificeControlledType)) { PendingAbilityDiscard = new(card, ab, []); return null; }
        if (ab.RequiredTargetKind != TargetKind.None) { PendingAbilityTarget = new(card, ab, false); return null; }
        return new ActivateAbilityAction(viewerId, card.InstanceId, ab.AbilityIndex);
    }

    public PlayerAction? SelectPlayHandCard(PlayerViewState state, bool playBackFace = false)
    {
        if (PendingHandMenu is not CardView card) return null;
        Clear();
        if (playBackFace && card.CanPlayBackFaceAsLand) return new PlayLandAction(state.ViewerPlayerId, card.InstanceId, PlayBackFace: true);
        return TryStartHandCardPlay(state, card) ? null : TableCardActionResolver.ResolveCardClick(state, card);
    }

    public PlayerAction? SelectCostCard(int viewerId, int costCardId)
    {
        if (PendingSpellCost is CardView spell)
        {
            Clear();
            if (spell.RequiredTargetKind == TargetKind.None) return new CastSpellAction(viewerId, spell.InstanceId, AdditionalCostCardId: costCardId);
            ChosenSpellCostCardId = costCardId; PendingSpellTarget = spell; return null;
        }
        if (PendingAbilityDiscard is not { } ad || ad.ChosenCardIds.Contains(costCardId)) return null;
        ad.ChosenCardIds.Add(costCardId);
        var required = string.IsNullOrWhiteSpace(ad.Ability.SacrificeControlledType) ? ad.Ability.DiscardFromHandCount : 1;
        if (ad.ChosenCardIds.Count < required) return null;
        var chosen = ad.ChosenCardIds.ToArray(); Clear();
        if (ad.Ability.RequiredTargetKind == TargetKind.None) return new ActivateAbilityAction(viewerId, ad.Card.InstanceId, ad.Ability.AbilityIndex, CostCardIds: chosen);
        PendingAbilityTarget = new(ad.Card, ad.Ability, false, chosen); return null;
    }

    public PlayerAction? SelectExplicitTarget(int viewerId, int targetId)
    {
        if (PendingSpellTarget is CardView spell) { var c = ChosenSpellCostCardId; Clear(); return new CastSpellAction(viewerId, spell.InstanceId, [targetId], AdditionalCostCardId: c); }
        if (PendingAbilityTarget is not { } at) return null;
        Clear();
        return at.IsHandAbility ? new ActivateHandAbilityAction(viewerId, at.Card.InstanceId, at.Ability.AbilityIndex, [targetId])
            : new ActivateAbilityAction(viewerId, at.Card.InstanceId, at.Ability.AbilityIndex, [targetId], CostCardIds: at.CostCardIds);
    }

    private bool TryStartHandCardPlay(PlayerViewState state, CardView card)
    {
        if (card.HasOptionalPayLifeOnEnter && TablePromptHelpers.CanAttemptLandPlay(state)) { Clear(); PendingShockland = card; return true; }
        if (card.RequiredAdditionalCost != SpellAdditionalCostKind.None) { Clear(); PendingSpellCost = card; return true; }
        if (card.RequiredTargetKind != TargetKind.None) { Clear(); PendingSpellTarget = card; return true; }
        return false;
    }

    private bool TryHandleManaClick(int viewerId, CardView card, out PlayerAction? immediateAction)
    {
        immediateAction = null;
        if (card.AvailableTapManaColors.Count == 0) return false;
        if (card.AvailableTapManaColors.Count == 1) { immediateAction = new TapPermanentForManaAction(viewerId, card.InstanceId, card.AvailableTapManaColors[0]); Clear(); return true; }
        Clear(); PendingManaSource = card; return true;
    }
}
