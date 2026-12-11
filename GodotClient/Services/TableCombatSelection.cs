using System;
using System.Collections.Generic;
using System.Linq;
using MtgEngine.Core.Actions;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

/// <summary>
/// Administra la selección temporal de atacantes y bloqueadores en la UI antes de enviar la acción al Host.
/// </summary>
public sealed class TableCombatSelection
{
    private readonly Dictionary<int, int> _pendingAttackers = [];
    private readonly Dictionary<int, int> _pendingPlaneswalkerAttackers = [];
    private readonly Dictionary<int, int> _pendingBlockers = [];
    private int? _lastSelectedAttackerId;
    private int? _selectedBlockerId;

    public void SyncStep(TurnStep step)
    {
        if (step != TurnStep.DeclareAttackers) { _pendingAttackers.Clear(); _pendingPlaneswalkerAttackers.Clear(); _lastSelectedAttackerId = null; }
        if (step != TurnStep.DeclareBlockers) { _pendingBlockers.Clear(); _selectedBlockerId = null; }
    }

    public int GetPendingCount(TurnStep step) =>
        step == TurnStep.DeclareAttackers ? _pendingAttackers.Count + _pendingPlaneswalkerAttackers.Count : _pendingBlockers.Count;

    public int GetEligibleAttackerCount(PlayerViewState state) => GetEligibleAttackers(state).Count;

    public IReadOnlyList<CardView> GetEligibleAttackers(PlayerViewState state)
    {
        if (state.CurrentStep != TurnStep.DeclareAttackers || state.ActivePlayerId != state.ViewerPlayerId || state.AttackersDeclared)
            return [];

        return state.Battlefield
            .Where(c => c.CurrentZone == Zone.Battlefield
                && c.ControllerId == state.ViewerPlayerId
                && !c.IsTapped
                && c.TypeLine.Contains("Creature", StringComparison.OrdinalIgnoreCase)
                && !c.Keywords.Any(k => k.Equals("Defender", StringComparison.OrdinalIgnoreCase))
                && (!c.HasSummoningSickness || c.Keywords.Any(k => k.Equals("Haste", StringComparison.OrdinalIgnoreCase))))
            .ToArray();
    }

    public IReadOnlySet<int> GetSelectedIds()
    {
        var ids = _pendingAttackers.Keys.Concat(_pendingPlaneswalkerAttackers.Keys).Concat(_pendingBlockers.Keys).ToHashSet();
        if (_selectedBlockerId is int blockerId) ids.Add(blockerId);
        return ids;
    }

    public bool TryHandleLocalClick(PlayerViewState state, CardView card)
    {
        if (card.CurrentZone != Zone.Battlefield || !card.TypeLine.Contains("Creature", StringComparison.OrdinalIgnoreCase))
            return false;

        var isMyPriority = state.PriorityPlayerId == state.ViewerPlayerId;
        var isActivePlayer = state.ActivePlayerId == state.ViewerPlayerId;
        if (state.CurrentStep == TurnStep.DeclareAttackers && isMyPriority && isActivePlayer && !state.AttackersDeclared)
        {
            if (_pendingAttackers.Remove(card.InstanceId) || _pendingPlaneswalkerAttackers.Remove(card.InstanceId))
            {
                if (_lastSelectedAttackerId == card.InstanceId) _lastSelectedAttackerId = null;
                return true;
            }

            _pendingAttackers[card.InstanceId] = TableCardActionResolver.PickDefaultDefenderId(state);
            _lastSelectedAttackerId = card.InstanceId;
            return true;
        }

        if (state.CurrentStep == TurnStep.DeclareBlockers && isMyPriority && !isActivePlayer)
        {
            _selectedBlockerId = card.InstanceId;
            return true;
        }

        return false;
    }

    public bool TryAssignAttackerPlaneswalker(PlayerViewState state, CardView opponentCard)
    {
        if (state.CurrentStep != TurnStep.DeclareAttackers || state.ActivePlayerId != state.ViewerPlayerId || state.AttackersDeclared)
            return false;
        if (opponentCard.CurrentZone != Zone.Battlefield || !opponentCard.TypeLine.Contains("Planeswalker", StringComparison.OrdinalIgnoreCase))
            return false;
        if (_lastSelectedAttackerId is not int attackerId) return false;
        if (!_pendingAttackers.Remove(attackerId) && !_pendingPlaneswalkerAttackers.ContainsKey(attackerId)) return false;

        _pendingPlaneswalkerAttackers[attackerId] = opponentCard.InstanceId;
        return true;
    }

    public bool TryAssignBlockerTarget(PlayerViewState state, CardView attackerCard)
    {
        if (state.CurrentStep != TurnStep.DeclareBlockers || _selectedBlockerId is not int blockerId) return false;
        _pendingBlockers[blockerId] = attackerCard.InstanceId;
        _selectedBlockerId = null;
        return true;
    }

    public bool TryBuildAttackAll(PlayerViewState state, out PlayerAction? immediateAction, out ActionPromptContent? defenderPrompt)
    {
        immediateAction = null;
        defenderPrompt = null;
        if (state.PriorityPlayerId != state.ViewerPlayerId) return false;

        var attackers = GetEligibleAttackers(state);
        if (attackers.Count == 0) return false;

        var opponents = state.Players.Where(p => p.PlayerId != state.ViewerPlayerId && !p.HasLost).ToArray();
        if (opponents.Length == 0) return false;

        if (opponents.Length == 1)
        {
            immediateAction = BuildAttackAllAction(state, opponents[0].PlayerId, attackers);
            return immediateAction is not null;
        }

        var options = opponents
            .Select(opp => new PromptOption($"{opp.Name} ({opp.Life} HP)", () => BuildAttackAllAction(state, opp.PlayerId, attackers)))
            .ToArray();
        var label = attackers.Count == 1 ? "1 criatura" : $"{attackers.Count} criaturas";
        defenderPrompt = new($"Atacar con todo ({label}) — Elige oponente:", options);
        return true;
    }

    public DeclareAttackersAction? BuildAttackAllAction(PlayerViewState state, int defenderId, IReadOnlyList<CardView>? eligibleAttackers = null)
    {
        var attackers = eligibleAttackers ?? GetEligibleAttackers(state);
        if (attackers.Count == 0) return null;

        var map = attackers.ToDictionary(c => c.InstanceId, _ => defenderId);
        return new DeclareAttackersAction(state.ViewerPlayerId, map);
    }

    public PlayerAction? BuildConfirmAction(PlayerViewState state) => state.CurrentStep switch
    {
        TurnStep.DeclareAttackers => new DeclareAttackersAction(
            state.ViewerPlayerId,
            new Dictionary<int, int>(_pendingAttackers),
            _pendingPlaneswalkerAttackers.Count > 0 ? new Dictionary<int, int>(_pendingPlaneswalkerAttackers) : null),
        TurnStep.DeclareBlockers => new DeclareBlockersAction(state.ViewerPlayerId, new Dictionary<int, int>(_pendingBlockers)),
        _ => null
    };
}
