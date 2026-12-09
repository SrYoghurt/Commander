using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

internal static class YgraFoodPayoffRules
{
    public static void Register(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        RegisterHazel(map);
        RegisterFabricate(map);
        RegisterArtifactPayoffs(map);
        RegisterHaywireMite(map);
        RegisterProsperousInnkeeper(map);
    }

    private static void RegisterHazel(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Hazel of the Rootbloom"] =
        [
            new TriggerDefinition("hazel_rootbloom_end_step", TriggerKind.EndStep,
                "Fin de turno: copia un token que controlas",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.EndStep }
                    && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId,
                (s, item, events) => TargetChoiceManager.Queue(
                    s, item.ControllerId, item.SourceInstanceId, "Hazel of the Rootbloom",
                    "Elige un token que controlas para copiar",
                    TargetKind.ControlledToken, TargetChoiceEffectKind.CreateTokenCopy, 0, isOptional: false, events))
        ];

        map["Hazel's Brewmaster"] =
        [
            new TriggerDefinition("hazel_brewmaster_etb", TriggerKind.EntersBattlefield,
                "Al entrar: exiliar una carta de un cementerio y crear Food",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent entered && entered.PermanentId == self.InstanceId,
                ResolveHazelBrewmaster),
            new TriggerDefinition("hazel_brewmaster_attack", TriggerKind.Attacks,
                "Ataca: exiliar una carta de un cementerio y crear Food",
                (_, self, ev) => ev is AttackersDeclaredEvent attack && attack.AttackerToDefenderMap.ContainsKey(self.InstanceId),
                ResolveHazelBrewmaster)
        ];
    }

    private static void ResolveHazelBrewmaster(GameState state, StackItem item, List<GameEvent> events) =>
        TargetChoiceManager.Queue(state, item.ControllerId, item.SourceInstanceId, "Hazel's Brewmaster",
            "Puedes exiliar una carta objetivo de un cementerio; crea un Food",
            TargetKind.CardInGraveyard, TargetChoiceEffectKind.HazelBrewmasterExileAndFood, 0, isOptional: true, events);

    private static void RegisterFabricate(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Marionette Master"] = [FabricateTrigger("marionette_master_fabricate", "Marionette Master", 3)];
        map["Marionette Apprentice"] = [FabricateTrigger("marionette_apprentice_fabricate", "Marionette Apprentice", 1)];
    }

    private static TriggerDefinition FabricateTrigger(string key, string name, int amount) =>
        new(key, TriggerKind.EntersBattlefield, $"Fabricate {amount}",
            (_, self, ev) => ev is PermanentEnteredBattlefieldEvent entered && entered.PermanentId == self.InstanceId,
            (s, item, events) => OptionChoiceManager.Queue(
                s, item.ControllerId, name, $"Fabricate {amount}: elige contadores o fichas Servo",
                [$"Poner {amount} contador(es) +1/+1", $"Crear {amount} Servo(s)"],
                new OptionChoiceContinuation(OptionChoiceContinuations.Fabricate, item.ControllerId,
                    [item.SourceInstanceId, amount]), events));

    private static void RegisterArtifactPayoffs(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        RegisterSkullclampAndCamellia(map);
        RegisterMarionettePayoffs(map);
    }

    private static void RegisterSkullclampAndCamellia(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Skullclamp"] =
        [
            new TriggerDefinition("skullclamp_equipped_creature_dies", TriggerKind.Dies,
                "La criatura equipada muere: robar dos cartas",
                (s, self, ev) => ev is ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } changed
                    && s.GetCard(changed.CardInstanceId).LastBattlefieldAttachmentIds.Contains(self.InstanceId),
                (s, item, events) => ResourceEffectHandlers.DrawCards(s, item.ControllerId, 2, 0, events))
        ];
        map["Camellia, the Seedmiser"] =
        [
            new TriggerDefinition("camellia_food_sacrificed", TriggerKind.Sacrificed,
                "Sacrificas Food: crear una Squirrel",
                (_, self, ev) => ev is PermanentSacrificedEvent { WasFood: true } sacrificed
                    && sacrificed.ControllerId == self.ControllerId,
                (s, item, events) => ResourceEffectHandlers.CreateToken(s, item.ControllerId, "Squirrel", 1, 1, events,
                    "Creature Token — Squirrel", colorIdentity: ["G"]))
        ];
    }

    private static void RegisterMarionettePayoffs(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Marionette Master"] =
        [
            .. map["Marionette Master"],
            new TriggerDefinition("marionette_master_artifact_dies", TriggerKind.Dies,
                "Artefacto propio al cementerio: oponente pierde vidas igual a la fuerza",
                (s, self, ev) => ev is ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } changed
                    && changed.CardInstanceId != self.InstanceId
                    && IsControlledArtifactAtDeath(s, self.ControllerId, changed.CardInstanceId),
                (s, item, events) =>
                {
                    var power = s.Cards.TryGetValue(item.SourceInstanceId, out var master)
                        ? Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(s, master))
                        : 0;
                    TargetChoiceManager.Queue(s, item.ControllerId, item.SourceInstanceId, "Marionette Master",
                        "Elige un oponente para que pierda vidas igual a la fuerza de Marionette Master",
                        TargetKind.Player, TargetChoiceEffectKind.LoseLife, power, isOptional: false, events,
                        playerFilter: playerId => playerId != item.ControllerId);
                })
        ];

        map["Marionette Apprentice"] =
        [
            .. map["Marionette Apprentice"],
            new TriggerDefinition("marionette_apprentice_artifact_dies", TriggerKind.Dies,
                "Otra criatura o artefacto propio al cementerio: cada oponente pierde 1 vida",
                (s, self, ev) => ev is ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } changed
                    && changed.CardInstanceId != self.InstanceId
                    && IsControlledCreatureOrArtifactAtDeath(s, self.ControllerId, changed.CardInstanceId),
                (s, item, events) =>
                {
                    foreach (var opponent in s.Players.Where(player => player.PlayerId != item.ControllerId && !player.HasLost))
                        ResourceEffectHandlers.AdjustLife(opponent, -1, events);
                })
        ];
    }

    private static void RegisterHaywireMite(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Haywire Mite"] =
        [
            new TriggerDefinition("haywire_mite_dies", TriggerKind.Dies,
                "Haywire Mite muere: ganas 2 vidas",
                (_, self, ev) => ev is ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } changed
                    && changed.CardInstanceId == self.InstanceId,
                (s, item, events) => ResourceEffectHandlers.AdjustLife(s, s.GetPlayer(item.ControllerId), 2, events))
        ];
    }

    // P-21: registra los dos disparadores de Treasure y ganancia de vida con condiciones de control explícitas.
    private static void RegisterProsperousInnkeeper(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Prosperous Innkeeper"] =
        [
            new TriggerDefinition("prosperous_innkeeper_create_treasure", TriggerKind.EntersBattlefield,
                "Al entrar: crear un Treasure",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent entered && entered.PermanentId == self.InstanceId,
                (s, item, events) => ResourceEffectHandlers.CreateToken(s, item.ControllerId, "Treasure", 0, 0, events,
                    "Artifact Token — Treasure")),
            new TriggerDefinition("prosperous_innkeeper_another_creature_enters", TriggerKind.EntersBattlefield,
                "Otra criatura propia entra: ganar 1 vida",
                (s, self, ev) => ev is PermanentEnteredBattlefieldEvent entered
                    && entered.PermanentId != self.InstanceId
                    && entered.ControllerId == self.ControllerId
                    && s.Cards.TryGetValue(entered.PermanentId, out var permanent)
                    && CardCharacteristicEvaluator.IsCreature(s, permanent),
                (s, item, events) => ResourceEffectHandlers.AdjustLife(s, s.GetPlayer(item.ControllerId), 1, events))
        ];
    }

    private static bool IsControlledArtifactAtDeath(GameState state, int controllerId, int cardId) =>
        state.Cards.TryGetValue(cardId, out var card)
        && card.ControllerId == controllerId
        && (CardTypeHelper.HasType(card.Definition, "Artifact")
            || card.Definition.Subtypes.Any(subtype => subtype.Equals("Food", StringComparison.OrdinalIgnoreCase))
            || IsYgraFoodCreature(state, card));

    private static bool IsControlledCreatureOrArtifactAtDeath(GameState state, int controllerId, int cardId) =>
        state.Cards.TryGetValue(cardId, out var card)
        && card.ControllerId == controllerId
        && (CardTypeHelper.IsCreature(card.Definition) || IsControlledArtifactAtDeath(state, controllerId, cardId));

    private static bool IsYgraFoodCreature(GameState state, CardInstance card) =>
        CardTypeHelper.IsCreature(card.Definition)
        && state.Battlefield.Any(id => id != card.InstanceId
            && state.GetCard(id).ControllerId == card.ControllerId
            && CardFaceHelper.GetName(state.GetCard(id)).Equals("Ygra, Eater of All", StringComparison.OrdinalIgnoreCase));
}