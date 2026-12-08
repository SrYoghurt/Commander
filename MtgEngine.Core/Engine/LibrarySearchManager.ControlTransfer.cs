using MtgEngine.Core.Effects;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

public sealed partial class LibrarySearchManager
{
    private static void QueueControlTransfer(
        GameState state, int chooserId, int permanentId, string sourceName, List<GameEvent> events) =>
        TargetChoiceManager.Queue(state, chooserId, permanentId, sourceName,
            "Elige un oponente para recibir el control de este artefacto",
            TargetKind.Player, TargetChoiceEffectKind.GiveControl, 0, isOptional: false, events,
            playerFilter: playerId => playerId != chooserId);
}