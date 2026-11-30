using MtgEngine.Core.Cards;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Mana;

/// <summary>
/// Evalúa reglas contextuales (CQS) de producción de maná para tierras condicionales y de identidad Commander.
/// </summary>
internal static class LandManaConditionRules
{
    public static bool TryGetContextualTapAmount(
        GameState state,
        CardInstance card,
        ManaColor choice,
        bool allowExoticOrchardRecursion,
        out int amount)
    {
        var name = CardFaceHelper.GetName(card);
        if (name.Equals("Command Tower", StringComparison.OrdinalIgnoreCase)
            || name.Equals("Path of Ancestry", StringComparison.OrdinalIgnoreCase))
        {
            amount = IsInCommanderColorIdentity(state, card.ControllerId, choice) ? 1 : 0;
            return true;
        }

        if (name.Equals("Exotic Orchard", StringComparison.OrdinalIgnoreCase))
        {
            amount = allowExoticOrchardRecursion && CanOpponentLandProduceColor(state, card.ControllerId, choice) ? 1 : 0;
            return true;
        }

        if (name.Equals("Temple of the False God", StringComparison.OrdinalIgnoreCase))
        {
            var landCount = state.Battlefield.Count(id =>
                state.GetCard(id).ControllerId == card.ControllerId && CardFaceHelper.IsLand(state.GetCard(id)));
            amount = choice == ManaColor.Colorless && landCount >= 5 ? 2 : 0;
            return true;
        }

        if (name.Equals("Tainted Peak", StringComparison.OrdinalIgnoreCase))
        {
            amount = EvaluateTaintedPeak(state, card.ControllerId, choice);
            return true;
        }

        if (name.Equals("Thornspire Verge", StringComparison.OrdinalIgnoreCase))
        {
            amount = EvaluateThornspireVerge(state, card.ControllerId, choice);
            return true;
        }

        if (name.Equals("Nimbus Maze", StringComparison.OrdinalIgnoreCase))
        {
            amount = EvaluateNimbusMaze(state, card.ControllerId, choice);
            return true;
        }

        amount = 0;
        return false;
    }

    private static bool IsInCommanderColorIdentity(GameState state, int controllerId, ManaColor choice)
    {
        if (choice == ManaColor.Colorless) return false;
        var player = state.GetPlayer(controllerId);
        if (player.CommanderIds.Count == 0) return true;

        var symbol = ColorToSymbol(choice);
        return player.CommanderIds.Any(id =>
            state.Cards.TryGetValue(id, out var cmd)
            && cmd.Definition.ColorIdentity.Any(c => c.Equals(symbol, StringComparison.OrdinalIgnoreCase)));
    }

    private static bool CanOpponentLandProduceColor(GameState state, int controllerId, ManaColor choice)
    {
        if (choice == ManaColor.Colorless) return false;
        foreach (var permId in state.Battlefield)
        {
            var perm = state.GetCard(permId);
            if (perm.ControllerId == controllerId || !CardFaceHelper.IsLand(perm)) continue;
            if (ManaProductionRules.GetTapManaAmount(state, perm, choice, allowExoticOrchardRecursion: false) > 0)
                return true;
        }

        return false;
    }

    private static int EvaluateTaintedPeak(GameState state, int controllerId, ManaColor choice) => choice switch
    {
        ManaColor.Colorless => 1,
        ManaColor.Black or ManaColor.Red => ControlsLandSubtype(state, controllerId, "Swamp") ? 1 : 0,
        _ => 0
    };

    private static int EvaluateThornspireVerge(GameState state, int controllerId, ManaColor choice) => choice switch
    {
        ManaColor.Red => 1,
        ManaColor.Green => ControlsLandSubtype(state, controllerId, "Mountain")
            || ControlsLandSubtype(state, controllerId, "Forest") ? 1 : 0,
        _ => 0
    };

    private static int EvaluateNimbusMaze(GameState state, int controllerId, ManaColor choice) => choice switch
    {
        ManaColor.Colorless => 1,
        ManaColor.White => ControlsLandSubtype(state, controllerId, "Island") ? 1 : 0,
        ManaColor.Blue => ControlsLandSubtype(state, controllerId, "Plains") ? 1 : 0,
        _ => 0
    };

    private static bool ControlsLandSubtype(GameState state, int controllerId, string subtype) =>
        state.Battlefield.Any(id =>
        {
            var perm = state.GetCard(id);
            return perm.ControllerId == controllerId
                && CardCharacteristicEvaluator.GetEffectiveSubtypes(state, perm)
                    .Any(st => st.Equals(subtype, StringComparison.OrdinalIgnoreCase));
        });

    private static string ColorToSymbol(ManaColor color) => color switch
    {
        ManaColor.White => "W",
        ManaColor.Blue => "U",
        ManaColor.Black => "B",
        ManaColor.Red => "R",
        ManaColor.Green => "G",
        _ => string.Empty
    };
}
