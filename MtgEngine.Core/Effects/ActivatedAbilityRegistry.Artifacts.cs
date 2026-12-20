using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

public static partial class ActivatedAbilityRegistry
{
    private static void RegisterArtifactsAndTokens(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Treasure"] =
        [
            new ActivatedAbilityDefinition(0, "{T}, Sacrificar: +1 maná", RequiresTap: true, SacrificeSelf: true, IsManaAbility: true, RequiresManaColorChoice: true,
                Resolve: (s, i, choice, e) => { s.GetPlayer(i.ControllerId).HasTreasureManaThisTurn = true; ResourceEffectHandlers.AddMana(s, i.ControllerId, choice ?? ManaColor.Green,
                    ProsperActivatedAbilityRegistry.GetTreasureManaAmount(s, i.ControllerId), e); })
        ];

        map["Food"] = [CreateFoodAbility(0)];

        map["Clue"] =
        [
            new ActivatedAbilityDefinition(0, "{2}, Sacrificar: Robar 1 carta", ManaCost: "{2}", SacrificeSelf: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))
        ];

        map["Lander"] =
        [
            new ActivatedAbilityDefinition(0, "{2}, {T}, Sacrificar: Buscar básica girada", ManaCost: "{2}", RequiresTap: true, SacrificeSelf: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, entersTapped: true, null, e, "Lander"))
        ];

        map["Phyrexian Altar"] =
        [
            new ActivatedAbilityDefinition(0, "Sacrificar criatura: agregar un maná de cualquier color",
                SacrificeControlledType: "Creature", IsManaAbility: true, RequiresManaColorChoice: true,
                Resolve: (s, i, choice, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, choice ?? ManaColor.Green, 1, e))
        ];

        map["Ashnod's Altar"] =
        [
            new ActivatedAbilityDefinition(0, "Sacrificar criatura: agregar {C}{C}",
                SacrificeControlledType: "Creature", IsManaAbility: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Colorless, 2, e))
        ];

        map["Viscera Seer"] =
        [
            new ActivatedAbilityDefinition(0, "Sacrificar criatura: hacer Scry 1", SacrificeControlledType: "Creature",
                Resolve: (s, i, _, e) => CardChoiceManager.QueueScry(s, i.ControllerId, "Viscera Seer", 1, e))
        ];

        map["Carrion Feeder"] =
        [
            new ActivatedAbilityDefinition(0, "Sacrificar otra criatura: poner un contador +1/+1", SacrificeControlledType: "Creature",
                SacrificeCannotBeSelf: true,
                Resolve: (s, i, _, e) =>
                {
                    if (s.Cards.TryGetValue(i.SourceInstanceId, out var feeder) && feeder.CurrentZone == Zone.Battlefield)
                        PermanentLifecycleHelper.AddCounters(feeder, i.ControllerId, CounterType.PlusOnePlusOne, 1, e);
                })
        ];

        map["Eldrazi Spawn"] =
        [
            new ActivatedAbilityDefinition(0, "Sacrificar: +1 {C}", SacrificeSelf: true, IsManaAbility: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Colorless, 1, e))
        ];

        map["Commander's Sphere"] = [new ActivatedAbilityDefinition(0, "Sacrificar: Robar 1 carta", SacrificeSelf: true, Resolve: (s, i, _, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))];
        map["Mind Stone"] = [new ActivatedAbilityDefinition(0, "{1}, {T}, Sacrificar: Robar 1 carta", ManaCost: "{1}", RequiresTap: true, SacrificeSelf: true, Resolve: (s, i, _, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))];
        map["Wayfarer's Bauble"] = [new ActivatedAbilityDefinition(0, "{2}, {T}, Sacrificar: Buscar básica girada", ManaCost: "{2}", RequiresTap: true, SacrificeSelf: true, Resolve: (s, i, _, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, entersTapped: true, null, e, "Wayfarer's Bauble"))];
        map["Expedition Map"] = [new ActivatedAbilityDefinition(0, "{2}, {T}, Sacrificar: Buscar tierra a mano", ManaCost: "{2}", RequiresTap: true, SacrificeSelf: true, Resolve: (s, i, _, e) => LibrarySearchManager.QueueSearch(s, i.ControllerId, "Expedition Map", "Elige hasta 1 tierra cualquiera (va a tu mano)", LibrarySearchFilterKind.AnyLand, LibrarySearchDestination.Hand, 1, e))];
        map["Rakdos Locket"] = [new ActivatedAbilityDefinition(0, "{4}, {T}, Sacrificar: Robar 2 cartas", ManaCost: "{4}", RequiresTap: true, SacrificeSelf: true, Resolve: (s, i, _, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 2, 0, e))];
        map["Seer's Lantern"] = [new ActivatedAbilityDefinition(0, "{2}, {T}: Scry 1", ManaCost: "{2}", RequiresTap: true, Resolve: (s, i, _, e) => CardChoiceManager.QueueScry(s, i.ControllerId, "Seer's Lantern", 1, e))];
        map["Rakdos Signet"] = [new ActivatedAbilityDefinition(0, "{1}, {T}: +1 {B}{R}", ManaCost: "{1}", RequiresTap: true, IsManaAbility: true, Resolve: (s, i, _, e) => { ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Black, 1, e); ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Red, 1, e); })];
        map["Lotus Petal"] = [new ActivatedAbilityDefinition(0, "{T}, Sacrificar: +1 maná", RequiresTap: true, SacrificeSelf: true, IsManaAbility: true, RequiresManaColorChoice: true, Resolve: (s, i, c, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, c ?? ManaColor.Black, 1, e))];
        map["Zuran Orb"] = [new ActivatedAbilityDefinition(0, "Sacrificar tierra: +2 vidas", SacrificeControlledType: "Land", Resolve: (s, i, _, e) => ResourceEffectHandlers.AdjustLife(s, s.GetPlayer(i.ControllerId), 2, e))];
        map["Roiling Vortex"] = [new ActivatedAbilityDefinition(0, "{R}: Oponentes no pueden ganar vida este turno", ManaCost: "{R}", Resolve: (s, i, _, _) => { foreach (var opp in s.Players.Where(p => p.PlayerId != i.ControllerId && !p.HasLost)) opp.CantGainLifeThisTurn = true; })];
        map["Need for Speed"] = [new ActivatedAbilityDefinition(0, "Sacrificar tierra: Criatura gana Haste", SacrificeControlledType: "Land", TargetKind: TargetKind.ControlledCreature, Resolve: (s, i, _, _) => { if (i.TargetIds.Count > 0 && s.Cards.TryGetValue(i.TargetIds[0], out var target)) target.UntilEndOfTurnKeywords.Add("Haste"); })];
        map["Abundance"] =
        [
            new ActivatedAbilityDefinition(0, "Abundance: Robar Tierra", IsManaAbility: true, Resolve: (s, i, _, _) => s.GetPlayer(i.ControllerId).AbundancePreference = AbundanceDrawMode.Land),
            new ActivatedAbilityDefinition(1, "Abundance: Robar No-Tierra", IsManaAbility: true, Resolve: (s, i, _, _) => s.GetPlayer(i.ControllerId).AbundancePreference = AbundanceDrawMode.Nonland),
            new ActivatedAbilityDefinition(2, "Abundance: Robo normal", IsManaAbility: true, Resolve: (s, i, _, _) => s.GetPlayer(i.ControllerId).AbundancePreference = AbundanceDrawMode.Normal)
        ];
    }
}
