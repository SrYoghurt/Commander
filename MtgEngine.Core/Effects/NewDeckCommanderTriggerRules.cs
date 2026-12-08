using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

internal static class NewDeckCommanderTriggerRules
{
    public static void Register(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        RegisterYshTola(map);
        RegisterRootha(map);
        RegisterVeyran(map);
    }

    private static void RegisterYshTola(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Y'shtola, Night's Blessed"] =
        [
            new TriggerDefinition("yshtola_spell", TriggerKind.SpellCast, "Hechizo no criatura de valor 3+: cada oponente pierde 2 vidas y ganas 2 vidas",
                (s, self, ev) => ev is SpellPutOnStackEvent spell
                    && spell.ControllerId == self.ControllerId
                    && IsNotCopy(s, spell)
                    && !CardTypeHelper.IsCreature(s.GetCard(spell.CardInstanceId).Definition)
                    && GetManaValue(s, spell) >= 3,
                (s, item, events) =>
                {
                    foreach (var opponent in s.Players.Where(player => player.PlayerId != item.ControllerId && !player.HasLost))
                        ResourceEffectHandlers.AdjustLife(opponent, -2, events);
                    ResourceEffectHandlers.AdjustLife(s, s.GetPlayer(item.ControllerId), 2, events);
                }),
            new TriggerDefinition("yshtola_end_step", TriggerKind.EndStep, "Fin de turno: roba si un jugador perdió 4 o más vidas",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.EndStep }
                    && s.Players.Any(player => player.LifeLostThisTurn >= 4),
                (s, item, events) => ResourceEffectHandlers.DrawCards(s, item.ControllerId, 1, 0, events))
        ];
    }

    private static void RegisterRootha(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Rootha, Mastering the Moment"] =
        [
            new TriggerDefinition("rootha_combat", TriggerKind.BeginningOfCombat, "Inicio de combate: crea un Elemental X/X volador con prisa",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.BeginningOfCombat }
                    && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId
                    && s.GetPlayer(self.ControllerId).MaxInstantSorceryManaValueThisTurn > 0,
                (s, item, events) =>
                {
                    var size = s.GetPlayer(item.ControllerId).MaxInstantSorceryManaValueThisTurn;
                    if (size > 0)
                        ResourceEffectHandlers.CreateToken(s, item.ControllerId, "Elemental", size, size, events,
                            "Creature Token — Elemental", keywords: ["Flying", "Haste"], colorIdentity: ["U", "R"]);
                })
        ];
    }

    private static void RegisterVeyran(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Veyran, Voice of Duality"] =
        [
            new TriggerDefinition("veyran_spell_cast", TriggerKind.SpellCast, "Lanzas o copias un instantáneo/conjuro: Veyran obtiene +1/+1 hasta fin de turno",
                (s, self, ev) => ev is SpellPutOnStackEvent spell
                    && spell.ControllerId == self.ControllerId
                    && CardTypeHelper.IsInstantOrSorcery(s.GetCard(spell.CardInstanceId).Definition),
                (s, item, _) =>
                {
                    if (s.Cards.TryGetValue(item.SourceInstanceId, out var veyran) && veyran.CurrentZone == Zone.Battlefield)
                    {
                        veyran.UntilEndOfTurnPowerBonus++;
                        veyran.UntilEndOfTurnToughnessBonus++;
                    }
                })
        ];
    }

    internal static bool IsNotCopy(GameState state, SpellPutOnStackEvent spell) =>
        state.Stack.FirstOrDefault(item => item.StackItemId == spell.StackItemId)?.IsCopy != true;

    private static int GetManaValue(GameState state, SpellPutOnStackEvent spell)
    {
        var xValue = state.Stack.FirstOrDefault(item => item.StackItemId == spell.StackItemId)?.XValue ?? 0;
        return (int)state.GetCard(spell.CardInstanceId).Definition.ManaValue + xValue;
    }
}