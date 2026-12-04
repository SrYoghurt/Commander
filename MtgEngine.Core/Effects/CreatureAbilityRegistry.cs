using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Registro de habilidades activadas de criaturas en mesa (incluyendo habilidades sin giro).
/// </summary>
internal static class CreatureAbilityRegistry
{
    public static void Register(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Aftermath Analyst"] =
        [
            new ActivatedAbilityDefinition(0, "{3}{G}, Sacrificar: Devolver tierras del cementerio giradas",
                ManaCost: "{3}{G}", SacrificeSelf: true,
                Resolve: (s, i, _, e) => DeckSpellHandlers.ReturnAllLandsFromGraveyard(s, i.ControllerId, e))
        ];

        map["Baloth Prime"] =
        [
            new ActivatedAbilityDefinition(0, "{4}, Sacrificar tierra: +2 vidas",
                ManaCost: "{4}", SacrificeControlledType: "Land",
                Resolve: (s, i, _, e) => ResourceEffectHandlers.AdjustLife(s, s.GetPlayer(i.ControllerId), 2, e))
        ];

        map["Beledros Witherbloom"] =
        [
            new ActivatedAbilityDefinition(0, "Pagar 10 vidas: Enderezar tus tierras (1/turno)",
                LifeCost: 10, OncePerTurn: true,
                Resolve: (s, i, _, e) =>
                {
                    foreach (var id in s.Battlefield)
                    {
                        var c = s.GetCard(id);
                        if (c.ControllerId == i.ControllerId && c.IsTapped && CardTypeHelper.IsLand(c.Definition))
                        {
                            c.IsTapped = false;
                            e.Add(new PermanentTappedEvent(id, false));
                        }
                    }
                })
        ];

        map["Cavalier of Flame"] =
        [
            new ActivatedAbilityDefinition(0, "{1}{R}: Tus criaturas +1/+0 y Haste",
                ManaCost: "{1}{R}",
                Resolve: (s, i, _, _) =>
                {
                    foreach (var id in s.Battlefield)
                    {
                        var c = s.GetCard(id);
                        if (c.ControllerId == i.ControllerId && CardCharacteristicEvaluator.IsCreature(s, c))
                        {
                            c.UntilEndOfTurnPowerBonus += 1;
                            c.UntilEndOfTurnKeywords.Add("Haste");
                        }
                    }
                })
        ];

        map["Chatterfang, Squirrel General"] =
        [
            new ActivatedAbilityDefinition(0, "{B}, Sacrificar Squirrel: Criatura +1/-1",
                ManaCost: "{B}", SacrificeControlledType: "Squirrel", TargetKind: TargetKind.Creature,
                Resolve: (s, i, _, _) =>
                {
                    if (i.TargetIds.Count > 0 && s.Cards.TryGetValue(i.TargetIds[0], out var target) && target.CurrentZone == Zone.Battlefield)
                    {
                        target.UntilEndOfTurnPowerBonus += 1;
                        target.UntilEndOfTurnToughnessBonus -= 1;
                    }
                })
        ];

        map["Deekah, Fractal Theorist"] =
        [
            new ActivatedAbilityDefinition(0, "{3}{U}: Criatura objetivo imbloqueable este turno",
                ManaCost: "{3}{U}", TargetKind: TargetKind.Creature,
                Resolve: (s, i, _, _) => { if (i.TargetIds.Count > 0 && s.Cards.TryGetValue(i.TargetIds[0], out var target) && target.CurrentZone == Zone.Battlefield) target.UntilEndOfTurnKeywords.Add("Unblockable"); })
        ];

        map["Faerie Mastermind"] =
        [
            new ActivatedAbilityDefinition(0, "{3}{U}: Cada jugador roba 1 carta",
                ManaCost: "{3}{U}",
                Resolve: (s, _, _, e) =>
                {
                    foreach (var p in s.Players.Where(p => !p.HasLost))
                        ResourceEffectHandlers.DrawCards(s, p.PlayerId, 1, 0, e);
                })
        ];

        map["Syr Konrad, the Grim"] =
        [
            new ActivatedAbilityDefinition(0, "{1}{B}: Cada jugador muele 1 carta",
                ManaCost: "{1}{B}",
                Resolve: (s, _, _, e) =>
                {
                    foreach (var p in s.Players.Where(p => !p.HasLost))
                        PermanentLifecycleHelper.MillCards(s, p.PlayerId, 1, e);
                })
        ];

        map["Stenn, Paranoid Partisan"] =
        [
            new ActivatedAbilityDefinition(0, "{1}{W}{U}: Parpadear Stenn (Endereza)",
                ManaCost: "{1}{W}{U}",
                Resolve: (s, i, _, e) =>
                {
                    if (!s.Cards.TryGetValue(i.SourceInstanceId, out var c) || c.CurrentZone != Zone.Battlefield) return;
                    c.IsTapped = false;
                    c.DamageMarked = 0;
                    e.Add(new PermanentTappedEvent(c.InstanceId, false));
                })
        ];

        map["Tinder Wall"] =
        [
            new ActivatedAbilityDefinition(0, "Sacrificar: +{R}{R}",
                SacrificeSelf: true, IsManaAbility: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Red, 2, e))
        ];

