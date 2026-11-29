using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Registro modular de triggers disparados al infligir daño de combate a un jugador (Nivel 4).
/// </summary>
internal static class CombatDamageTriggerRegistry
{
    public static readonly TriggerDefinition BelloAnimatedCombatDraw = new(
        "bello_animated_dmg",
        TriggerKind.CombatDamageToPlayer,
        "Bello: Robar 1 carta al dañar",
        (_, _, _) => true,
        (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e));

    public static void Register(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Ragavan, Nimble Pilferer"] =
        [
            new TriggerDefinition("ragavan_dmg", TriggerKind.CombatDamageToPlayer, "Daño de combate: Crear Treasure",
                IsOwnCombatDamageEvent,
                (s, i, e) => ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Treasure", 0, 0, e, "Artifact Token — Treasure"))
        ];

        map["Prosperous Bandit"] =
        [
            new TriggerDefinition("bandit_dmg", TriggerKind.CombatDamageToPlayer, "Daño de combate: Crear Treasures",
                IsOwnCombatDamageEvent,
                (s, i, e) => { for (var n = 0; n < i.TriggerValue; n++) ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Treasure", 0, 0, e, "Artifact Token — Treasure"); })
        ];

        map["Hoard Hauler"] =
        [
            new TriggerDefinition("hoard_hauler_dmg", TriggerKind.CombatDamageToPlayer, "Daño de combate: Treasures por artefactos rivales",
                IsOwnCombatDamageEvent,
                (s, i, e) =>
                {
                    if (i.TargetIds.Count == 0) return;
                    var count = s.Battlefield.Count(id => s.GetCard(id).ControllerId == i.TargetIds[0] && CardTypeHelper.HasType(s.GetCard(id).Definition, "Artifact"));
                    for (var n = 0; n < count; n++) ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Treasure", 0, 0, e, "Artifact Token — Treasure");
                })
        ];

        map["Weatherlight"] =
        [
            new TriggerDefinition("weatherlight_dmg", TriggerKind.CombatDamageToPlayer, "Daño de combate: Buscar histórica en top 5",
                IsOwnCombatDamageEvent,
                (s, i, e) =>
                {
                    var player = s.GetPlayer(i.ControllerId);
                    var hit = player.Library.TakeLast(5).Reverse().FirstOrDefault(id =>
                    {
                        var def = s.GetCard(id).Definition;
                        return CardTypeHelper.HasType(def, "Artifact") || CardTypeHelper.IsLegendary(def) || def.Subtypes.Any(st => st.Equals("Saga", StringComparison.OrdinalIgnoreCase));
                    });
                    if (hit != 0) { s.MoveCardZone(hit, Zone.Hand); e.Add(new ZoneChangedEvent(hit, Zone.Library, Zone.Hand)); }
                    ResourceEffectHandlers.ShuffleList(player.Library);
                })
        ];

        map["N'Yami-Class Mother Ship"] =
        [
            new TriggerDefinition("nyami_dmg", TriggerKind.CombatDamageToPlayer, "Daño de combate: Tope biblioteca al campo o mano",
                IsOwnCombatDamageEvent,
                (s, i, e) =>
                {
                    var player = s.GetPlayer(i.ControllerId);
                    if (player.Library.Count == 0) return;
                    var topId = player.Library[^1];
                    var c = s.GetCard(topId);
                    var isPerm = !CardTypeHelper.IsInstantOrSorcery(c.Definition);
                    var dest = isPerm ? Zone.Battlefield : Zone.Hand;
                    s.MoveCardZone(topId, dest);
                    if (isPerm) c.ControllerId = player.PlayerId;
                    e.Add(new ZoneChangedEvent(topId, Zone.Library, dest));
                    if (isPerm) e.Add(new PermanentEnteredBattlefieldEvent(topId, c.Definition.Name, c.ControllerId, false));
                })
        ];
    }

    private static bool IsOwnCombatDamageEvent(GameState _, CardInstance self, GameEvent ev) =>
        ev is DamageDealtEvent { IsCombatDamage: true, Amount: > 0 } dd && dd.SourceId == self.InstanceId;
}
