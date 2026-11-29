using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Validador puro (CQS) para declaración de atacantes y bloqueadores.
/// </summary>
public sealed class CombatValidator
{
    public string? ValidateAttackers(GameState state, DeclareAttackersAction action)
    {
        var activePlayerId = state.Players[state.ActivePlayerIndex].PlayerId;
        if (state.CurrentStep != TurnStep.DeclareAttackers || activePlayerId != action.PlayerId)
        {
            return "Solo el jugador activo puede declarar atacantes en DeclareAttackers.";
        }

        if (state.Combat.AttackersDeclared)
        {
            return "Los atacantes ya fueron declarados en este combate.";
        }

        foreach (var (attackerId, defenderId) in action.AttackerToDefenderMap)
        {
            var error = ValidateSingleAttacker(state, action.PlayerId, attackerId, defenderId);
            if (error is not null)
            {
                return error;
            }
        }

        return null;
    }

    public string? ValidateBlockers(GameState state, DeclareBlockersAction action)
    {
        if (state.CurrentStep != TurnStep.DeclareBlockers)
        {
            return "Solo se pueden declarar bloqueadores en DeclareBlockers.";
        }

        foreach (var (blockerId, attackerId) in action.BlockerToAttackerMap)
        {
            var error = ValidateSingleBlocker(state, action.PlayerId, blockerId, attackerId);
            if (error is not null)
            {
                return error;
            }
        }

        return ValidateMenace(state, action.BlockerToAttackerMap);
    }

    private static string? ValidateSingleAttacker(GameState state, int playerId, int attackerId, int defenderId)
    {
        if (!state.Cards.TryGetValue(attackerId, out var attacker)
            || attacker.CurrentZone != Zone.Battlefield
            || attacker.ControllerId != playerId)
        {
            return $"El atacante {attackerId} no está bajo tu control en el campo.";
        }

        if (!CardTypeHelper.IsCreature(attacker.Definition) || attacker.IsTapped)
        {
            return $"La carta {attacker.Definition.Name} no puede atacar.";
        }

        if (attacker.HasSummoningSickness && !CardCharacteristicEvaluator.HasKeyword(state, attacker, "Haste"))
        {
            return $"{attacker.Definition.Name} tiene mareo de invocación.";
        }

        var defender = state.Players.FirstOrDefault(p => p.PlayerId == defenderId);
        if (defender is null || defender.HasLost || defender.PlayerId == playerId)
        {
            return $"Jugador defensor {defenderId} inválido.";
        }

        return null;
    }

    private static string? ValidateSingleBlocker(GameState state, int playerId, int blockerId, int attackerId)
    {
        if (!state.Combat.AttackerToDefender.TryGetValue(attackerId, out var defendingPlayerId)
            || defendingPlayerId != playerId)
        {
            return $"El atacante {attackerId} no está atacando al jugador {playerId}.";
        }

        if (!state.Cards.TryGetValue(blockerId, out var blocker)
            || blocker.CurrentZone != Zone.Battlefield
            || blocker.ControllerId != playerId)
        {
            return $"El bloqueador {blockerId} no está bajo tu control en el campo.";
        }

        if (!CardTypeHelper.IsCreature(blocker.Definition) || blocker.IsTapped)
        {
            return $"{blocker.Definition.Name} no puede bloquear.";
        }

        var attacker = state.GetCard(attackerId);
        var needsFlyingOrReach = CardCharacteristicEvaluator.HasKeyword(state, attacker, "Flying");
        var hasFlyingOrReach = CardCharacteristicEvaluator.HasKeyword(state, blocker, "Flying")
            || CardCharacteristicEvaluator.HasKeyword(state, blocker, "Reach");
        return needsFlyingOrReach && !hasFlyingOrReach
            ? $"{blocker.Definition.Name} no puede bloquear a {attacker.Definition.Name} (Flying)."
            : null;
    }

    private static string? ValidateMenace(GameState state, IReadOnlyDictionary<int, int> blockerToAttacker)
    {
        foreach (var group in blockerToAttacker.GroupBy(kvp => kvp.Value))
        {
            var attacker = state.GetCard(group.Key);
            if (CardCharacteristicEvaluator.HasKeyword(state, attacker, "Menace") && group.Count() == 1)
            {
                return $"{attacker.Definition.Name} tiene Menace y requiere al menos 2 bloqueadores.";
            }
        }

        return null;
    }
}
