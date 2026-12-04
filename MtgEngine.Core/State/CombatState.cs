namespace MtgEngine.Core.State;

/// <summary>
/// Estado transitorio de atacantes y bloqueadores durante la fase de Combate.
/// </summary>
public sealed class CombatState
{
    public Dictionary<int, int> AttackerToDefender { get; } = [];
    public Dictionary<int, int> AttackerToPlaneswalker { get; } = [];
    public Dictionary<int, List<int>> AttackerToBlockers { get; } = [];
    public Dictionary<int, int> BlockerToAttacker { get; } = [];
    public bool AttackersDeclared { get; set; }

    public void Clear()
    {
        AttackerToDefender.Clear();
        AttackerToPlaneswalker.Clear();
        AttackerToBlockers.Clear();
        BlockerToAttacker.Clear();
        AttackersDeclared = false;
    }

    public CombatState Clone()
    {
        var copy = new CombatState { AttackersDeclared = AttackersDeclared };
        foreach (var (attackerId, defenderId) in AttackerToDefender)
        {
            copy.AttackerToDefender[attackerId] = defenderId;
        }

        foreach (var (attackerId, pwId) in AttackerToPlaneswalker)
        {
            copy.AttackerToPlaneswalker[attackerId] = pwId;
        }

        foreach (var (attackerId, blockers) in AttackerToBlockers)
        {
            copy.AttackerToBlockers[attackerId] = [.. blockers];
        }

        foreach (var (blockerId, attackerId) in BlockerToAttacker)
        {
            copy.BlockerToAttacker[blockerId] = attackerId;
        }

        return copy;
    }
}
