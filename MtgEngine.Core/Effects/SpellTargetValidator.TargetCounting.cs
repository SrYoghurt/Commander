using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

public static partial class SpellTargetValidator
{
    /// <summary>
    /// Cuenta cuántos objetivos legales existen actualmente para el tipo indicado (consulta pura CQS).
    /// Útil para acotar valores de {X} en hechizos con "X target ..." sin bloquear al jugador.
    /// </summary>
    public static int CountLegalTargets(GameState state, int casterPlayerId, TargetKind kind)
    {
        if (kind == TargetKind.None) return 0;
        if (kind == TargetKind.SpellOnStack) return state.Stack.Count;
        if (kind == TargetKind.Player) return state.Players.Count(p => !p.HasLost);

        var count = kind == TargetKind.CreatureOrPlayer ? state.Players.Count(p => !p.HasLost) : 0;
        var candidates = kind is TargetKind.LandInOwnGraveyard or TargetKind.CreatureInGraveyard or TargetKind.CardInGraveyard
            ? state.Players.SelectMany(p => p.Graveyard)
            : state.Battlefield;
        return count + candidates.Count(id => ValidateSingleTarget(state, casterPlayerId, kind, id) is null);
    }
}