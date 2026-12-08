using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

internal static class NewDeckSpellCastTriggerRules
{
    public static void Register(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        RegisterStormKilnArtist(map);
        RegisterDoubleVision(map);
        RegisterKambal(map);
        RegisterLotho(map);
        RegisterPsychosisCrawler(map);
        RegisterUginEyeOfTheStorms(map);
    }

    private static void RegisterStormKilnArtist(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Storm-Kiln Artist"] =
        [
            new TriggerDefinition("storm_kiln_artist_spell", TriggerKind.SpellCast,
                "Lanzas o copias un instantáneo o conjuro: crear Treasure",
                (s, self, ev) => ev is SpellPutOnStackEvent spell
                    && spell.ControllerId == self.ControllerId
                    && CardTypeHelper.IsInstantOrSorcery(s.GetCard(spell.CardInstanceId).Definition),
                (s, item, events) => ResourceEffectHandlers.CreateToken(s, item.ControllerId, "Treasure", 0, 0, events,
                    "Artifact Token — Treasure"))
        ];
    }

    private static void RegisterDoubleVision(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Double Vision"] =
        [
            new TriggerDefinition("double_vision_first_spell", TriggerKind.SpellCast,
                "Primer instantáneo o conjuro del turno: copiarlo",
                (s, self, ev) => ev is SpellPutOnStackEvent spell
                    && spell.ControllerId == self.ControllerId
                    && NewDeckCommanderTriggerRules.IsNotCopy(s, spell)
                    && s.GetPlayer(spell.ControllerId).InstantSorceryCastThisTurn == 1
                    && CardTypeHelper.IsInstantOrSorcery(s.GetCard(spell.CardInstanceId).Definition),
                (s, item, events) =>
                {
                    if (item.TargetIds.Count > 0)
                        StackManipulationRules.CopySpellOnStack(s, item.ControllerId, item.TargetIds[0], "Double Vision", events);
                })
        ];
    }

    private static void RegisterKambal(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Kambal, Consul of Allocation"] =
        [
            new TriggerDefinition("kambal_opponent_noncreature_spell", TriggerKind.SpellCast,
                "Oponente lanza un hechizo no criatura: pierde 2 vidas y tú ganas 2 vidas",
                (s, self, ev) => ev is SpellPutOnStackEvent spell
                    && spell.ControllerId != self.ControllerId
                    && NewDeckCommanderTriggerRules.IsNotCopy(s, spell)
                    && !CardTypeHelper.IsCreature(s.GetCard(spell.CardInstanceId).Definition),
                (s, item, events) =>
                {
                    if (item.TriggeredPlayerId is not int casterId) return;
                    ResourceEffectHandlers.AdjustLife(s.GetPlayer(casterId), -2, events);
                    ResourceEffectHandlers.AdjustLife(s, s.GetPlayer(item.ControllerId), 2, events);
                })
        ];
    }

    private static void RegisterLotho(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Lotho, Corrupt Shirriff"] =
        [
            new TriggerDefinition("lotho_opponent_first_spell", TriggerKind.SpellCast,
                "El primer hechizo de un oponente en el turno: crear Treasure y perder 1 vida",
                (s, self, ev) => ev is SpellPutOnStackEvent spell
                    && spell.ControllerId != self.ControllerId
                    && NewDeckCommanderTriggerRules.IsNotCopy(s, spell)
                    && s.GetPlayer(spell.ControllerId).SpellsCastThisTurn == 1,
                (s, item, events) =>
                {
                    ResourceEffectHandlers.CreateToken(s, item.ControllerId, "Treasure", 0, 0, events,
                        "Artifact Token — Treasure");
                    ResourceEffectHandlers.AdjustLife(s, s.GetPlayer(item.ControllerId), -1, events);
                })
        ];
    }

    private static void RegisterPsychosisCrawler(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Psychosis Crawler"] =
        [
            new TriggerDefinition("psychosis_crawler_draw", TriggerKind.CardDrawn,
                "Robas una carta: cada oponente pierde 1 vida",
                (_, self, ev) => ev is CardDrawnEvent drawn && drawn.PlayerId == self.ControllerId,
                (s, item, events) =>
                {
                    foreach (var opponent in s.Players.Where(player => player.PlayerId != item.ControllerId && !player.HasLost))
                        ResourceEffectHandlers.AdjustLife(opponent, -1, events);
                })
        ];
    }

    private static void RegisterUginEyeOfTheStorms(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        // P-21: sus dos disparadores exilian hasta un permanente de uno o más colores.
        map["Ugin, Eye of the Storms"] =
        [
            new TriggerDefinition("ugin_eye_cast", TriggerKind.SpellCast,
                "Al lanzar esta carta: exiliar un permanente de color",
                (s, self, ev) => ev is SpellPutOnStackEvent spell
                    && spell.CardInstanceId == self.InstanceId
                    && NewDeckCommanderTriggerRules.IsNotCopy(s, spell),
                ResolveUginColorlessSpellTrigger),
            new TriggerDefinition("ugin_eye_colorless_spell", TriggerKind.SpellCast,
                "Al lanzar un hechizo incoloro: exiliar un permanente de color",
                (s, self, ev) => self.CurrentZone == Zone.Battlefield
                    && ev is SpellPutOnStackEvent spell
                    && spell.ControllerId == self.ControllerId
                    && NewDeckCommanderTriggerRules.IsNotCopy(s, spell)
                    && CardTypeHelper.IsColorless(s.GetCard(spell.CardInstanceId).Definition),
                ResolveUginColorlessSpellTrigger)
        ];
    }

    private static void ResolveUginColorlessSpellTrigger(GameState state, StackItem item, List<GameEvent> events) =>
        TargetChoiceManager.Queue(
            state, item.ControllerId, item.SourceInstanceId,
            state.GetCard(item.SourceInstanceId).Definition.Name,
            "Elige hasta un permanente de uno o más colores para exiliar",
            TargetKind.Permanent, TargetChoiceEffectKind.ExileColoredPermanent, 0, isOptional: true, events,
            cardFilter: id => CardTypeHelper.IsColored(state.GetCard(id).Definition));
}