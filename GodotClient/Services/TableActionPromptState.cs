using System;
using System.Linq;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

/// <summary>
/// Coordina el estado local pendiente de prompts en mesa (maná, shocklands, habilidades y lanzamiento de hechizos).
/// </summary>
public sealed class TableActionPromptState
{
    public TableSpellCastFlow SpellCast { get; } = new();
    public TableAbilityPromptFlow Abilities { get; } = new();
    public CardView? PendingManaSource { get; internal set; }
    public CardView? PendingShockland { get; internal set; }
    public CardView? PendingPermanentMenu { get; internal set; }
    public CardView? PendingHandMenu { get; internal set; }
    public CardView? PendingGraveyardMenu { get; internal set; }
    public CardView? PendingExileMenu { get; internal set; }
    public CardView? CardPromptAnchor { get; internal set; }

    public bool IsWaitingForCardTarget => SpellCast.NeedsTarget || Abilities.Target is not null;
    public bool HasCardAnchoredPrompt => CardPromptAnchor is not null && HasPendingPrompt;

    public bool HasPendingPrompt =>
        SpellCast.Current is not null || Abilities.HasPending
        || PendingManaSource is not null || PendingShockland is not null
        || PendingPermanentMenu is not null || PendingHandMenu is not null || PendingGraveyardMenu is not null
        || PendingExileMenu is not null;

    public void Sync(PlayerViewState state)
    {
        if (state.IsInMulliganPhase || state.PriorityPlayerId != state.ViewerPlayerId) { Clear(); return; }
        SpellCast.Sync(state);
        Abilities.Sync(state);
        if (PendingManaSource is not null && !state.Battlefield.Any(c => c.InstanceId == PendingManaSource.InstanceId && !c.IsTapped)) PendingManaSource = null;
        if (PendingPermanentMenu is not null && !state.Battlefield.Any(c => c.InstanceId == PendingPermanentMenu.InstanceId)) PendingPermanentMenu = null;
        if (PendingHandMenu is not null
            && !state.ViewerHand.Concat(state.Players.Where(p => p.PlayerId == state.ViewerPlayerId).SelectMany(p => p.CommandZone))
                .Any(c => c.InstanceId == PendingHandMenu.InstanceId)) PendingHandMenu = null;
        if (PendingGraveyardMenu is not null
            && !state.Players.Where(p => p.PlayerId == state.ViewerPlayerId).SelectMany(p => p.Graveyard)
                .Any(c => c.InstanceId == PendingGraveyardMenu.InstanceId)) PendingGraveyardMenu = null;
        if (PendingExileMenu is not null
            && !state.ViewerPlayableExile.Any(c => c.InstanceId == PendingExileMenu.InstanceId)) PendingExileMenu = null;
        if (PendingShockland is not null
            && !state.ViewerHand.Any(c => c.InstanceId == PendingShockland.InstanceId)
            && !state.ViewerPlayableExile.Any(c => c.InstanceId == PendingShockland.InstanceId)) PendingShockland = null;
        if (CardPromptAnchor is not null)
        {
            var updatedAnchor = state.ViewerHand.FirstOrDefault(c => c.InstanceId == CardPromptAnchor.InstanceId)
                ?? state.Battlefield.FirstOrDefault(c => c.InstanceId == CardPromptAnchor.InstanceId)
                ?? state.ViewerPlayableExile.FirstOrDefault(c => c.InstanceId == CardPromptAnchor.InstanceId)
                ?? state.Players.Where(p => p.PlayerId == state.ViewerPlayerId)
                    .SelectMany(p => p.Graveyard.Concat(p.CommandZone)).FirstOrDefault(c => c.InstanceId == CardPromptAnchor.InstanceId);
            if (updatedAnchor is not null) CardPromptAnchor = updatedAnchor;
            else if (!HasPendingPrompt) CardPromptAnchor = null;
        }
    }

    public void Clear()
    {
        SpellCast.Clear();
        Abilities.Clear();
        PendingManaSource = null; PendingShockland = null;
        PendingPermanentMenu = null; PendingHandMenu = null; PendingGraveyardMenu = null; PendingExileMenu = null;
        CardPromptAnchor = null;
    }

}
