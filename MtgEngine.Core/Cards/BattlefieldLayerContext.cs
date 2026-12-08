using MtgEngine.Core.State;

namespace MtgEngine.Core.Cards;

/// <summary>
/// Instantánea inmutable de efectos continuos activos en el campo de batalla (CQS, 1 pasada).
/// </summary>
public sealed class BattlefieldLayerContext
{
    private sealed record StaticBuffDefinition(
        int PowerDelta,
        int ToughnessDelta,
        string[] Keywords,
        bool AttackingOnly = false,
        bool ControllerTurnOnly = false);

    private static readonly Dictionary<string, StaticBuffDefinition> StaticBuffRegistry = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Asceticism"] = new(0, 0, ["Hexproof"]),
        ["Garruk's Uprising"] = new(0, 0, ["Trample"]),
        ["Berserkers' Onslaught"] = new(0, 0, ["Double Strike"], AttackingOnly: true),
        ["Street Riot"] = new(1, 0, ["Trample"], ControllerTurnOnly: true)
    };

    private static readonly HashSet<string> ActiveTurnArtifactEnchantmentAnimators = new(StringComparer.OrdinalIgnoreCase)
    {
        "Bello, Bard of the Brambles"
    };

    private static readonly HashSet<string> EveryBasicLandTypeGrantors = new(StringComparer.OrdinalIgnoreCase)
    {
        "Dryad of the Ilysian Grove",
        "Prismatic Omen"
    };

    private BattlefieldLayerContext(
        int activePlayerId,
        bool grantsSwampGlobally,
        bool grantsForestGlobally,
        HashSet<int> basicLandGrantorControllers,
        HashSet<int> activeBelloControllers,
        HashSet<int> foodGrantingYgraIds,
        IReadOnlyList<StaticBuffEffect> staticBuffs)
    {
        ActivePlayerId = activePlayerId;
        GrantsSwampGlobally = grantsSwampGlobally;
        GrantsForestGlobally = grantsForestGlobally;
        BasicLandGrantorControllers = basicLandGrantorControllers;
        ActiveBelloControllers = activeBelloControllers;
        FoodGrantingYgraIds = foodGrantingYgraIds;
        StaticBuffs = staticBuffs;
    }

    public int ActivePlayerId { get; }
    public bool GrantsSwampGlobally { get; }
    public bool GrantsForestGlobally { get; }
    public HashSet<int> BasicLandGrantorControllers { get; }
    public HashSet<int> ActiveBelloControllers { get; }
    public HashSet<int> FoodGrantingYgraIds { get; }
    public IReadOnlyList<StaticBuffEffect> StaticBuffs { get; }

    public static BattlefieldLayerContext Create(GameState state)
    {
        var activePlayerId = state.Players[state.ActivePlayerIndex].PlayerId;
        var grantsSwamp = false;
        var grantsForest = false;
        var basicGrantors = new HashSet<int>();
        var belloControllers = new HashSet<int>();
        var foodGrantingYgraIds = new HashSet<int>();
        var buffs = new List<StaticBuffEffect>();

        foreach (var id in state.Battlefield)
        {
            var perm = state.GetCard(id);
            var def = perm.Definition;
            if (Matches(def, "Urborg, Tomb of Yawgmoth", "Each land is a Swamp in addition to its other land types.")) grantsSwamp = true;
            if (Matches(def, "Yavimaya, Cradle of Growth", "Each land is a Forest in addition to its other land types.")) grantsForest = true;
            if (IsEveryBasicLandTypeGrantor(def)) basicGrantors.Add(perm.ControllerId);
            if (perm.ControllerId == activePlayerId && ActiveTurnArtifactEnchantmentAnimators.Contains(def.Name))
                belloControllers.Add(perm.ControllerId);
            if (def.Name.Equals("Ygra, Eater of All", StringComparison.OrdinalIgnoreCase))
                foodGrantingYgraIds.Add(perm.InstanceId);
            CollectStaticBuff(def, perm.ControllerId, activePlayerId, buffs);
        }

        return new(activePlayerId, grantsSwamp, grantsForest, basicGrantors, belloControllers, foodGrantingYgraIds, buffs);
    }

    private static void CollectStaticBuff(CardDefinition def, int controllerId, int activePlayerId, List<StaticBuffEffect> buffs)
    {
        if (!StaticBuffRegistry.TryGetValue(def.Name, out var rule)) return;
        if (rule.ControllerTurnOnly && controllerId != activePlayerId) return;
        buffs.Add(new(controllerId, rule.PowerDelta, rule.ToughnessDelta, rule.Keywords, rule.AttackingOnly));
    }

    private static bool IsEveryBasicLandTypeGrantor(CardDefinition def) =>
        EveryBasicLandTypeGrantors.Contains(def.Name)
        || def.OracleText.Contains("Lands you control are every basic land type in addition to their other types.", StringComparison.OrdinalIgnoreCase);

    private static bool Matches(CardDefinition def, string cardName, string oracleClause) =>
        def.Name.Equals(cardName, StringComparison.OrdinalIgnoreCase)
        || def.OracleText.Contains(oracleClause, StringComparison.OrdinalIgnoreCase);
}

public sealed record StaticBuffEffect(
    int ControllerId,
    int PowerDelta,
    int ToughnessDelta,
    string[] Keywords,
    bool AttackingOnly);
