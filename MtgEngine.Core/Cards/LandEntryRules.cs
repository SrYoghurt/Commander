using MtgEngine.Core.State;

namespace MtgEngine.Core.Cards;

/// <summary>
/// Evalúa reglas puras (CQS) de entrada girada o pago de vida opcional para tierras (Shocklands, Checklands, etc.).
/// </summary>
public static class LandEntryRules
{
    public const int ShocklandLifeCost = 2;

    public static int GetEffectiveMaxLandsPerTurn(GameState state, PlayerState player)
    {
        var extra = 0;
        foreach (var permId in state.Battlefield)
        {
            var perm = state.GetCard(permId);
            if (perm.ControllerId != player.PlayerId)
            {
                continue;
            }

            var name = perm.Definition.Name;
            if (name.Equals("Azusa, Lost but Seeking", StringComparison.OrdinalIgnoreCase))
            {
                extra += 2;
            }
            else if (IsPlusOneLandDropPermanent(name))
            {
                extra += 1;
            }
        }

        return player.MaxLandsPerTurn + player.BonusLandsThisTurn + extra;
    }

    private static bool IsPlusOneLandDropPermanent(string name) =>
        name.Equals("Exploration", StringComparison.OrdinalIgnoreCase)
        || name.Equals("Dryad of the Ilysian Grove", StringComparison.OrdinalIgnoreCase)
        || name.Equals("Icetill Explorer", StringComparison.OrdinalIgnoreCase)
        || name.Equals("Oracle of Mul Daya", StringComparison.OrdinalIgnoreCase)
        || name.Equals("The Gitrog Monster", StringComparison.OrdinalIgnoreCase);

    public static bool IsShockland(CardDefinition definition) =>
        !string.IsNullOrWhiteSpace(definition.OracleText)
        && definition.OracleText.Contains("As this land enters, you may pay 2 life. If you don't, it enters tapped.", StringComparison.OrdinalIgnoreCase);

    public static bool ShouldEnterTapped(
        GameState state,
        PlayerState controller,
        CardDefinition definition,
        bool payLifeToEnterUntapped) =>
        ShouldEnterTapped(state, controller, definition.OracleText, payLifeToEnterUntapped, IsShockland(definition));

    public static bool ShouldEnterTapped(
        GameState state,
        PlayerState controller,
        CardInstance card,
        bool payLifeToEnterUntapped) =>
        ShouldEnterTapped(state, controller, CardFaceHelper.GetOracleText(card), payLifeToEnterUntapped, !card.IsTransformed && IsShockland(card.Definition));

    private static bool ShouldEnterTapped(
        GameState state,
        PlayerState controller,
        string oracleText,
        bool payLifeToEnterUntapped,
        bool isShockland)
    {
        if (HasUntapOverrideOnBattlefield(state, controller.PlayerId))
        {
            return false;
        }

        if (isShockland)
        {
            return !payLifeToEnterUntapped;
        }

        if (string.IsNullOrWhiteSpace(oracleText))
        {
            return false;
        }

        if (HasStandaloneTappedLine(oracleText))
        {
            return true;
        }

        return EvaluateConditionalTapped(state, controller, oracleText);
    }

    private static bool HasUntapOverrideOnBattlefield(GameState state, int controllerId) =>
        state.Battlefield.Any(id =>
        {
            var perm = state.GetCard(id);
            return perm.ControllerId == controllerId
                && (perm.Definition.Name.Equals("Spelunking", StringComparison.OrdinalIgnoreCase)
                    || perm.Definition.Name.Equals("Horizon Explorer", StringComparison.OrdinalIgnoreCase));
        });

    private static bool HasStandaloneTappedLine(string oracleText) =>
        oracleText
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Any(line =>
            {
                var trimmed = line.Trim();
                return trimmed.Equals("This land enters tapped.", StringComparison.OrdinalIgnoreCase)
                    || trimmed.EndsWith("enters tapped.", StringComparison.OrdinalIgnoreCase);
            });

