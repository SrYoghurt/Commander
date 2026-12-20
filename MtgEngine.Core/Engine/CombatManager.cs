using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Coordina la declaración de atacantes/bloqueadores y delega el cálculo de daño a <see cref="CombatDamageResolver"/>.
/// </summary>
public sealed class CombatManager
{
    private readonly CombatDamageResolver _damageResolver = new();

    public void DeclareAttackers(GameState state, DeclareAttackersAction action, List<GameEvent> events)
    {
        var attackTax = StaticPermissionRules.GetAttackTaxCost(state, action.AttackerToDefenderMap);
        if (attackTax > 0)
        {
            var attackerPlayer = state.GetPlayer(action.PlayerId);
            ManaPaymentSolver.TryPay(attackerPlayer.ManaPool, new ManaCost { Generic = attackTax });
        }

        state.Combat.AttackersDeclared = true;
        var declaredMap = new Dictionary<int, int>(action.AttackerToDefenderMap);
        if (action.AttackerToPlaneswalkerMap is not null)
        {
            foreach (var (attackerId, pwId) in action.AttackerToPlaneswalkerMap)
            {
                state.Combat.AttackerToPlaneswalker[attackerId] = pwId;
                declaredMap[attackerId] = state.GetCard(pwId).ControllerId;
            }
        }

        foreach (var (attackerId, defenderId) in declaredMap)
        {
            state.Combat.AttackerToDefender[attackerId] = defenderId;
            var attacker = state.GetCard(attackerId);
            attacker.TimesAttackedThisTurn++;
            if (!CardCharacteristicEvaluator.HasKeyword(state, attacker, "Vigilance"))
            {
                attacker.IsTapped = true;
                events.Add(new PermanentTappedEvent(attackerId, true));
            }
        }

        state.ConsecutivePasses = 0;
        events.Add(new AttackersDeclaredEvent(action.PlayerId, declaredMap));
    }

    public void DeclareBlockers(GameState state, DeclareBlockersAction action, List<GameEvent> events)
    {
        foreach (var (blockerId, attackerId) in action.BlockerToAttackerMap)
        {
            state.Combat.BlockerToAttacker[blockerId] = attackerId;
            if (!state.Combat.AttackerToBlockers.TryGetValue(attackerId, out var list))
            {
                list = [];
                state.Combat.AttackerToBlockers[attackerId] = list;
            }

            if (!list.Contains(blockerId))
            {
                list.Add(blockerId);
            }
        }

        state.ConsecutivePasses = 0;
        events.Add(new BlockersDeclaredEvent(action.PlayerId, action.BlockerToAttackerMap));
    }

    public void ResolveCombatDamage(GameState state, StateBasedActionProcessor sba, List<GameEvent> events) =>
        _damageResolver.Resolve(state, sba, events);
}
