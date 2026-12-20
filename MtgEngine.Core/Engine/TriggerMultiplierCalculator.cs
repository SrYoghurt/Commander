using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

internal static class TriggerMultiplierCalculator
{
    private sealed record Rule(string CardName, Func<GameState, CardInstance, TriggerKind, GameEvent, bool> AppliesTo);

    private static readonly Rule[] Rules =
    [
        new("Ancient Greenwarden", (_, _, kind, _) => kind == TriggerKind.Landfall),
        new("Veyran, Voice of Duality", (state, source, _, gameEvent) => gameEvent is SpellPutOnStackEvent spell
            && spell.ControllerId == source.ControllerId
            && CardTypeHelper.IsInstantOrSorcery(state.GetCard(spell.CardInstanceId).Definition)),
        new("Harmonic Prodigy", (_, source, _, _) =>
            !source.Definition.Name.Equals("Harmonic Prodigy", StringComparison.OrdinalIgnoreCase)
            && source.Definition.Subtypes.Any(subtype =>
                subtype.Equals("Wizard", StringComparison.OrdinalIgnoreCase)
                || subtype.Equals("Shaman", StringComparison.OrdinalIgnoreCase)))
    ];

    public static int GetMultiplier(GameState state, CardInstance source, TriggerKind kind, GameEvent gameEvent)
    {
        if (gameEvent is PermanentEnteredBattlefieldEvent)
        {
            var blockedByOppElesh = state.Battlefield.Any(id =>
            {
                var c = state.GetCard(id);
                return c.ControllerId != source.ControllerId
                    && CardFaceHelper.GetName(c).Equals("Elesh Norn, Mother of Machines", StringComparison.OrdinalIgnoreCase);
            });
            if (blockedByOppElesh) return 0;
        }

        var extraElesh = gameEvent is PermanentEnteredBattlefieldEvent
            ? state.Battlefield.Count(id =>
            {
                var c = state.GetCard(id);
                return c.ControllerId == source.ControllerId
                    && CardFaceHelper.GetName(c).Equals("Elesh Norn, Mother of Machines", StringComparison.OrdinalIgnoreCase);
            })
            : 0;

        return 1 + extraElesh + Rules
            .Where(rule => rule.AppliesTo(state, source, kind, gameEvent))
            .Sum(rule => state.Battlefield.Count(id =>
            {
                var card = state.GetCard(id);
                return card.ControllerId == source.ControllerId
                    && card.Definition.Name.Equals(rule.CardName, StringComparison.OrdinalIgnoreCase);
            }));
    }
}