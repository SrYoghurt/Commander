using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Continuaciones interactivas para Season of Gathering, Rootcast Apprenticeship e Insatiable Frugivore (P-21).
/// </summary>
internal static class YgraCompletionOptionRules
{
    public const string SeasonOfGatheringKey = "ygra_season_of_gathering";
    public const string RootcastApprenticeshipKey = "ygra_rootcast_apprenticeship";
    public const string FrugivoreRepeatKey = "ygra_frugivore_repeat";

    public static void StartSeasonOfGathering(GameState state, int controllerId, int pawprintsLeft, List<GameEvent> events)
    {
        if (pawprintsLeft <= 0) return;
        var options = new List<string> { "Terminar" };
        if (pawprintsLeft >= 1) options.Add("{P}: +1/+1, Vigilance y Trample a criatura propia");
        if (pawprintsLeft >= 2) options.Add("{P}{P}: Destruir todos los artefactos");
        if (pawprintsLeft >= 2) options.Add("{P}{P}: Destruir todos los encantamientos");
        if (pawprintsLeft >= 3) options.Add("{P}{P}{P}: Robar igual a tu mayor fuerza");
        OptionChoiceManager.Queue(
            state, controllerId, "Season of Gathering",
            $"Elige modo ({pawprintsLeft} {{P}} restantes)", options,
            new OptionChoiceContinuation(SeasonOfGatheringKey, controllerId, [pawprintsLeft]), events);
    }

    public static void StartRootcastApprenticeship(GameState state, int controllerId, int remaining, List<GameEvent> events)
    {
        if (remaining <= 0) return;
        OptionChoiceManager.Queue(
            state, controllerId, "Rootcast Apprenticeship",
            $"Elige modo ({remaining} restante(s))",
            [
                "Poner dos contadores +1/+1 en criatura propia",
                "Crear copia de una ficha que controles",
                "Crear una ficha Squirrel 1/1 verde",
                "Un oponente sacrifica un artefacto no ficha"
            ],
            new OptionChoiceContinuation(RootcastApprenticeshipKey, controllerId, [remaining]), events);
    }

    public static void TriggerFrugivoreFoodLoop(GameState state, int controllerId, List<GameEvent> events)
    {
        ResourceEffectHandlers.CreateToken(state, controllerId, "Food", 0, 0, events, "Artifact Token — Food");
        if (state.GetPlayer(controllerId).Graveyard.Count < 3) return;
        OptionChoiceManager.Queue(
            state, controllerId, "Insatiable Frugivore",
            "¿Exiliar 3 cartas de tu cementerio para crear otro Food?",
            ["Sí, exiliar 3 y repetir", "No"],
            new OptionChoiceContinuation(FrugivoreRepeatKey, controllerId, []), events);
    }

    public static bool TryResolve(
        GameState state, OptionChoiceContinuation continuation, int selectedOptionIndex, List<GameEvent> events)
    {
        if (continuation.Key == SeasonOfGatheringKey)
        {
            ResolveSeason(state, continuation.ControllerId, continuation.Args[0], selectedOptionIndex, events);
            return true;
        }

        if (continuation.Key == RootcastApprenticeshipKey)
        {
            ResolveRootcast(state, continuation.ControllerId, continuation.Args[0], selectedOptionIndex, events);
            return true;
        }

        if (continuation.Key == FrugivoreRepeatKey)
        {
            if (selectedOptionIndex != 0) return true;
            var graveyard = state.GetPlayer(continuation.ControllerId).Graveyard;
            if (graveyard.Count < 3) return true;
            foreach (var id in graveyard.Take(3).ToArray())
            {
                state.MoveCardZone(id, Zone.Exile);
                events.Add(new ZoneChangedEvent(id, Zone.Graveyard, Zone.Exile));
            }
            TriggerFrugivoreFoodLoop(state, continuation.ControllerId, events);
            return true;
        }

        return false;
    }

