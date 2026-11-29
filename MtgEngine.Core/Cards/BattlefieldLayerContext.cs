using MtgEngine.Core.State;

namespace MtgEngine.Core.Cards;

/// <summary>
/// Instantánea inmutable de efectos continuos activos en el campo de batalla (CQS, 1 pasada).
/// </summary>
public sealed class BattlefieldLayerContext
{
    private BattlefieldLayerContext(
        int activePlayerId,
        bool grantsSwampGlobally,
        bool grantsForestGlobally,
        HashSet<int> basicLandGrantorControllers,
        HashSet<int> activeBelloControllers,
        IReadOnlyList<StaticBuffEffect> staticBuffs)
    {
        ActivePlayerId = activePlayerId;
        GrantsSwampGlobally = grantsSwampGlobally;
        GrantsForestGlobally = grantsForestGlobally;
        BasicLandGrantorControllers = basicLandGrantorControllers;
        ActiveBelloControllers = activeBelloControllers;
        StaticBuffs = staticBuffs;
    }

    public int ActivePlayerId { get; }
    public bool GrantsSwampGlobally { get; }
    public bool GrantsForestGlobally { get; }
    public HashSet<int> BasicLandGrantorControllers { get; }
    public HashSet<int> ActiveBelloControllers { get; }
    public IReadOnlyList<StaticBuffEffect> StaticBuffs { get; }

    public static BattlefieldLayerContext Create(GameState state)
    {
        var activePlayerId = state.Players[state.ActivePlayerIndex].PlayerId;
        var grantsSwamp = false;
        var grantsForest = false;
        var basicGrantors = new HashSet<int>();
        var belloControllers = new HashSet<int>();
        var buffs = new List<StaticBuffEffect>();

        foreach (var id in state.Battlefield)
        {
            var perm = state.GetCard(id);
            var def = perm.Definition;
            if (Matches(def, "Urborg, Tomb of Yawgmoth", "Each land is a Swamp in addition to its other land types.")) grantsSwamp = true;
            if (Matches(def, "Yavimaya, Cradle of Growth", "Each land is a Forest in addition to its other land types.")) grantsForest = true;
            if (IsEveryBasicLandTypeGrantor(def)) basicGrantors.Add(perm.ControllerId);
            if (perm.ControllerId == activePlayerId && def.Name.Equals("Bello, Bard of the Brambles", StringComparison.OrdinalIgnoreCase))
                belloControllers.Add(perm.ControllerId);
            CollectStaticBuff(def, perm.ControllerId, activePlayerId, buffs);
        }

        return new(activePlayerId, grantsSwamp, grantsForest, basicGrantors, belloControllers, buffs);
    }

    private static void CollectStaticBuff(CardDefinition def, int controllerId, int activePlayerId, List<StaticBuffEffect> buffs)
    {
        if (def.Name.Equals("Asceticism", StringComparison.OrdinalIgnoreCase))
            buffs.Add(new(controllerId, 0, 0, ["Hexproof"], AttackingOnly: false));
        else if (def.Name.Equals("Garruk's Uprising", StringComparison.OrdinalIgnoreCase))
            buffs.Add(new(controllerId, 0, 0, ["Trample"], AttackingOnly: false));
        else if (def.Name.Equals("Berserkers' Onslaught", StringComparison.OrdinalIgnoreCase))
            buffs.Add(new(controllerId, 0, 0, ["Double Strike"], AttackingOnly: true));
        else if (controllerId == activePlayerId && def.Name.Equals("Street Riot", StringComparison.OrdinalIgnoreCase))
            buffs.Add(new(controllerId, 1, 0, ["Trample"], AttackingOnly: false));
    }

    private static bool IsEveryBasicLandTypeGrantor(CardDefinition def) =>
        Matches(def, "Dryad of the Ilysian Grove", "Lands you control are every basic land type in addition to their other types.")
        || Matches(def, "Prismatic Omen", "Lands you control are every basic land type in addition to their other types.");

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
