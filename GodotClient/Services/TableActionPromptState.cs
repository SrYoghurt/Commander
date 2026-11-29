using System.Linq;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

/// <summary>
/// Estado local pendiente para elegir color de maná al girar o seleccionar objetivo de un hechizo.
/// </summary>
public sealed class TableActionPromptState
{
    public CardView? PendingManaSource { get; private set; }
    public CardView? PendingSpellTarget { get; private set; }
    public bool HasPendingPrompt => PendingManaSource is not null || PendingSpellTarget is not null;

    public void Sync(PlayerViewState state)
    {
        if (state.IsInMulliganPhase || state.PriorityPlayerId != state.ViewerPlayerId)
        {
            Clear();
            return;
        }

        if (PendingManaSource is not null &&
            !state.Battlefield.Any(c => c.InstanceId == PendingManaSource.InstanceId && !c.IsTapped))
        {
            PendingManaSource = null;
        }

        if (PendingSpellTarget is not null && !IsSpellStillCastableSource(state, PendingSpellTarget))
        {
            PendingSpellTarget = null;
        }
    }

    public void Clear()
    {
        PendingManaSource = null;
        PendingSpellTarget = null;
    }

    public bool TryResolveCardClick(PlayerViewState state, CardView card, out PlayerAction? immediateAction)
    {
        immediateAction = null;
        if (PendingSpellTarget is not null)
        {
            if (IsCardValidTarget(card, PendingSpellTarget.RequiredTargetKind))
            {
                immediateAction = new CastSpellAction(state.ViewerPlayerId, PendingSpellTarget.InstanceId, [card.InstanceId]);
                Clear();
            }

            return true;
        }

        if (card.CurrentZone == Zone.Battlefield && card.ControllerId == state.ViewerPlayerId && !card.IsTapped)
        {
            return TryHandleManaClick(state.ViewerPlayerId, card, out immediateAction);
        }

        if (IsSpellCastSource(state.ViewerPlayerId, card) && card.RequiredTargetKind != TargetKind.None)
        {
            PendingManaSource = null;
            PendingSpellTarget = card;
            return true;
        }

        return false;
    }

    public PlayerAction? SelectManaColor(int viewerPlayerId, ManaColor color)
    {
        if (PendingManaSource is null)
        {
            return null;
        }

        var action = new TapPermanentForManaAction(viewerPlayerId, PendingManaSource.InstanceId, color);
        Clear();
        return action;
    }

    public PlayerAction? SelectExplicitTarget(int viewerPlayerId, int targetId)
    {
        if (PendingSpellTarget is null)
        {
            return null;
        }

        var action = new CastSpellAction(viewerPlayerId, PendingSpellTarget.InstanceId, [targetId]);
        Clear();
        return action;
    }

    private bool TryHandleManaClick(int viewerPlayerId, CardView card, out PlayerAction? immediateAction)
    {
        immediateAction = null;
        if (card.AvailableTapManaColors.Count == 0)
        {
            return false;
        }

        if (card.AvailableTapManaColors.Count == 1)
        {
            immediateAction = new TapPermanentForManaAction(viewerPlayerId, card.InstanceId, card.AvailableTapManaColors[0]);
            Clear();
            return true;
        }

        PendingSpellTarget = null;
        PendingManaSource = card;
        return true;
    }

    private static bool IsSpellCastSource(int viewerPlayerId, CardView card)
    {
        var isHandSpell = card.CurrentZone == Zone.Hand && card.OwnerId == viewerPlayerId && !card.TypeLine.Contains("Land", System.StringComparison.OrdinalIgnoreCase);
        var isCommander = card.CurrentZone == Zone.Command && card.OwnerId == viewerPlayerId && card.IsCommander;
        return isHandSpell || isCommander;
    }

    private static bool IsSpellStillCastableSource(PlayerViewState state, CardView card) =>
        state.ViewerHand.Any(c => c.InstanceId == card.InstanceId) ||
        state.Players.Where(p => p.PlayerId == state.ViewerPlayerId)
            .SelectMany(p => p.CommandZone)
            .Any(c => c.InstanceId == card.InstanceId);

    private static bool IsCardValidTarget(CardView card, TargetKind kind)
    {
        if (card.CurrentZone != Zone.Battlefield)
        {
            return false;
        }

        return kind switch
        {
            TargetKind.Creature or TargetKind.CreatureOrPlayer => card.TypeLine.Contains("Creature", System.StringComparison.OrdinalIgnoreCase),
            TargetKind.Permanent => true,
            TargetKind.NonlandPermanent => !card.TypeLine.Contains("Land", System.StringComparison.OrdinalIgnoreCase),
            TargetKind.ArtifactOrEnchantment => card.TypeLine.Contains("Artifact", System.StringComparison.OrdinalIgnoreCase)
                || card.TypeLine.Contains("Enchantment", System.StringComparison.OrdinalIgnoreCase),
            _ => false
        };
    }
}
