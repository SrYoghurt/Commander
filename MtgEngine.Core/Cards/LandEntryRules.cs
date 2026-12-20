using MtgEngine.Core.State;

namespace MtgEngine.Core.Cards;

/// <summary>
/// Evalúa reglas puras (CQS) de entrada girada o pago de vida opcional para tierras (Shocklands, Checklands, etc.).
/// </summary>
public static class LandEntryRules
{
    public const int ShocklandLifeCost = 2;

    private static readonly Dictionary<string, int> ExtraLandDropBonuses = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Azusa, Lost but Seeking"] = 2,
        ["Exploration"] = 1,
        ["Dryad of the Ilysian Grove"] = 1,
        ["Icetill Explorer"] = 1,
        ["Oracle of Mul Daya"] = 1,
        ["The Gitrog Monster"] = 1
    };

    private static readonly HashSet<string> UntapOverrideCards = new(StringComparer.OrdinalIgnoreCase)
    {
        "Spelunking",
        "Horizon Explorer"
    };

    public static int GetEffectiveMaxLandsPerTurn(GameState state, PlayerState player)
    {
        var extra = 0;
        foreach (var permId in state.Battlefield)
        {
            var perm = state.GetCard(permId);
            if (perm.ControllerId != player.PlayerId) continue;
            if (ExtraLandDropBonuses.TryGetValue(perm.Definition.Name, out var bonus)) extra += bonus;
            extra += Effects.StationRules.GetExtraLandDropBonus(perm);
        }

        return player.MaxLandsPerTurn + player.BonusLandsThisTurn + extra;
    }

    public static bool IsShockland(CardDefinition definition) =>
        !string.IsNullOrWhiteSpace(definition.OracleText)
        && definition.OracleText.Contains("As this land enters, you may pay 2 life. If you don't, it enters tapped.", StringComparison.OrdinalIgnoreCase);

    public static bool ShouldEnterTapped(
        GameState state,
        PlayerState controller,
        CardDefinition definition,
        bool payLifeToEnterUntapped) =>
        ShouldEnterTapped(state, controller, definition.OracleText, payLifeToEnterUntapped, IsShockland(definition), null);

    public static bool ShouldEnterTapped(
        GameState state,
        PlayerState controller,
        CardInstance card,
        bool payLifeToEnterUntapped) =>
        ShouldEnterTapped(state, controller, CardFaceHelper.GetOracleText(card), payLifeToEnterUntapped, !card.IsTransformed && IsShockland(card.Definition), card.InstanceId);

    private static bool ShouldEnterTapped(
        GameState state,
        PlayerState controller,
        string oracleText,
        bool payLifeToEnterUntapped,
        bool isShockland,
        int? enteringCardId)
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

        return EvaluateConditionalTapped(state, controller, oracleText, enteringCardId);
    }

    public static bool HasUntapOverrideOnBattlefield(GameState state, int controllerId) =>
        state.Battlefield.Any(id =>
        {
            var perm = state.GetCard(id);
            return perm.ControllerId == controllerId && UntapOverrideCards.Contains(perm.Definition.Name);
        });

    private static bool HasStandaloneTappedLine(string oracleText) =>
        oracleText
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Any(line =>
            {
                var trimmed = line.Trim();
                if (trimmed.Contains("If you don't", StringComparison.OrdinalIgnoreCase)
                    || trimmed.Contains("unless", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                return trimmed.Equals("This land enters tapped.", StringComparison.OrdinalIgnoreCase)
                    || trimmed.EndsWith("enters tapped.", StringComparison.OrdinalIgnoreCase);
            });

    private static bool EvaluateConditionalTapped(GameState state, PlayerState controller, string oracleText, int? enteringCardId)
    {
        if (oracleText.Contains("unless you have two or more opponents", StringComparison.OrdinalIgnoreCase))
            return state.Players.Count(p => p.PlayerId != controller.PlayerId && !p.HasLost) < 2;
        if (oracleText.Contains("unless you control two or more basic lands", StringComparison.OrdinalIgnoreCase))
            return CountControlledLands(state, controller.PlayerId, basicOnly: true, enteringCardId) < 2;
        if (oracleText.Contains("unless you control two or more other lands", StringComparison.OrdinalIgnoreCase))
            return CountControlledLands(state, controller.PlayerId, basicOnly: false, enteringCardId) < 2;
        if (oracleText.Contains("unless you control two or fewer other lands", StringComparison.OrdinalIgnoreCase))
            return CountControlledLands(state, controller.PlayerId, basicOnly: false, enteringCardId) > 2;
        if (oracleText.Contains("unless it's your first, second, or third turn of the game", StringComparison.OrdinalIgnoreCase))
            return controller.TurnsTaken > 3;
        if (oracleText.Contains("unless your opponents control eight or more lands", StringComparison.OrdinalIgnoreCase))
            return state.Battlefield.Count(id => state.GetCard(id).ControllerId != controller.PlayerId && CardFaceHelper.IsLand(state.GetCard(id))) < 8;
        if (oracleText.Contains("unless you control a legendary creature", StringComparison.OrdinalIgnoreCase))
            return !ControlsLegendaryCreature(state, controller.PlayerId);
        if (TryEvaluateRevealHandTapped(state, controller, oracleText, enteringCardId, out var revealTapped))
            return revealTapped;

        return EvaluateSubtypeConditionalTapped(state, controller.PlayerId, oracleText, enteringCardId);
    }

    private static bool TryEvaluateRevealHandTapped(
        GameState state, PlayerState controller, string oracleText, int? enteringCardId, out bool entersTapped)
    {
        if (oracleText.Contains("reveal a Swamp or Mountain card from your hand", StringComparison.OrdinalIgnoreCase))
        { entersTapped = !HasSubtypeCardInHand(state, controller, enteringCardId, "Swamp", "Mountain"); return true; }
        if (oracleText.Contains("reveal a Swamp or Forest card from your hand", StringComparison.OrdinalIgnoreCase))
        { entersTapped = !HasSubtypeCardInHand(state, controller, enteringCardId, "Swamp", "Forest"); return true; }
        if (oracleText.Contains("reveal a Mountain or Forest card from your hand", StringComparison.OrdinalIgnoreCase))
        { entersTapped = !HasSubtypeCardInHand(state, controller, enteringCardId, "Mountain", "Forest"); return true; }
        if (oracleText.Contains("reveal a Plains or Island card from your hand", StringComparison.OrdinalIgnoreCase))
        { entersTapped = !HasSubtypeCardInHand(state, controller, enteringCardId, "Plains", "Island"); return true; }
        if (oracleText.Contains("reveal an Island or Swamp card from your hand", StringComparison.OrdinalIgnoreCase))
        { entersTapped = !HasSubtypeCardInHand(state, controller, enteringCardId, "Island", "Swamp"); return true; }
        if (oracleText.Contains("reveal a Plains or Swamp card from your hand", StringComparison.OrdinalIgnoreCase))
        { entersTapped = !HasSubtypeCardInHand(state, controller, enteringCardId, "Plains", "Swamp"); return true; }
        if (oracleText.Contains("reveal an Island or Mountain card from your hand", StringComparison.OrdinalIgnoreCase))
        { entersTapped = !HasSubtypeCardInHand(state, controller, enteringCardId, "Island", "Mountain"); return true; }
        if (oracleText.Contains("reveal a Soldier card from your hand", StringComparison.OrdinalIgnoreCase))
        {
            entersTapped = !HasSubtypeCardInHand(state, controller, enteringCardId, "Soldier")
                && !ControlsSubtypePermanent(state, controller.PlayerId, "Soldier", enteringCardId);
            return true;
        }

        entersTapped = false;
        return false;
    }

    private static bool EvaluateSubtypeConditionalTapped(GameState state, int controllerId, string oracleText, int? enteringCardId)
    {
        if (oracleText.Contains("unless you control three or more other Islands", StringComparison.OrdinalIgnoreCase))
            return CountControlledLandSubtype(state, controllerId, "Island", enteringCardId) < 3;
        if (oracleText.Contains("unless you control a Swamp or a Mountain", StringComparison.OrdinalIgnoreCase))
            return !ControlsAnySubtype(state, controllerId, "Swamp", "Mountain", enteringCardId);
        if (oracleText.Contains("unless you control a Swamp or a Forest", StringComparison.OrdinalIgnoreCase))
            return !ControlsAnySubtype(state, controllerId, "Swamp", "Forest", enteringCardId);
        if (oracleText.Contains("unless you control a Mountain or a Forest", StringComparison.OrdinalIgnoreCase))
            return !ControlsAnySubtype(state, controllerId, "Mountain", "Forest", enteringCardId);
        if (oracleText.Contains("unless you control a Plains or an Island", StringComparison.OrdinalIgnoreCase))
            return !ControlsAnySubtype(state, controllerId, "Plains", "Island", enteringCardId);
        if (oracleText.Contains("unless you control a Mountain or a Plains", StringComparison.OrdinalIgnoreCase))
            return !ControlsAnySubtype(state, controllerId, "Mountain", "Plains", enteringCardId);
        if (oracleText.Contains("unless you control an Island or a Swamp", StringComparison.OrdinalIgnoreCase))
            return !ControlsAnySubtype(state, controllerId, "Island", "Swamp", enteringCardId);
        if (oracleText.Contains("unless you control a Plains or a Swamp", StringComparison.OrdinalIgnoreCase))
            return !ControlsAnySubtype(state, controllerId, "Plains", "Swamp", enteringCardId);
        if (oracleText.Contains("unless you control an Island or a Mountain", StringComparison.OrdinalIgnoreCase))
            return !ControlsAnySubtype(state, controllerId, "Island", "Mountain", enteringCardId);
        if (oracleText.Contains("unless you control an Island", StringComparison.OrdinalIgnoreCase))
            return CountControlledLandSubtype(state, controllerId, "Island", enteringCardId) == 0;
        if (oracleText.Contains("unless you control a Forest", StringComparison.OrdinalIgnoreCase))
            return CountControlledLandSubtype(state, controllerId, "Forest", enteringCardId) == 0;

        return false;
    }

    private static int CountControlledLands(GameState state, int controllerId, bool basicOnly, int? excludeId) =>
        state.Battlefield.Count(id =>
        {
            if (excludeId.HasValue && id == excludeId.Value) return false;
            var card = state.GetCard(id);
            if (card.ControllerId != controllerId || !CardFaceHelper.IsLand(card)) return false;
            return !basicOnly || CardFaceHelper.GetSupertypes(card).Any(s => s.Equals("Basic", StringComparison.OrdinalIgnoreCase));
        });

    private static int CountControlledLandSubtype(GameState state, int controllerId, string subtype, int? excludeId) =>
        state.Battlefield.Count(id =>
        {
            if (excludeId.HasValue && id == excludeId.Value) return false;
            var card = state.GetCard(id);
            return card.ControllerId == controllerId
                && CardCharacteristicEvaluator.GetEffectiveSubtypes(state, card)
                    .Any(st => st.Equals(subtype, StringComparison.OrdinalIgnoreCase));
        });

    private static bool ControlsAnySubtype(GameState state, int controllerId, string first, string second, int? excludeId) =>
        CountControlledLandSubtype(state, controllerId, first, excludeId) > 0
        || CountControlledLandSubtype(state, controllerId, second, excludeId) > 0;

    private static bool HasSubtypeCardInHand(GameState state, PlayerState controller, int? excludeId, params string[] subtypes) =>
        controller.Hand.Any(id =>
            (!excludeId.HasValue || id != excludeId.Value)
            && state.GetCard(id).Definition.Subtypes.Any(st => subtypes.Contains(st, StringComparer.OrdinalIgnoreCase)));

    private static bool ControlsSubtypePermanent(GameState state, int controllerId, string subtype, int? excludeId) =>
        state.Battlefield.Any(id =>
            (!excludeId.HasValue || id != excludeId.Value)
            && state.GetCard(id).ControllerId == controllerId
            && CardCharacteristicEvaluator.GetEffectiveSubtypes(state, state.GetCard(id))
                .Any(st => st.Equals(subtype, StringComparison.OrdinalIgnoreCase)));

    private static bool ControlsLegendaryCreature(GameState state, int controllerId) =>
        state.Battlefield.Any(id =>
        {
            var card = state.GetCard(id);
            return card.ControllerId == controllerId
                && CardTypeHelper.IsCreature(card.Definition)
                && CardTypeHelper.IsLegendary(card.Definition);
        });
}
