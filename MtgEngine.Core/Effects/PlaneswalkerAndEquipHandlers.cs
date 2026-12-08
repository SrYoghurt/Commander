using System.Text.RegularExpressions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Resolvers reutilizables para habilidades activadas de Planeswalkers, Equip y permanentes de mesa.
/// </summary>
public static partial class PlaneswalkerAndEquipHandlers
{
    private static readonly string[] PermanentCardTypes = ["Artifact", "Creature", "Enchantment", "Land", "Planeswalker", "Battle"];

    [GeneratedRegex(@"Equip\s+(\{[^\r\n\(\)]+\})", RegexOptions.IgnoreCase)]
    private static partial Regex EquipCostRegex();

    public static bool TryGetEquipAbility(CardDefinition definition, out ActivatedAbilityDefinition ability)
    {
        ability = null!;
        if (!definition.Subtypes.Any(s => s.Equals("Equipment", StringComparison.OrdinalIgnoreCase))
            || string.IsNullOrWhiteSpace(definition.OracleText))
        {
            return false;
        }

        var match = EquipCostRegex().Match(definition.OracleText);
        if (!match.Success)
        {
            return false;
        }

        var equipCost = match.Groups[1].Value.Trim();
        ability = new ActivatedAbilityDefinition(
            Index: 0,
            Label: $"Equip {equipCost}",
            ManaCost: equipCost,
            SorcerySpeedOnly: true,
            TargetKind: TargetKind.ControlledCreature,
            Resolve: (state, item, _, events) =>
            {
                if (item.TargetIds.Count > 0)
                {
                    PermanentLifecycleHelper.AttachEquipment(state, item.SourceInstanceId, item.TargetIds[0], events);
                }
            });
        return true;
    }

    public static void ResolveWindgracePlusTwo(GameState state, StackItem item, ManaColor? _, List<GameEvent> events) =>
        CardChoiceManager.Queue(
            state, item.ControllerId, "Lord Windgrace", "Elige una carta de tu mano para descartar",
            Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(),
            CardChoiceOperation.Discard, 1, 1, events,
            CardChoiceContinuations.DrawAfterDiscardFor(item.ControllerId));

    public static void ResolveWindgraceMinusThree(GameState state, StackItem item, ManaColor? _, List<GameEvent> events) =>
        CardChoiceManager.Queue(
            state, item.ControllerId, "Lord Windgrace", "Elige hasta 2 tierras de tu cementerio para devolverlas al campo de batalla",
            Zone.Graveyard, CardChoiceScope.Own, new CardChoiceFilter(Types: ["Land"]),
            CardChoiceOperation.ReturnToBattlefield, 0, 2, events);

    public static void ResolveWindgraceUltimate(GameState state, StackItem item, ManaColor? _, List<GameEvent> events) =>
        CardChoiceManager.Queue(
            state, item.ControllerId, "Lord Windgrace", "Elige hasta 6 permanentes no-tierra para destruirlos",
            Zone.Battlefield, CardChoiceScope.AnyPlayer, new CardChoiceFilter(ExcludeTypes: ["Land"], RequireTargetable: true),
            CardChoiceOperation.Destroy, 0, 6, events,
            CardChoiceContinuations.CreateCatWarriorTokensFor(item.ControllerId, 6));

    /// <summary>
    /// Nissa, Vital Force -3: el jugador elige una carta de permanente de su cementerio para devolverla a su mano.
    /// Se elige al resolver (no se fija como objetivo al activar) porque no existe un TargetKind para ese caso.
    /// </summary>
    public static void ResolveNissaVitalForceMinusThree(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        CardChoiceManager.Queue(
            state, item.ControllerId, "Nissa, Vital Force", "Elige una carta de permanente de tu cementerio para devolverla a tu mano",
            Zone.Graveyard, CardChoiceScope.Own, new CardChoiceFilter(Types: PermanentCardTypes),
            CardChoiceOperation.ReturnToHand, 1, 1, events);
    }

    public static void ResolveWrennPlusOne(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        var player = state.GetPlayer(item.ControllerId);
        for (var i = 0; i < 4; i++)
        {
            if (player.Library.Count == 0)
            {
                break;
            }

            var topId = player.Library[^1];
            var dest = CardTypeHelper.IsLand(state.GetCard(topId).Definition) ? Zone.Hand : Zone.Graveyard;
            state.MoveCardZone(topId, dest);
            events.Add(new ZoneChangedEvent(topId, Zone.Library, dest));
        }
    }

    public static void ResolveWrennZero(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        var player = state.GetPlayer(item.ControllerId);
        foreach (var cardId in player.Hand.ToArray())
        {
            var card = state.GetCard(cardId);
            if (!CardTypeHelper.IsLand(card.Definition))
            {
                continue;
            }

            state.MoveCardZone(cardId, Zone.Battlefield);
            card.ControllerId = player.PlayerId;
            card.IsTapped = true;
            events.Add(new ZoneChangedEvent(cardId, Zone.Hand, Zone.Battlefield));
            events.Add(new PermanentEnteredBattlefieldEvent(cardId, card.Definition.Name, card.ControllerId, true));
        }
    }

    public static void ResolveDarkDepthsRemoveIce(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(item.SourceInstanceId, out var depths) || depths.CurrentZone != Zone.Battlefield)
        {
            return;
        }

        var current = depths.Counters.GetValueOrDefault(CounterType.Ice, 0);
        if (current > 0)
        {
            depths.Counters[CounterType.Ice] = current - 1;
        }

        if (depths.Counters.GetValueOrDefault(CounterType.Ice, 0) > 0)
        {
            return;
        }

        PermanentLifecycleHelper.SacrificePermanent(state, depths.InstanceId, events);
        ResourceEffectHandlers.CreateToken(
            state,
            item.ControllerId,
            "Marit Lage",
            20,
            20,
            events,
            "Legendary Creature Token — Avatar",
            ["Flying", "Indestructible"],
            ["Legendary"],
            colors: ["B"]);
    }

    public static void ResolveNissaSagePlusOne(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        var player = state.GetPlayer(item.ControllerId);
        if (player.Library.Count == 0) return;
        var topId = player.Library[^1];
        var top = state.GetCard(topId);
        var isLand = CardTypeHelper.IsLand(top.Definition);
        var dest = isLand ? Zone.Battlefield : Zone.Hand;
        state.MoveCardZone(topId, dest);
        if (isLand) top.ControllerId = player.PlayerId;
        events.Add(new ZoneChangedEvent(topId, Zone.Library, dest));
        if (isLand) events.Add(new PermanentEnteredBattlefieldEvent(topId, top.Definition.Name, player.PlayerId, false));
    }

    public static void ResolveNissaSageMinusSeven(GameState state, StackItem item, ManaColor? _, List<GameEvent> events) =>
        CardChoiceManager.Queue(
            state, item.ControllerId, "Nissa, Sage Animist", "Elige hasta 6 tierras que controles para enderezarlas y convertirlas en Elementals 6/6",
            Zone.Battlefield, CardChoiceScope.Own, new CardChoiceFilter(Types: ["Land"]),
            CardChoiceOperation.SelectOnly, 0, 6, events,
            CardChoiceContinuations.AnimateLandsPermanentlyFor(item.ControllerId, 6, 6));
}