    private static bool EvaluateConditionalTapped(GameState state, PlayerState controller, string oracleText)
    {
        if (oracleText.Contains("unless you have two or more opponents", StringComparison.OrdinalIgnoreCase))
        {
            var aliveOpponents = state.Players.Count(p => p.PlayerId != controller.PlayerId && !p.HasLost);
            return aliveOpponents < 2;
        }

        if (oracleText.Contains("unless you control two or more basic lands", StringComparison.OrdinalIgnoreCase))
        {
            return CountControlledLands(state, controller.PlayerId, basicOnly: true) < 2;
        }

        if (oracleText.Contains("unless you control two or more other lands", StringComparison.OrdinalIgnoreCase))
        {
            return CountControlledLands(state, controller.PlayerId, basicOnly: false) < 2;
        }

        if (oracleText.Contains("unless you control two or fewer other lands", StringComparison.OrdinalIgnoreCase))
        {
            return CountControlledLands(state, controller.PlayerId, basicOnly: false) > 2;
        }

        if (oracleText.Contains("unless you control a legendary creature", StringComparison.OrdinalIgnoreCase))
        {
            return !ControlsLegendaryCreature(state, controller.PlayerId);
        }

        return EvaluateSubtypeConditionalTapped(state, controller.PlayerId, oracleText);
    }

    private static bool EvaluateSubtypeConditionalTapped(GameState state, int controllerId, string oracleText)
    {
        if (oracleText.Contains("unless you control three or more other Islands", StringComparison.OrdinalIgnoreCase))
        {
            return CountControlledLandSubtype(state, controllerId, "Island") < 3;
        }

        if (oracleText.Contains("unless you control an Island", StringComparison.OrdinalIgnoreCase))
        {
            return CountControlledLandSubtype(state, controllerId, "Island") == 0;
        }

        if (oracleText.Contains("unless you control a Forest", StringComparison.OrdinalIgnoreCase))
        {
            return CountControlledLandSubtype(state, controllerId, "Forest") == 0;
        }

        if (oracleText.Contains("unless you control a Swamp or a Mountain", StringComparison.OrdinalIgnoreCase))
        {
            return !ControlsAnySubtype(state, controllerId, "Swamp", "Mountain");
        }

        if (oracleText.Contains("unless you control a Plains or an Island", StringComparison.OrdinalIgnoreCase))
        {
            return !ControlsAnySubtype(state, controllerId, "Plains", "Island");
        }

        return false;
    }

    private static int CountControlledLands(GameState state, int controllerId, bool basicOnly) =>
        state.Battlefield.Count(id =>
        {
            var card = state.GetCard(id);
            if (card.ControllerId != controllerId || !CardFaceHelper.IsLand(card))
            {
                return false;
            }

            return !basicOnly || CardFaceHelper.GetSupertypes(card).Any(s => s.Equals("Basic", StringComparison.OrdinalIgnoreCase));
        });

    private static int CountControlledLandSubtype(GameState state, int controllerId, string subtype) =>
        state.Battlefield.Count(id =>
        {
            var card = state.GetCard(id);
            return card.ControllerId == controllerId
                && CardCharacteristicEvaluator.GetEffectiveSubtypes(state, card)
                    .Any(st => st.Equals(subtype, StringComparison.OrdinalIgnoreCase));
        });

    private static bool ControlsAnySubtype(GameState state, int controllerId, string first, string second) =>
        CountControlledLandSubtype(state, controllerId, first) > 0
        || CountControlledLandSubtype(state, controllerId, second) > 0;

    private static bool ControlsLegendaryCreature(GameState state, int controllerId) =>
        state.Battlefield.Any(id =>
        {
            var card = state.GetCard(id);
            return card.ControllerId == controllerId
                && CardTypeHelper.IsCreature(card.Definition)
                && CardTypeHelper.IsLegendary(card.Definition);
        });
}
