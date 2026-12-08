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

    public bool IsWaitingForCardTarget => SpellCast.NeedsTarget || Abilities.Target is not null;

    public bool HasPendingPrompt =>
        SpellCast.Current is not null || Abilities.HasPending
        || PendingManaSource is not null || PendingShockland is not null
        || PendingPermanentMenu is not null || PendingHandMenu is not null || PendingGraveyardMenu is not null;

    public void Sync(PlayerViewState state)
    {
        if (state.IsInMulliganPhase || state.PriorityPlayerId != state.ViewerPlayerId) { Clear(); return; }
        SpellCast.Sync(state);
        Abilities.Sync(state);
        if (PendingManaSource is not null && !state.Battlefield.Any(c => c.InstanceId == PendingManaSource.InstanceId && !c.IsTapped)) PendingManaSource = null;
        if (PendingPermanentMenu is not null && !state.Battlefield.Any(c => c.InstanceId == PendingPermanentMenu.InstanceId)) PendingPermanentMenu = null;
        if (PendingHandMenu is not null && !state.ViewerHand.Any(c => c.InstanceId == PendingHandMenu.InstanceId)) PendingHandMenu = null;
        if (PendingGraveyardMenu is not null
            && !state.Players.Where(p => p.PlayerId == state.ViewerPlayerId).SelectMany(p => p.Graveyard)
                .Any(c => c.InstanceId == PendingGraveyardMenu.InstanceId)) PendingGraveyardMenu = null;
        if (PendingShockland is not null
            && !state.ViewerHand.Any(c => c.InstanceId == PendingShockland.InstanceId)
            && !state.ViewerPlayableExile.Any(c => c.InstanceId == PendingShockland.InstanceId)) PendingShockland = null;
    }

    public void Clear()
    {
        SpellCast.Clear();
        Abilities.Clear();
        PendingManaSource = null; PendingShockland = null;
        PendingPermanentMenu = null; PendingHandMenu = null; PendingGraveyardMenu = null;
    }

}
