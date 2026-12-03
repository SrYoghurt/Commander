using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Registro modular de tutores genéricos, tutores filtrados y tutores de tierras con prompt interactivo.
/// </summary>
internal static class TutorSpellRegistry
{
    public static void Register(Dictionary<string, SpellEffectDefinition> map)
    {
        RegisterGenericTutors(map);
        RegisterFilteredTutors(map);
        RegisterLandTutors(map);
        StapleTutorRegistry.Register(map);
    }

    private static void RegisterGenericTutors(Dictionary<string, SpellEffectDefinition> map)
    {
        map["Demonic Tutor"] = NoTarget((s, i, e) => LibrarySearchManager.QueueSearch(
            s, i.ControllerId, "Demonic Tutor",
            "Elige 1 carta de tu mazo (va a tu mano)",
            LibrarySearchFilterKind.AnyCard, LibrarySearchDestination.Hand, 1, e));

        map["Vampiric Tutor"] = NoTarget((s, i, e) => LibrarySearchManager.QueueSearch(
            s, i.ControllerId, "Vampiric Tutor",
            "Elige 1 carta de tu mazo (baraja y va al tope; pierdes 2 vidas)",
            LibrarySearchFilterKind.AnyCard, LibrarySearchDestination.TopOfLibrary, 1, e,
            postResolveLifeDelta: -2));

        map["Diabolic Intent"] = new(
            TargetKind.None, string.Empty,
            (s, i, e) => LibrarySearchManager.QueueSearch(
                s, i.ControllerId, "Diabolic Intent",
                "Elige 1 carta de tu mazo (va a tu mano)",
                LibrarySearchFilterKind.AnyCard, LibrarySearchDestination.Hand, 1, e),
            ExtraCastCheck: (s, p, _) => SpellCastRules.RequireControlledCreature(s, p),
            AdditionalCost: SpellAdditionalCostKind.SacrificeCreature);

        map["Dark Petition"] = NoTarget((s, i, e) =>
        {
            var instantSorceryInGy = s.GetPlayer(i.ControllerId).Graveyard
                .Count(id => CardTypeHelper.IsInstantOrSorcery(s.GetCard(id).Definition));
            var bonusBlack = instantSorceryInGy >= 2 ? 3 : 0;
            var masteryText = bonusBlack > 0 ? " + Spell Mastery: {B}{B}{B}" : string.Empty;
            LibrarySearchManager.QueueSearch(
                s, i.ControllerId, "Dark Petition",
                $"Elige 1 carta de tu mazo (va a tu mano{masteryText})",
                LibrarySearchFilterKind.AnyCard, LibrarySearchDestination.Hand, 1, e,
                postResolveBonusBlackMana: bonusBlack);
        });

        map["Insatiable Avarice"] = new(
            TargetKind.None, string.Empty, (_, _, _) => { },
            Modes:
            [
                new("Tutor: Buscar 1 carta al tope de tu biblioteca", TargetKind.None, string.Empty,
                    (s, i, e) => LibrarySearchManager.QueueSearch(
                        s, i.ControllerId, "Insatiable Avarice",
                        "Elige 1 carta de tu mazo (baraja y va al tope)",
                        LibrarySearchFilterKind.AnyCard, LibrarySearchDestination.TopOfLibrary, 1, e)),
                new("Jugador objetivo roba 3 cartas y pierde 3 vidas", TargetKind.Player, "Elige jugador objetivo",
                    (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.TargetIds[0], 3, 3, e))
            ]);

        map["Scheming Symmetry"] = new(
            TargetKind.Player, "Elige el otro jugador para Scheming Symmetry",
            (s, i, e) =>
            {
                LibrarySearchManager.QueueSearch(
                    s, i.ControllerId, "Scheming Symmetry",
                    "Elige 1 carta de tu mazo (baraja y va al tope)",
                    LibrarySearchFilterKind.AnyCard, LibrarySearchDestination.TopOfLibrary, 1, e);
                if (i.TargetIds.Count > 0 && i.TargetIds[0] != i.ControllerId)
                {
                    LibrarySearchManager.QueueSearch(
                        s, i.TargetIds[0], "Scheming Symmetry",
                        "Elige 1 carta de tu mazo (baraja y va al tope)",
                        LibrarySearchFilterKind.AnyCard, LibrarySearchDestination.TopOfLibrary, 1, e);
                }
            });
    }

