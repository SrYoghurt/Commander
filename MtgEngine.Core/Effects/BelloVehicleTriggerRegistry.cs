using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Disparadores de vehículos del mazo Bello (P-21):
/// Skysovereign, The Regalia, Esika's Chariot, Nautiloid Ship y Vibranium Mining Mech.
/// </summary>
internal static class BelloVehicleTriggerRegistry
{
    public static void Register(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        // P-21: Skysovereign, Consul Flagship — ETB o ataque: 3 de daño a criatura o planeswalker rival.
        map["Skysovereign, Consul Flagship"] =
        [
            new TriggerDefinition("skysovereign_etb", TriggerKind.EntersBattlefield, "ETB: 3 daño a criatura/planeswalker rival",
                IsSelfEtb, ResolveSkysovereignDamage),
            new TriggerDefinition("skysovereign_attack", TriggerKind.Attacks, "Ataque: 3 daño a criatura/planeswalker rival",
                IsSelfAttack, ResolveSkysovereignDamage)
        ];

        // P-21: The Regalia — ataque: revelar tope hasta tierra, ponerla al campo girada y el resto al fondo.
        map["The Regalia"] =
        [
            new TriggerDefinition("regalia_attack", TriggerKind.Attacks, "Ataque: Revelar hasta tierra al campo girada",
                IsSelfAttack, ResolveTheRegaliaAttack)
        ];

        // P-21: Esika's Chariot — ETB crea dos Cats 2/2; ataque copia ficha objetivo controlada.
        map["Esika's Chariot"] =
        [
            new TriggerDefinition("esikas_chariot_etb", TriggerKind.EntersBattlefield, "ETB: Crear dos Cat 2/2 verdes",
                IsSelfEtb, (s, i, e) => ResourceEffectHandlers.CreateTokens(
                    s, i.ControllerId, 2, "Cat", 2, 2, e, "Creature Token — Cat", colors: ["G"])),
            new TriggerDefinition("esikas_chariot_attack", TriggerKind.Attacks, "Ataque: Copiar ficha controlada",
                IsSelfAttack, (s, i, e) => TargetChoiceManager.Queue(
                    s, i.ControllerId, i.SourceInstanceId, "Esika's Chariot",
                    "Elige una ficha que controles para crear una copia",
                    TargetKind.ControlledToken, TargetChoiceEffectKind.CreateTokenCopy, 1, isOptional: false, e))
        ];

        // P-21: Nautiloid Ship — ETB exilia cementerio de jugador vinculado; daño de combate reanima criatura exiliada.
        map["Nautiloid Ship"] =
        [
            new TriggerDefinition("nautiloid_ship_etb", TriggerKind.EntersBattlefield, "ETB: Exiliar cementerio objetivo",
                IsSelfEtb, (s, i, e) => TargetChoiceManager.Queue(
                    s, i.ControllerId, i.SourceInstanceId, "Nautiloid Ship",
                    "Elige un jugador objetivo para exiliar su cementerio",
                    TargetKind.Player, TargetChoiceEffectKind.ExileGraveyardLinked, 0, isOptional: false, e)),
            new TriggerDefinition("nautiloid_ship_combat", TriggerKind.CombatDamageToPlayer, "Daño de combate: Poner criatura exiliada al campo",
                (_, self, ev) => ev is DamageDealtEvent { IsCombatDamage: true, Amount: > 0 } dd && dd.SourceId == self.InstanceId,
                ResolveNautiloidShipCombat)
        ];

        // P-21: Vibranium Mining Mech — ETB o ataque crea un token Vibranium girado e indestructible.
        map["Vibranium Mining Mech"] =
        [
            new TriggerDefinition("vibranium_mech_etb", TriggerKind.EntersBattlefield, "ETB: Crear token Vibranium girado",
                IsSelfEtb, CreateVibraniumToken),
            new TriggerDefinition("vibranium_mech_attack", TriggerKind.Attacks, "Ataque: Crear token Vibranium girado",
                IsSelfAttack, CreateVibraniumToken)
        ];
    }

