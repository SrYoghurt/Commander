using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

internal static class YgraFoodTriggerRules
{
    public static void Register(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        RegisterYgra(map);
        RegisterMazirek(map);
        RegisterAltarOfTheBrood(map);
        RegisterMirkwoodBats(map);
        RegisterDiscipleOfTheVault(map);
        RegisterGretaAndSavvyHunter(map);
        RegisterCabbageMerchant(map);
        RegisterCampsiteCuisine(map);
        RegisterGildedGoose(map);
        RegisterBagEndBanquet(map);
        YgraFoodPayoffRules.Register(map);
    }

    private static void RegisterYgra(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Ygra, Eater of All"] =
        [
            new TriggerDefinition("ygra_food_dies", TriggerKind.Dies,
                "Food va del campo al cementerio: Ygra obtiene dos contadores +1/+1",
                (s, self, ev) => ev is ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } change
                    && change.CardInstanceId != self.InstanceId
                    && IsFoodAtDeath(s, change.CardInstanceId),
                (s, item, events) =>
                {
                    if (s.Cards.TryGetValue(item.SourceInstanceId, out var ygra))
                        PermanentLifecycleHelper.AddCounters(ygra, item.ControllerId, CounterType.PlusOnePlusOne, 2, events);
                })
        ];
    }

    private static void RegisterMazirek(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Mazirek, Kraul Death Priest"] =
        [
            new TriggerDefinition("mazirek_sacrifice", TriggerKind.Sacrificed,
                "Permanente sacrificado: tus criaturas obtienen un contador +1/+1",
                (_, self, ev) => ev is PermanentSacrificedEvent sacrificed && sacrificed.PermanentId != self.InstanceId,
                (s, item, events) =>
                {
                    foreach (var id in s.Battlefield.ToArray())
                    {
                        var creature = s.GetCard(id);
                        if (creature.ControllerId == item.ControllerId && CardCharacteristicEvaluator.IsCreature(s, creature))
                            PermanentLifecycleHelper.AddCounters(creature, item.ControllerId, CounterType.PlusOnePlusOne, 1, events);
                    }
                })
        ];
    }

    private static void RegisterAltarOfTheBrood(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Altar of the Brood"] =
        [
            new TriggerDefinition("altar_of_the_brood_etb", TriggerKind.EntersBattlefield,
                "Otro permanente entra: cada oponente muele una carta",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent entered
                    && entered.ControllerId == self.ControllerId && entered.PermanentId != self.InstanceId,
                (s, item, events) =>
                {
                    foreach (var opponent in s.Players.Where(player => player.PlayerId != item.ControllerId && !player.HasLost))
                        PermanentLifecycleHelper.MillCards(s, opponent.PlayerId, 1, events);
                })
        ];
    }

    private static void RegisterMirkwoodBats(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Mirkwood Bats"] =
        [
            new TriggerDefinition("mirkwood_bats_token_created", TriggerKind.EntersBattlefield,
                "Creas una ficha: cada oponente pierde 1 vida",
                (s, self, ev) => ev is PermanentEnteredBattlefieldEvent entered
                    && entered.ControllerId == self.ControllerId && s.GetCard(entered.PermanentId).IsToken,
                ResolveMirkwoodBats),
            new TriggerDefinition("mirkwood_bats_token_sacrificed", TriggerKind.Sacrificed,
                "Sacrificas una ficha: cada oponente pierde 1 vida",
                (s, self, ev) => ev is PermanentSacrificedEvent sacrificed
                    && sacrificed.ControllerId == self.ControllerId && s.GetCard(sacrificed.PermanentId).IsToken,
                ResolveMirkwoodBats)
        ];
    }

    private static void RegisterDiscipleOfTheVault(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Disciple of the Vault"] =
        [
            new TriggerDefinition("disciple_artifact_dies", TriggerKind.Dies,
                "Artefacto va al cementerio: oponente pierde 1 vida",
                (s, _, ev) => ev is ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } changed
                    && IsArtifactAtDeath(s, changed.CardInstanceId),
                (s, item, events) => TargetChoiceManager.Queue(
                    s, item.ControllerId, item.SourceInstanceId, "Disciple of the Vault",
                    "Puedes elegir un oponente para que pierda 1 vida", TargetKind.Player,
                    TargetChoiceEffectKind.LoseLife, 1, isOptional: true, events,
                    playerFilter: playerId => playerId != item.ControllerId))
        ];
    }

    private static void RegisterGretaAndSavvyHunter(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Greta, Sweettooth Scourge"] =
        [
            new TriggerDefinition("greta_food_etb", TriggerKind.EntersBattlefield, "Al entrar: crear Food",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent entered && entered.PermanentId == self.InstanceId,
                (s, item, events) => ResourceEffectHandlers.CreateToken(s, item.ControllerId, "Food", 0, 0, events,
                    "Artifact Token — Food"))
        ];
        map["Savvy Hunter"] =
        [
            new TriggerDefinition("savvy_hunter_attack_food", TriggerKind.Attacks, "Ataca: crear Food",
                (_, self, ev) => ev is AttackersDeclaredEvent attack && attack.AttackerToDefenderMap.ContainsKey(self.InstanceId),
                (s, item, events) => ResourceEffectHandlers.CreateToken(s, item.ControllerId, "Food", 0, 0, events,
                    "Artifact Token — Food")),
            new TriggerDefinition("savvy_hunter_block_food", TriggerKind.Blocks, "Bloquea: crear Food",
                (_, self, ev) => ev is BlockersDeclaredEvent blocks && blocks.BlockerToAttackerMap.ContainsKey(self.InstanceId),
                (s, item, events) => ResourceEffectHandlers.CreateToken(s, item.ControllerId, "Food", 0, 0, events,
                    "Artifact Token — Food"))
        ];
    }

    private static void RegisterGildedGoose(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        // P-21: implementa el Food que crea al entrar, además de sus habilidades activadas.
        map["Gilded Goose"] =
        [
            new TriggerDefinition("gilded_goose_etb_food", TriggerKind.EntersBattlefield,
                "Al entrar: crear un Food",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent entered && entered.PermanentId == self.InstanceId,
                (s, item, events) => ResourceEffectHandlers.CreateToken(s, item.ControllerId, "Food", 0, 0, events,
                    "Artifact Token — Food"))
        ];
    }

    private static void RegisterBagEndBanquet(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        // P-21: registra la creación de tres Foods; la habilidad de maná se calcula desde el texto Oracle.
        map["Bag End Banquet"] =
        [
            new TriggerDefinition("bag_end_banquet_etb_food", TriggerKind.EntersBattlefield,
                "Al entrar: crear tres Food",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent entered && entered.PermanentId == self.InstanceId,
                (s, item, events) => ResourceEffectHandlers.CreateTokens(s, item.ControllerId, 3, "Food", 0, 0, events,
                    "Artifact Token — Food"))
        ];
    }

    private static void RegisterCabbageMerchant(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        // P-21: sus dos disparadores producen Food o lo sacrifican tras daño de combate a su controlador.
        map["The Cabbage Merchant"] =
        [
            new TriggerDefinition("cabbage_merchant_opponent_spell_food", TriggerKind.SpellCast,
                "Oponente lanza hechizo no criatura: crear Food",
                (s, self, ev) => ev is SpellPutOnStackEvent spell && spell.ControllerId != self.ControllerId
                    && s.Cards.TryGetValue(spell.CardInstanceId, out var castCard)
                    && !CardCharacteristicEvaluator.IsCreature(s, castCard),
                (s, item, events) => ResourceEffectHandlers.CreateToken(s, item.ControllerId, "Food", 0, 0, events,
                    "Artifact Token — Food")),
            new TriggerDefinition("cabbage_merchant_combat_food_sacrifice", TriggerKind.CombatDamageToPlayer,
                "Criatura hace daño de combate al jugador: sacrificar Food",
                (s, self, ev) => ev is DamageDealtEvent { IsCombatDamage: true, Amount: > 0 } damage
                    && damage.TargetId == self.ControllerId
                    && s.Cards.TryGetValue(damage.SourceId, out var source)
                    && CardCharacteristicEvaluator.IsCreature(s, source),
                ResolveCabbageMerchantCombatDamage)
        ];
    }

    private static void RegisterCampsiteCuisine(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        // P-21: cubre el disparador de Food al entrar el encantamiento o una criatura legendaria propia.
        map["Campsite Cuisine"] =
        [
            new TriggerDefinition("campsite_cuisine_food_etb", TriggerKind.EntersBattlefield,
                "Entra Campsite Cuisine o criatura legendaria propia: crear Food",
                (s, self, ev) => ev is PermanentEnteredBattlefieldEvent entered
                    && entered.ControllerId == self.ControllerId
                    && (entered.PermanentId == self.InstanceId
                        || s.Cards.TryGetValue(entered.PermanentId, out var permanent)
                        && permanent.Definition.Supertypes.Contains("Legendary", StringComparer.OrdinalIgnoreCase)
                        && CardCharacteristicEvaluator.IsCreature(s, permanent)),
                (s, item, events) => ResourceEffectHandlers.CreateToken(s, item.ControllerId, "Food", 0, 0, events,
                    "Artifact Token — Food"))
        ];
    }

    private static void ResolveCabbageMerchantCombatDamage(GameState state, StackItem item, List<GameEvent> events)
    {
        var foods = state.Battlefield.Where(id =>
        {
            var card = state.GetCard(id);
            return card.ControllerId == item.ControllerId
                && CardCharacteristicEvaluator.GetEffectiveSubtypes(state, card)
                    .Any(subtype => subtype.Equals("Food", StringComparison.OrdinalIgnoreCase));
        }).ToArray();
        if (foods.Length == 0) return;
        CardChoiceManager.Queue(state, item.ControllerId, "The Cabbage Merchant",
            "Elige un Food que controlas para sacrificar", Zone.Battlefield, CardChoiceScope.Own,
            new CardChoiceFilter(IncludeCardIds: foods, OnlyIncludedIds: true), CardChoiceOperation.Sacrifice, 1, 1, events);
    }

    private static bool IsFoodAtDeath(GameState state, int cardId)
    {
        if (!state.Cards.TryGetValue(cardId, out var card)) return false;
        if (card.Definition.Subtypes.Any(subtype => subtype.Equals("Food", StringComparison.OrdinalIgnoreCase))) return true;
        return CardTypeHelper.IsCreature(card.Definition)
            && state.Battlefield.Any(id => id != cardId
                && state.GetCard(id).Definition.Name.Equals("Ygra, Eater of All", StringComparison.OrdinalIgnoreCase));
    }

    private static void ResolveMirkwoodBats(GameState state, StackItem item, List<GameEvent> events) =>
        TriggerHandlers.DamageEachOpponent(state, item.SourceInstanceId, item.ControllerId, 1, events);

    private static bool IsArtifactAtDeath(GameState state, int cardId)
    {
        if (!state.Cards.TryGetValue(cardId, out var card)) return false;
        if (CardTypeHelper.HasType(card.Definition, "Artifact")
            || card.Definition.Subtypes.Any(subtype => subtype.Equals("Food", StringComparison.OrdinalIgnoreCase))) return true;
        return CardTypeHelper.IsCreature(card.Definition)
            && state.Battlefield.Any(id => state.GetCard(id).Definition.Name.Equals("Ygra, Eater of All", StringComparison.OrdinalIgnoreCase));
    }
}