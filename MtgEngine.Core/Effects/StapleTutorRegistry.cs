using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Registro modular de tutores y hechizos de búsqueda staples de Commander con prompt de objetivos válidos.
/// </summary>
internal static class StapleTutorRegistry
{
    public static void Register(Dictionary<string, SpellEffectDefinition> map)
    {
        RegisterCreatureAndCardTutors(map);
        RegisterLandAndRampTutors(map);
    }

    private static void RegisterCreatureAndCardTutors(Dictionary<string, SpellEffectDefinition> map)
    {
        map["Worldly Tutor"] = NoTarget((s, i, e) => LibrarySearchManager.QueueSearch(
            s, i.ControllerId, "Worldly Tutor",
            "Elige hasta 1 Criatura (baraja y va al tope)",
            LibrarySearchFilterKind.Creature, LibrarySearchDestination.TopOfLibrary, 1, e));

        map["Eladamri's Call"] = NoTarget((s, i, e) => LibrarySearchManager.QueueSearch(
            s, i.ControllerId, "Eladamri's Call",
            "Elige hasta 1 Criatura (va a tu mano)",
            LibrarySearchFilterKind.Creature, LibrarySearchDestination.Hand, 1, e));

        map["Green Sun's Zenith"] = NoTarget((s, i, e) => LibrarySearchManager.QueueSearch(
            s, i.ControllerId, "Green Sun's Zenith",
            $"Elige hasta 1 Criatura verde con MV <= {i.XValue} (al campo)",
            LibrarySearchFilterKind.GreenCreatureMaxManaValue, LibrarySearchDestination.BattlefieldUntapped, 1, e,
            maxNumericValue: i.XValue));

        map["Chord of Calling"] = NoTarget((s, i, e) => LibrarySearchManager.QueueSearch(
            s, i.ControllerId, "Chord of Calling",
            $"Elige hasta 1 Criatura con MV <= {i.XValue} (al campo)",
            LibrarySearchFilterKind.CreatureMaxManaValue, LibrarySearchDestination.BattlefieldUntapped, 1, e,
            maxNumericValue: i.XValue));

        map["Finale of Devastation"] = NoTarget((s, i, e) =>
        {
            LibrarySearchManager.QueueSearch(
                s, i.ControllerId, "Finale of Devastation",
                $"Elige hasta 1 Criatura con MV <= {i.XValue} (al campo)",
                LibrarySearchFilterKind.CreatureMaxManaValue, LibrarySearchDestination.BattlefieldUntapped, 1, e,
                maxNumericValue: i.XValue);
            if (i.XValue < 10) return;
            foreach (var id in s.Battlefield)
            {
                var creature = s.GetCard(id);
                if (creature.ControllerId != i.ControllerId || !Cards.CardCharacteristicEvaluator.IsCreature(s, creature)) continue;
                creature.UntilEndOfTurnPowerBonus += i.XValue;
                creature.UntilEndOfTurnToughnessBonus += i.XValue;
                creature.UntilEndOfTurnKeywords.Add("Haste");
            }
        });

        map["Idyllic Tutor"] = NoTarget((s, i, e) => LibrarySearchManager.QueueSearch(
            s, i.ControllerId, "Idyllic Tutor",
            "Elige hasta 1 Encantamiento (va a tu mano)",
            LibrarySearchFilterKind.Enchantment, LibrarySearchDestination.Hand, 1, e));

        map["Fabricate"] = NoTarget((s, i, e) => LibrarySearchManager.QueueSearch(
            s, i.ControllerId, "Fabricate",
            "Elige hasta 1 Artefacto (va a tu mano)",
            LibrarySearchFilterKind.Artifact, LibrarySearchDestination.Hand, 1, e));

        map["Personal Tutor"] = NoTarget((s, i, e) => LibrarySearchManager.QueueSearch(
            s, i.ControllerId, "Personal Tutor",
            "Elige hasta 1 Conjuro (baraja y va al tope)",
            LibrarySearchFilterKind.Sorcery, LibrarySearchDestination.TopOfLibrary, 1, e));

        map["Grim Tutor"] = NoTarget((s, i, e) => LibrarySearchManager.QueueSearch(
            s, i.ControllerId, "Grim Tutor",
            "Elige 1 carta de tu mazo (va a tu mano; pierdes 3 vidas)",
            LibrarySearchFilterKind.AnyCard, LibrarySearchDestination.Hand, 1, e,
            postResolveLifeDelta: -3));

        map["Entomb"] = NoTarget((s, i, e) => LibrarySearchManager.QueueSearch(
            s, i.ControllerId, "Entomb",
            "Elige 1 carta de tu mazo (va a tu cementerio)",
            LibrarySearchFilterKind.AnyCard, LibrarySearchDestination.Graveyard, 1, e));
    }

    private static void RegisterLandAndRampTutors(Dictionary<string, SpellEffectDefinition> map)
    {
        map["Crop Rotation"] = new(
            TargetKind.None, string.Empty,
            (s, i, e) => LibrarySearchManager.QueueSearch(
                s, i.ControllerId, "Crop Rotation",
                "Elige hasta 1 tierra cualquiera (al campo)",
                LibrarySearchFilterKind.AnyLand, LibrarySearchDestination.BattlefieldUntapped, 1, e),
            ExtraCastCheck: (s, p, _) => SpellCastRules.RequireControlledLands(s, p, 1),
            AdditionalCost: SpellAdditionalCostKind.SacrificeLand);

        map["Sylvan Scrying"] = NoTarget((s, i, e) => LibrarySearchManager.QueueSearch(
            s, i.ControllerId, "Sylvan Scrying",
            "Elige hasta 1 tierra cualquiera (va a tu mano)",
            LibrarySearchFilterKind.AnyLand, LibrarySearchDestination.Hand, 1, e));

        map["Tempt with Discovery"] = NoTarget((s, i, e) => LibrarySearchManager.QueueSearch(
            s, i.ControllerId, "Tempt with Discovery",
            "Elige hasta 1 tierra cualquiera (al campo)",
            LibrarySearchFilterKind.AnyLand, LibrarySearchDestination.BattlefieldUntapped, 1, e));

        map["Explosive Vegetation"] = NoTarget((s, i, e) =>
            ResourceEffectHandlers.RampLands(s, i.ControllerId, 2, 0, entersTapped: true, null, e, "Explosive Vegetation"));
        map["Migration Path"] = NoTarget((s, i, e) =>
            ResourceEffectHandlers.RampLands(s, i.ControllerId, 2, 0, entersTapped: true, null, e, "Migration Path"));
        map["Circuitous Route"] = NoTarget((s, i, e) =>
            ResourceEffectHandlers.RampLands(s, i.ControllerId, 2, 0, entersTapped: true, null, e, "Circuitous Route"));
        map["Search for Tomorrow"] = NoTarget((s, i, e) =>
            ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, entersTapped: false, null, e, "Search for Tomorrow"));
        map["Nissa's Pilgrimage"] = NoTarget((s, i, e) =>
            ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 1, entersTapped: true, ["Forest"], e, "Nissa's Pilgrimage", basicOnly: true));
    }

    private static SpellEffectDefinition NoTarget(Action<GameState, StackItem, List<GameEvent>> resolve) =>
        new(TargetKind.None, string.Empty, resolve);
}
