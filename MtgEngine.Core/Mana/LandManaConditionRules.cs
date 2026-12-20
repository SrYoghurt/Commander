using MtgEngine.Core.Cards;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Mana;

/// <summary>
/// Evalúa reglas contextuales (CQS) de producción de maná para tierras condicionales y de identidad Commander
/// mediante tabla de despacho declarativa.
/// </summary>
internal static class LandManaConditionRules
{
    private delegate int ContextualTapRule(GameState state, CardInstance card, ManaColor choice, bool allowRecursion);

    private static readonly Dictionary<string, ContextualTapRule> Rules = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Command Tower"] = (s, c, ch, _) => IsInCommanderColorIdentity(s, c.ControllerId, ch) ? 1 : 0,
        ["Arcane Signet"] = (s, c, ch, _) => IsInCommanderColorIdentity(s, c.ControllerId, ch) ? 1 : 0,
        ["Path of Ancestry"] = (s, c, ch, _) => IsInCommanderColorIdentity(s, c.ControllerId, ch) ? 1 : 0,
        ["Exotic Orchard"] = (s, c, ch, allow) => allow && CanOpponentLandProduceColor(s, c.ControllerId, ch) ? 1 : 0,
        ["Fellwar Stone"] = (s, c, ch, allow) => allow && CanOpponentLandProduceColor(s, c.ControllerId, ch) ? 1 : 0,
        ["Mox Amber"] = (s, c, ch, _) => EvaluateMoxAmber(s, c.ControllerId, ch),
        ["Temple of the False God"] = (s, c, ch, _) => ch == ManaColor.Colorless && CountControlledLands(s, c.ControllerId) >= 5 ? 2 : 0,
        ["Tainted Peak"] = (s, c, ch, _) => EvaluateTaintedPeak(s, c.ControllerId, ch),
        ["Tainted Wood"] = (s, c, ch, _) => EvaluateTaintedWood(s, c.ControllerId, ch),
        ["Thornspire Verge"] = (s, c, ch, _) => EvaluateThornspireVerge(s, c.ControllerId, ch),
        ["Nimbus Maze"] = (s, c, ch, _) => EvaluateNimbusMaze(s, c.ControllerId, ch),
        ["Reflecting Pool"] = (s, c, ch, allow) => allow && CanOwnLandProduceColor(s, c, ch) ? 1 : 0,
        ["Spire of Industry"] = (s, c, ch, _) => EvaluateSpireOfIndustry(s, c.ControllerId, ch),
        ["Plaza of Heroes"] = (s, c, ch, _) => EvaluatePlazaOfHeroes(s, c.ControllerId, ch),
        ["Gleaming Bastion"] = (s, c, ch, _) => EvaluateEnteredOrBasicLand(s, c, ch, ManaColor.White, ManaColor.Blue),
        ["Hidden Lair"] = (s, c, ch, _) => EvaluateEnteredOrBasicLand(s, c, ch, ManaColor.Blue, ManaColor.Black)
    };

    private static readonly HashSet<string> AnyColorLandFixers = new(StringComparer.OrdinalIgnoreCase)
    {
        "Chromatic Lantern"
    };

    public static bool ControlsAnyColorLandFixer(GameState state, int controllerId) =>
        state.Battlefield.Any(id =>
        {
            var perm = state.GetCard(id);
            return perm.ControllerId == controllerId && AnyColorLandFixers.Contains(CardFaceHelper.GetName(perm));
        });

    public static bool TryGetContextualTapAmount(
        GameState state,
        CardInstance card,
        ManaColor choice,
        bool allowExoticOrchardRecursion,
        out int amount)
    {
        if (!Rules.TryGetValue(CardFaceHelper.GetName(card), out var rule))
        {
            amount = 0;
            return false;
        }

        amount = rule(state, card, choice, allowExoticOrchardRecursion);
        return true;
    }

    private static int CountControlledLands(GameState state, int controllerId) =>
        state.Battlefield.Count(id =>
        {
            var perm = state.GetCard(id);
            return perm.ControllerId == controllerId && CardFaceHelper.IsLand(perm);
        });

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
            {
                return true;
            }
        }

        return false;
    }

    private static int EvaluateTaintedPeak(GameState state, int controllerId, ManaColor choice) => choice switch
    {
        ManaColor.Colorless => 1,
        ManaColor.Black or ManaColor.Red => ControlsLandSubtype(state, controllerId, "Swamp") ? 1 : 0,
        _ => 0
    };

    private static int EvaluateTaintedWood(GameState state, int controllerId, ManaColor choice) => choice switch
    {
        ManaColor.Colorless => 1,
        ManaColor.Black or ManaColor.Green => ControlsLandSubtype(state, controllerId, "Swamp") ? 1 : 0,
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

    private static bool CanOwnLandProduceColor(GameState state, CardInstance pool, ManaColor choice)
    {
        foreach (var permId in state.Battlefield)
        {
            if (permId == pool.InstanceId) continue;
            var perm = state.GetCard(permId);
            if (perm.ControllerId != pool.ControllerId || !CardFaceHelper.IsLand(perm)) continue;
            if (ManaProductionRules.GetTapManaAmount(state, perm, choice, allowExoticOrchardRecursion: false) > 0)
                return true;
        }
        return false;
    }

    private static int EvaluateSpireOfIndustry(GameState state, int controllerId, ManaColor choice)
    {
        if (choice == ManaColor.Colorless) return 1;
        return state.Battlefield.Any(id => state.GetCard(id).ControllerId == controllerId && CardFaceHelper.HasType(state.GetCard(id), "Artifact")) ? 1 : 0;
    }

    private static int EvaluatePlazaOfHeroes(GameState state, int controllerId, ManaColor choice)
    {
        if (choice == ManaColor.Colorless) return 1;
        var symbol = ColorToSymbol(choice);
        if (string.IsNullOrEmpty(symbol)) return 0;
        return state.Battlefield.Any(id =>
        {
            var perm = state.GetCard(id);
            return perm.ControllerId == controllerId
                && CardTypeHelper.IsLegendary(perm.Definition)
                && CardTypeHelper.HasColor(perm.Definition, symbol);
        }) ? 1 : 0;
    }

    private static int EvaluateEnteredOrBasicLand(GameState state, CardInstance land, ManaColor choice, ManaColor first, ManaColor second)
    {
        if (choice == ManaColor.Colorless) return 1;
        if (choice != first && choice != second) return 0;
        if (land.EnteredBattlefieldTurnNumber == state.TurnNumber) return 1;
        return state.Battlefield.Any(id =>
        {
            var perm = state.GetCard(id);
            return perm.ControllerId == land.ControllerId && CardFaceHelper.IsLand(perm)
                && CardFaceHelper.GetSupertypes(perm).Any(s => s.Equals("Basic", StringComparison.OrdinalIgnoreCase));
        }) ? 1 : 0;
    }

    private static bool ControlsLandSubtype(GameState state, int controllerId, string subtype) =>
        state.Battlefield.Any(id =>
        {
            var perm = state.GetCard(id);
            return perm.ControllerId == controllerId
                && CardCharacteristicEvaluator.GetEffectiveSubtypes(state, perm)
                    .Any(st => st.Equals(subtype, StringComparison.OrdinalIgnoreCase));
        });

    private static int EvaluateMoxAmber(GameState state, int controllerId, ManaColor choice)
    {
        var symbol = ColorToSymbol(choice);
        if (string.IsNullOrEmpty(symbol)) return 0;
        foreach (var permId in state.Battlefield)
        {
            var perm = state.GetCard(permId);
            if (perm.ControllerId != controllerId) continue;
            var isLegendaryCreature = CardTypeHelper.IsLegendary(perm.Definition) && CardCharacteristicEvaluator.IsCreature(state, perm);
            var isPlaneswalker = CardFaceHelper.IsPlaneswalker(perm);
            if ((isLegendaryCreature || isPlaneswalker) && CardTypeHelper.HasColor(perm.Definition, symbol))
                return 1;
        }

        return 0;
    }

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
