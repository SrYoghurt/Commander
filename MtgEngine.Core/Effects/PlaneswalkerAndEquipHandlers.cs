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

    /// <summary>
    /// El jugador elige qué carta de su mano descarta y después roba una carta (dos si la descartada era una tierra).
    /// Con la mano vacía simplemente roba una carta.
    /// </summary>
    public static void ResolveWindgracePlusTwo(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        CardChoiceManager.Queue(
            state, item.ControllerId, "Lord Windgrace", "Elige una carta de tu mano para descartar",
            Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(),
            CardChoiceOperation.Discard, 1, 1, events,
            CardChoiceContinuations.DrawAfterDiscardFor(item.ControllerId));
    }

    public static void ResolveWindgraceMinusThree(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        var player = state.GetPlayer(item.ControllerId);
        var chosenIds = new List<int>();
        foreach (var targetId in item.TargetIds)
        {
            if (chosenIds.Count < 2
                && state.Cards.TryGetValue(targetId, out var card)
                && card.CurrentZone == Zone.Graveyard
                && CardTypeHelper.IsLand(card.Definition))
            {
                chosenIds.Add(targetId);
            }
        }

        foreach (var gyId in player.Graveyard.ToArray())
        {
            if (chosenIds.Count >= 2)
            {
                break;
            }

            if (!chosenIds.Contains(gyId) && CardTypeHelper.IsLand(state.GetCard(gyId).Definition))
            {
                chosenIds.Add(gyId);
            }
        }

        foreach (var landId in chosenIds)
        {
            PermanentLifecycleHelper.ReturnCardFromGraveyardToBattlefield(state, landId, player.PlayerId, entersTapped: false, events);
        }
    }

    public static void ResolveWindgraceUltimate(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        var destroyed = 0;
        foreach (var permId in state.Battlefield.ToArray())
        {
            if (destroyed >= 6)
            {
                break;
            }

            var perm = state.GetCard(permId);
            if (perm.ControllerId == item.ControllerId
                || CardTypeHelper.IsLand(perm.Definition)
                || CardCharacteristicEvaluator.HasKeyword(state, perm, "Indestructible"))
            {
                continue;
            }

            state.MoveCardZone(permId, Zone.Graveyard);
            events.Add(new ZoneChangedEvent(permId, Zone.Battlefield, Zone.Graveyard));
            destroyed++;
        }

        for (var i = 0; i < 6; i++)
        {
            var tokenDef = new CardDefinition
            {
                OracleId = "token:cat warrior",
                ScryfallId = string.Empty,
                Name = "Cat Warrior",
                TypeLine = "Creature Token — Cat Warrior",
                Types = ["Creature"],
                Subtypes = ["Cat", "Warrior"],
                Keywords = ["Forestwalk"],
                BasePower = "2",
                BaseToughness = "2",
                ImagePath = "images/tokens/cat_warrior.jpg"
            };
            var token = state.CreateCardInstance(tokenDef, item.ControllerId, Zone.Battlefield, isToken: true);
            token.HasSummoningSickness = true;
            events.Add(new PermanentEnteredBattlefieldEvent(token.InstanceId, token.Definition.Name, token.ControllerId, false));
        }
    }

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
            ["Legendary"]);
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

    public static void ResolveNissaSageMinusSeven(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        var count = 0;
        foreach (var id in state.Battlefield.ToArray())
        {
            if (count >= 6) break;
            var c = state.GetCard(id);
            if (c.ControllerId != item.ControllerId || !CardFaceHelper.IsLand(c)) continue;
            c.IsTapped = false;
            c.UntilEndOfTurnPowerBonus += 6;
            c.UntilEndOfTurnToughnessBonus += 6;
            events.Add(new PermanentTappedEvent(id, false));
            count++;
        }
    }
}
