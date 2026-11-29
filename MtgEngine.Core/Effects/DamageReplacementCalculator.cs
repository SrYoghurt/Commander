using MtgEngine.Core.Cards;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Calcula reemplazos de daño activos en mesa según CR 616.1 (multiplicadores antes que aditivos).
/// </summary>
public static class DamageReplacementCalculator
{
    public static int ComputeModifiedDamage(
        GameState state,
        CardInstance? source,
        int targetControllerOrPlayerId,
        int baseAmount,
        bool isCombatDamage)
    {
        if (baseAmount <= 0 || source is null)
        {
            return baseAmount;
        }

        var sourceControllerId = source.ControllerId;
        var isOpponentSide = targetControllerOrPlayerId != sourceControllerId;
        var isCreatureSource = CardCharacteristicEvaluator.IsCreature(state, source);
        var isRedSource = IsRedCard(source.Definition);

        var multiplier = 1;
        var additive = 0;

        foreach (var permanentId in state.Battlefield)
        {
            var perm = state.GetCard(permanentId);
            if (perm.ControllerId != sourceControllerId)
            {
                continue;
            }

            var name = CardFaceHelper.GetName(perm);
            if (name.Equals("City on Fire", StringComparison.OrdinalIgnoreCase)) multiplier *= 3;
            else if (name.Equals("Gratuitous Violence", StringComparison.OrdinalIgnoreCase) && isCreatureSource) multiplier *= 2;
            else if (name.Equals("Solphim, Mayhem Dominus", StringComparison.OrdinalIgnoreCase) && !isCombatDamage && isOpponentSide) multiplier *= 2;
            else if (name.Equals("Torbran, Thane of Red Fell", StringComparison.OrdinalIgnoreCase) && isRedSource && isOpponentSide) additive += 2;
        }

        // CR 616.1: el jugador afectado ordena reemplazos; multiplicadores antes que aditivos minimizan el daño recibido.
        return (baseAmount * multiplier) + additive;
    }

    public static bool IsRedCard(CardDefinition definition) =>
        definition.ManaCost.Contains("{R}", StringComparison.OrdinalIgnoreCase)
        || definition.ManaCost.Contains("R}", StringComparison.OrdinalIgnoreCase)
        || definition.ColorIdentity.Any(c => c.Equals("R", StringComparison.OrdinalIgnoreCase));
}