    private static bool IsSelfEtb(GameState _, CardInstance self, GameEvent ev) =>
        ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId;

    private static bool IsSelfAttack(GameState _, CardInstance self, GameEvent ev) =>
        ev is AttackersDeclaredEvent ad && ad.AttackerToDefenderMap.ContainsKey(self.InstanceId);

    private static void ResolveSkysovereignDamage(GameState state, StackItem item, List<GameEvent> events) =>
        TargetChoiceManager.Queue(
            state, item.ControllerId, item.SourceInstanceId, "Skysovereign, Consul Flagship",
            "Elige una criatura o planeswalker de un oponente para hacerle 3 de daño",
            TargetKind.CreatureOrPlaneswalker, TargetChoiceEffectKind.DealDamage, 3, isOptional: false, events,
            cardFilter: id => state.GetCard(id).ControllerId != item.ControllerId);

    private static void ResolveTheRegaliaAttack(GameState state, StackItem item, List<GameEvent> events)
    {
        var player = state.GetPlayer(item.ControllerId);
        var revealedNonLands = new List<int>();
        var revealedAll = new List<int>();
        int? foundLandId = null;

        while (player.Library.Count > 0)
        {
            var topId = player.Library[^1];
            player.Library.RemoveAt(player.Library.Count - 1);
            revealedAll.Add(topId);
            if (CardTypeHelper.IsLand(state.GetCard(topId).Definition))
            {
                foundLandId = topId;
                break;
            }
            revealedNonLands.Add(topId);
        }

        if (revealedAll.Count > 0)
            events.Add(new CardsRevealedEvent(player.PlayerId, revealedAll,
                revealedAll.Select(id => state.GetCard(id).Definition.Name).ToArray()));

        ResourceEffectHandlers.ShuffleList(revealedNonLands);
        foreach (var cardId in revealedNonLands) player.Library.Insert(0, cardId);

        if (foundLandId is not int landId) return;
        player.Library.Add(landId);
        var land = state.GetCard(landId);
        state.MoveCardZone(landId, Zone.Battlefield);
        land.ControllerId = player.PlayerId;
        land.IsTapped = !LandEntryRules.HasUntapOverrideOnBattlefield(state, player.PlayerId);
        PermanentLifecycleHelper.InitializeEntersBattlefieldCounters(land, state: state);
        events.Add(new ZoneChangedEvent(landId, Zone.Library, Zone.Battlefield));
        events.Add(new PermanentEnteredBattlefieldEvent(landId, CardFaceHelper.GetName(land), player.PlayerId, land.IsTapped));
    }

    private static void ResolveNautiloidShipCombat(GameState state, StackItem item, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(item.SourceInstanceId, out var ship)) return;
        var eligible = ship.ExiledLinkedCardIds
            .Where(id => state.Cards.TryGetValue(id, out var card)
                && card.CurrentZone == Zone.Exile
                && CardTypeHelper.IsCreature(card.Definition))
            .ToArray();
        if (eligible.Length == 0) return;

        CardChoiceManager.Queue(
            state, item.ControllerId, "Nautiloid Ship",
            "Puedes poner una carta de criatura exiliada con Nautiloid Ship al campo bajo tu control",
            Zone.Exile, CardChoiceScope.AnyPlayer,
            new CardChoiceFilter(IncludeCardIds: eligible, OnlyIncludedIds: true),
            CardChoiceOperation.ReturnToBattlefield, 0, 1, events);
    }

    private static void CreateVibraniumToken(GameState state, StackItem item, List<GameEvent> events) =>
        ResourceEffectHandlers.CreateToken(
            state, item.ControllerId, "Vibranium", 0, 0, events,
            "Artifact Token — Vibranium", keywords: ["Indestructible"], entersTapped: true);
}