        map["Sakura-Tribe Elder"] =
        [
            new ActivatedAbilityDefinition(0, "Sacrificar: Buscar tierra básica girada", SacrificeSelf: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, entersTapped: true, null, e, "Sakura-Tribe Elder"))
        ];

        map["Burnished Hart"] =
        [
            new ActivatedAbilityDefinition(0, "{3}, Sacrificar: Buscar hasta 2 básicas giradas", ManaCost: "{3}", SacrificeSelf: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 2, 0, entersTapped: true, null, e, "Burnished Hart"))
        ];

        RegisterDiscardAndSacrificeCreatures(map);
    }

    private static void RegisterDiscardAndSacrificeCreatures(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Sylvan Safekeeper"] =
        [
            new ActivatedAbilityDefinition(0, "Sacrificar tierra: Criatura gana Shroud", SacrificeControlledType: "Land", TargetKind: TargetKind.ControlledCreature,
                Resolve: (s, i, _, _) => { if (i.TargetIds.Count > 0 && s.Cards.TryGetValue(i.TargetIds[0], out var target)) target.UntilEndOfTurnKeywords.Add("Shroud"); })
        ];

        map["Warren Soultrader"] =
        [
            new ActivatedAbilityDefinition(0, "Pagar 1 vida, Sacrificar otra criatura: Treasure", LifeCost: 1, SacrificeControlledType: "Creature", SacrificeCannotBeSelf: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Treasure", 0, 0, e, "Artifact Token — Treasure"))
        ];

        map["Evendo Brushrazer"] =
        [
            new ActivatedAbilityDefinition(0, "{T}, Sacrificar tierra: +{R}{R}", RequiresTap: true, SacrificeControlledType: "Land", IsManaAbility: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Red, 2, e))
        ];

        map["Orcish Lumberjack"] =
        [
            new ActivatedAbilityDefinition(0, "{T}, Sacrificar Forest: +{R}{R}{G}", RequiresTap: true, SacrificeControlledType: "Forest", IsManaAbility: true,
                Resolve: (s, i, _, e) => { ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Red, 2, e); ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Green, 1, e); }),
            new ActivatedAbilityDefinition(1, "{T}, Sacrificar Forest: +{R}{G}{G}", RequiresTap: true, SacrificeControlledType: "Forest", IsManaAbility: true,
                Resolve: (s, i, _, e) => { ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Red, 1, e); ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Green, 2, e); })
        ];

        // Simplificación documentada: otorga Hexproof hasta fin de turno (pendiente modelo de Protection por color).
        map["Mother of Runes"] =
        [
            new ActivatedAbilityDefinition(0, "{T}: Criatura gana Hexproof hasta fin de turno", RequiresTap: true, TargetKind: TargetKind.ControlledCreature,
                Resolve: (s, i, _, _) => { if (i.TargetIds.Count > 0 && s.Cards.TryGetValue(i.TargetIds[0], out var target)) target.UntilEndOfTurnKeywords.Add("Hexproof"); })
        ];

        map["Soul of Windgrace"] =
        [
            new ActivatedAbilityDefinition(0, "{G}, Descartar tierra: +3 vidas", ManaCost: "{G}", DiscardFromHandCount: 1, DiscardLandOnly: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.AdjustLife(s, s.GetPlayer(i.ControllerId), 3, e)),
            new ActivatedAbilityDefinition(1, "{1}{R}, Descartar tierra: Robar 1 carta", ManaCost: "{1}{R}", DiscardFromHandCount: 1, DiscardLandOnly: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e)),
            new ActivatedAbilityDefinition(2, "{2}{B}, Descartar tierra: Indestructible y girar", ManaCost: "{2}{B}", DiscardFromHandCount: 1, DiscardLandOnly: true,
                Resolve: (s, i, _, e) => { if (s.Cards.TryGetValue(i.SourceInstanceId, out var c) && c.CurrentZone == Zone.Battlefield) { c.UntilEndOfTurnKeywords.Add("Indestructible"); c.IsTapped = true; e.Add(new PermanentTappedEvent(c.InstanceId, true)); } })
        ];

        map["Solphim, Mayhem Dominus"] =
        [
            new ActivatedAbilityDefinition(0, "{1}{R}{R}, Descartar 2 cartas: Indestructible", ManaCost: "{1}{R}{R}", DiscardFromHandCount: 2,
                Resolve: (s, i, _, _) => { if (s.Cards.TryGetValue(i.SourceInstanceId, out var c) && c.CurrentZone == Zone.Battlefield) c.UntilEndOfTurnKeywords.Add("Indestructible"); })
        ];

        map["Brash Taunter"] =
        [
            new ActivatedAbilityDefinition(0, "{2}{R}, {T}: Lucha contra otra criatura objetivo", ManaCost: "{2}{R}", RequiresTap: true, TargetKind: TargetKind.Creature,
                Resolve: (s, i, _, e) =>
                {
                    if (i.TargetIds.Count == 0 || i.TargetIds[0] == i.SourceInstanceId) return;
                    if (!s.Cards.TryGetValue(i.SourceInstanceId, out var src) || !s.Cards.TryGetValue(i.TargetIds[0], out var tgt)) return;
                    if (src.CurrentZone != Zone.Battlefield || tgt.CurrentZone != Zone.Battlefield) return;
                    var srcPow = Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(s, src));
                    var tgtPow = Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(s, tgt));
                    if (srcPow > 0) { var d = DamageReplacementCalculator.ComputeModifiedDamage(s, src, tgt.ControllerId, srcPow, false); tgt.DamageMarked += d; e.Add(new DamageDealtEvent(src.InstanceId, tgt.InstanceId, d, false, false)); }
                    if (tgtPow > 0) { var d = DamageReplacementCalculator.ComputeModifiedDamage(s, tgt, src.ControllerId, tgtPow, false); src.DamageMarked += d; e.Add(new DamageDealtEvent(tgt.InstanceId, src.InstanceId, d, false, false)); }
                })
        ];
    }
}