    private static void ResolveSeason(GameState state, int controllerId, int pawprints, int index, List<GameEvent> events)
    {
        if (index == 0) return;
        var spent = 0;
        if (index == 1 && pawprints >= 1)
        {
            spent = 1;
            var remaining = pawprints - spent;
            var hasTarget = state.Battlefield.Any(id => SpellTargetValidator.IsTargetStillLegal(state, controllerId, TargetKind.ControlledCreature, id));
            if (hasTarget)
            {
                TargetChoiceManager.Queue(
                    state, controllerId, 0, "Season of Gathering",
                    "Elige una criatura que controles para darle +1/+1, Vigilance y Trample",
                    TargetKind.ControlledCreature, TargetChoiceEffectKind.SeasonBuffControlledCreature,
                    remaining, isOptional: false, events);
                return;
            }
        }
        else if (index == 2 && pawprints >= 2)
        {
            spent = 2;
            InteractionEffectHandlers.DestroyAllMatching(state, c => CardFaceHelper.HasType(c, "Artifact"), events);
        }
        else if (index == 3 && pawprints >= 2)
        {
            spent = 2;
            InteractionEffectHandlers.DestroyAllMatching(state, c => CardFaceHelper.HasType(c, "Enchantment"), events);
        }
        else if (index == 4 && pawprints >= 3)
        {
            spent = 3;
            var maxPower = state.Battlefield.Select(state.GetCard)
                .Where(c => c.ControllerId == controllerId && CardCharacteristicEvaluator.IsCreature(state, c))
                .Select(c => CardCharacteristicEvaluator.GetEffectivePower(state, c))
                .DefaultIfEmpty(0).Max();
            if (maxPower > 0) ResourceEffectHandlers.DrawCards(state, controllerId, maxPower, 0, events);
        }

        if (spent > 0 && pawprints - spent > 0)
            StartSeasonOfGathering(state, controllerId, pawprints - spent, events);
    }

    private static void ResolveRootcast(GameState state, int controllerId, int remaining, int index, List<GameEvent> events)
    {
        var nextRemaining = remaining - 1;
        if (index == 0)
        {
            if (state.Battlefield.Any(id => SpellTargetValidator.IsTargetStillLegal(state, controllerId, TargetKind.Creature, id)))
            {
                TargetChoiceManager.Queue(
                    state, controllerId, 0, "Rootcast Apprenticeship",
                    "Elige una criatura para poner dos contadores +1/+1",
                    TargetKind.Creature, TargetChoiceEffectKind.RootcastTwoCounters,
                    nextRemaining, isOptional: false, events);
                return;
            }
        }
        else if (index == 1)
        {
            var hasToken = state.Battlefield.Any(id =>
            {
                var c = state.GetCard(id);
                return c.ControllerId == controllerId && c.IsToken
                    && SpellTargetValidator.IsTargetStillLegal(state, controllerId, TargetKind.Permanent, id);
            });
            if (hasToken)
            {
                TargetChoiceManager.Queue(
                    state, controllerId, 0, "Rootcast Apprenticeship",
                    "Elige una ficha que controles para crear una copia",
                    TargetKind.Permanent, TargetChoiceEffectKind.RootcastCopyControlledToken,
                    nextRemaining, isOptional: false, events,
                    cardFilter: id => state.GetCard(id).ControllerId == controllerId && state.GetCard(id).IsToken);
                return;
            }
        }
        else if (index == 2)
        {
            TargetChoiceManager.Queue(
                state, controllerId, 0, "Rootcast Apprenticeship",
                "Elige un jugador para crear una ficha Squirrel 1/1 verde",
                TargetKind.Player, TargetChoiceEffectKind.RootcastPlayerSquirrelToken,
                nextRemaining, isOptional: false, events);
            return;
        }
        else if (index == 3)
        {
            if (state.Players.Any(p => p.PlayerId != controllerId && !p.HasLost))
            {
                TargetChoiceManager.Queue(
                    state, controllerId, 0, "Rootcast Apprenticeship",
                    "Elige un oponente para sacrificar un artefacto no ficha",
                    TargetKind.Player, TargetChoiceEffectKind.RootcastOpponentSacrificeArtifact,
                    nextRemaining, isOptional: false, events,
                    playerFilter: pid => pid != controllerId);
                return;
            }
        }

        if (nextRemaining > 0) StartRootcastApprenticeship(state, controllerId, nextRemaining, events);
    }
}