    private static void RegisterFilteredTutors(Dictionary<string, SpellEffectDefinition> map)
    {
        map["Mystical Tutor"] = NoTarget((s, i, e) => LibrarySearchManager.QueueSearch(
            s, i.ControllerId, "Mystical Tutor",
            "Elige 1 Instantáneo o Conjuro (baraja y va al tope)",
            LibrarySearchFilterKind.InstantOrSorcery, LibrarySearchDestination.TopOfLibrary, 1, e));

        map["Enlightened Tutor"] = NoTarget((s, i, e) => LibrarySearchManager.QueueSearch(
            s, i.ControllerId, "Enlightened Tutor",
            "Elige 1 Artefacto o Encantamiento (baraja y va al tope)",
            LibrarySearchFilterKind.ArtifactOrEnchantment, LibrarySearchDestination.TopOfLibrary, 1, e));

        map["Solve the Equation"] = NoTarget((s, i, e) => LibrarySearchManager.QueueSearch(
            s, i.ControllerId, "Solve the Equation",
            "Elige 1 Instantáneo o Conjuro (va a tu mano)",
            LibrarySearchFilterKind.InstantOrSorcery, LibrarySearchDestination.Hand, 1, e));

        map["Merchant Scroll"] = NoTarget((s, i, e) => LibrarySearchManager.QueueSearch(
            s, i.ControllerId, "Merchant Scroll",
            "Elige 1 Instantáneo azul (va a tu mano)",
            LibrarySearchFilterKind.BlueInstant, LibrarySearchDestination.Hand, 1, e));

        map["Whir of Invention"] = NoTarget((s, i, e) => LibrarySearchManager.QueueSearch(
            s, i.ControllerId, "Whir of Invention",
            $"Elige 1 Artefacto con MV <= {i.XValue} (al campo)",
            LibrarySearchFilterKind.ArtifactMaxManaValue, LibrarySearchDestination.BattlefieldUntapped, 1, e,
            maxNumericValue: i.XValue));

        map["Eldritch Evolution"] = new(
            TargetKind.None, string.Empty,
            (s, i, e) =>
            {
                var maxMv = Math.Max(0, i.SacrificedManaValue) + 2;
                LibrarySearchManager.QueueSearch(
                    s, i.ControllerId, "Eldritch Evolution",
                    $"Elige 1 Criatura con MV <= {maxMv} (al campo)",
                    LibrarySearchFilterKind.CreatureMaxManaValue, LibrarySearchDestination.BattlefieldUntapped, 1, e,
                    maxNumericValue: maxMv);
            },
            ExtraCastCheck: (s, p, _) => SpellCastRules.RequireControlledCreature(s, p),
            AdditionalCost: SpellAdditionalCostKind.SacrificeCreature,
            ExileOnResolve: true);
    }

    private static void RegisterLandTutors(Dictionary<string, SpellEffectDefinition> map)
    {
        map["Reshape the Earth"] = NoTarget((s, i, e) => LibrarySearchManager.QueueSearch(
            s, i.ControllerId, "Reshape the Earth",
            "Elige hasta 10 tierras cualesquiera (entran giradas)",
            LibrarySearchFilterKind.AnyLand, LibrarySearchDestination.BattlefieldTapped, 10, e));

        map["Scapeshift"] = NoTarget((s, i, e) =>
        {
            var landIds = s.Battlefield
                .Where(id => s.GetCard(id).ControllerId == i.ControllerId && CardFaceHelper.IsLand(s.GetCard(id)))
                .ToArray();
            foreach (var landId in landIds) PermanentLifecycleHelper.SacrificePermanent(s, landId, e);
            LibrarySearchManager.QueueSearch(
                s, i.ControllerId, "Scapeshift",
                $"Elige hasta {landIds.Length} tierra(s) cualesquiera (entran giradas)",
                LibrarySearchFilterKind.AnyLand, LibrarySearchDestination.BattlefieldTapped, landIds.Length, e);
        });

        map["Realms Uncharted"] = NoTarget((s, i, e) => LibrarySearchManager.QueueSearch(
            s, i.ControllerId, "Realms Uncharted",
            "Elige hasta 4 tierras con nombres diferentes (van a tu mano)",
            LibrarySearchFilterKind.AnyLand, LibrarySearchDestination.Hand, 4, e,
            requireDifferentNames: true));
    }

    private static SpellEffectDefinition NoTarget(Action<GameState, StackItem, List<GameEvent>> resolve) =>
        new(TargetKind.None, string.Empty, resolve);
}
