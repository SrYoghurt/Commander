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
        IReadOnlyList<int> swampGrantorIds,
        IReadOnlyList<int> forestGrantorIds,
        IReadOnlyList<(int SourceId, int ControllerId)> basicLandGrantors,
        IReadOnlyList<(int SourceId, int ControllerId)> activeBelloSources,
        HashSet<int> foodGrantingYgraIds,
        IReadOnlyList<StaticBuffEffect> staticBuffs)
    {
        ActivePlayerId = activePlayerId;
        SwampGrantorIds = swampGrantorIds;
        ForestGrantorIds = forestGrantorIds;
        BasicLandGrantors = basicLandGrantors;
        ActiveBelloSources = activeBelloSources;
        BasicLandGrantorControllers = basicLandGrantors.Select(x => x.ControllerId).ToHashSet();
        ActiveBelloControllers = activeBelloSources.Select(x => x.ControllerId).ToHashSet();
        FoodGrantingYgraIds = foodGrantingYgraIds;
        StaticBuffs = staticBuffs;
    }

    public int ActivePlayerId { get; }
    public IReadOnlyList<int> SwampGrantorIds { get; }
    public IReadOnlyList<int> ForestGrantorIds { get; }
    public IReadOnlyList<(int SourceId, int ControllerId)> BasicLandGrantors { get; }
    public IReadOnlyList<(int SourceId, int ControllerId)> ActiveBelloSources { get; }
    public bool GrantsSwampGlobally => SwampGrantorIds.Count > 0;
    public bool GrantsForestGlobally => ForestGrantorIds.Count > 0;
    public HashSet<int> BasicLandGrantorControllers { get; }
    public HashSet<int> ActiveBelloControllers { get; }
    public HashSet<int> FoodGrantingYgraIds { get; }
    public IReadOnlyList<StaticBuffEffect> StaticBuffs { get; }

    public static BattlefieldLayerContext Create(GameState state)
    {
        var activePlayerId = state.Players[state.ActivePlayerIndex].PlayerId;
        var swampGrantors = new List<int>();
        var forestGrantors = new List<int>();
        var basicGrantors = new List<(int SourceId, int ControllerId)>();
        var belloSources = new List<(int SourceId, int ControllerId)>();
        var foodGrantingYgraIds = new HashSet<int>();
        var buffs = new List<StaticBuffEffect>();

        foreach (var id in state.Battlefield)
        {
            var perm = state.GetCard(id);
            var def = perm.Definition;
            if (Matches(def, "Urborg, Tomb of Yawgmoth", "Each land is a Swamp in addition to its other land types.")) swampGrantors.Add(perm.InstanceId);
            if (Matches(def, "Yavimaya, Cradle of Growth", "Each land is a Forest in addition to its other land types.")) forestGrantors.Add(perm.InstanceId);
            if (IsEveryBasicLandTypeGrantor(def)) basicGrantors.Add((perm.InstanceId, perm.ControllerId));
            if (perm.ControllerId == activePlayerId && ActiveTurnArtifactEnchantmentAnimators.Contains(def.Name))
                belloSources.Add((perm.InstanceId, perm.ControllerId));
            if (def.Name.Equals("Ygra, Eater of All", StringComparison.OrdinalIgnoreCase))
                foodGrantingYgraIds.Add(perm.InstanceId);
            CollectStaticBuff(perm.InstanceId, def, perm.ControllerId, activePlayerId, buffs);
        }

        return new(activePlayerId, swampGrantors, forestGrantors, basicGrantors, belloSources, foodGrantingYgraIds, buffs);
    }

    private static void CollectStaticBuff(int sourceId, CardDefinition def, int controllerId, int activePlayerId, List<StaticBuffEffect> buffs)
    {
        if (!StaticBuffRegistry.TryGetValue(def.Name, out var rule)) return;
        if (rule.ControllerTurnOnly && controllerId != activePlayerId) return;
        buffs.Add(new(controllerId, rule.PowerDelta, rule.ToughnessDelta, rule.Keywords, rule.AttackingOnly, sourceId));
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
    bool AttackingOnly,
    int SourceInstanceId = -1);
