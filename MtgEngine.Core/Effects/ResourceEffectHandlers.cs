using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Estrategias reutilizables de recursos (robo, maná temporal, ramp de tierras y utilidades compartidas).
/// </summary>
public static class ResourceEffectHandlers
{
    public static void DrawCards(GameState state, int playerId, int count, int lifeLoss, List<GameEvent> events)
    {
        var player = state.GetPlayer(playerId);
        for (var i = 0; i < count; i++)
        {
            if (player.Library.Count == 0)
            {
                break;
            }

            var topCardId = player.Library[^1];
            state.MoveCardZone(topCardId, Zone.Hand);
            events.Add(new ZoneChangedEvent(topCardId, Zone.Library, Zone.Hand));
            events.Add(new CardDrawnEvent(player.PlayerId, topCardId));
        }

        AdjustLife(player, -lifeLoss, events);
    }

    public static void AddMana(GameState state, int playerId, ManaColor color, int amount, List<GameEvent> events)
    {
        var player = state.GetPlayer(playerId);
        player.ManaPool.Add(color, amount);
        events.Add(new ManaAddedEvent(player.PlayerId, color, amount));
    }

    public static void RampLands(
        GameState state,
        int playerId,
        int toBattlefield,
        int toHand,
        bool entersTapped,
        string[]? allowedSubtypes,
        List<GameEvent> events)
    {
        var player = state.GetPlayer(playerId);
        MoveMatchingLands(state, player, toBattlefield, Zone.Battlefield, entersTapped, allowedSubtypes, events);
        MoveMatchingLands(state, player, toHand, Zone.Hand, entersTapped: false, allowedSubtypes, events);
        ShuffleList(player.Library);
    }

    public static void CreateToken(
        GameState state,
        int controllerId,
        string name,
        int power,
        int toughness,
        List<GameEvent> events,
        string typeLine = "Creature Token",
        string[]? keywords = null,
        string[]? supertypes = null)
    {
        var isCreature = typeLine.Contains("Creature", StringComparison.OrdinalIgnoreCase);
        var slug = name.Trim().ToLowerInvariant().Replace(' ', '_');
        var tokenDef = new CardDefinition
        {
            OracleId = $"token:{name.ToLowerInvariant()}",
            ScryfallId = string.Empty,
            Name = name,
            TypeLine = typeLine,
            Types = isCreature ? ["Creature"] : ["Artifact"],
            Subtypes = [name],
            Supertypes = supertypes ?? [],
            Keywords = keywords ?? [],
            BasePower = isCreature ? power.ToString() : null,
            BaseToughness = isCreature ? toughness.ToString() : null,
            ImagePath = $"images/tokens/{slug}.jpg"
        };

        var token = state.CreateCardInstance(tokenDef, controllerId, Zone.Battlefield, isToken: true);
        token.HasSummoningSickness = isCreature;
        events.Add(new PermanentEnteredBattlefieldEvent(token.InstanceId, token.Definition.Name, token.ControllerId, false));
    }

    public static void AdjustLife(PlayerState player, int delta, List<GameEvent> events)
    {
        if (delta == 0)
        {
            return;
        }

        var oldLife = player.Life;
        player.Life += delta;
        events.Add(new LifeChangedEvent(player.PlayerId, oldLife, player.Life));
    }

    public static void ShuffleList(List<int> ids)
    {
        var rng = Random.Shared;
        for (var i = ids.Count - 1; i > 0; i--)
        {
            var j = rng.Next(i + 1);
            (ids[i], ids[j]) = (ids[j], ids[i]);
        }
    }

    private static void MoveMatchingLands(
        GameState state,
        PlayerState player,
        int count,
        Zone destination,
        bool entersTapped,
        string[]? allowedSubtypes,
        List<GameEvent> events)
    {
        for (var found = 0; found < count; found++)
        {
            var matchId = FindMatchingLandId(state, player, allowedSubtypes);
            if (matchId is null)
            {
                return;
            }

            var card = state.GetCard(matchId.Value);
            state.MoveCardZone(card.InstanceId, destination);
            events.Add(new ZoneChangedEvent(card.InstanceId, Zone.Library, destination));
            if (destination != Zone.Battlefield)
            {
                continue;
            }

            card.ControllerId = player.PlayerId;
            card.IsTapped = entersTapped;
            events.Add(new PermanentEnteredBattlefieldEvent(card.InstanceId, card.Definition.Name, card.ControllerId, card.IsTapped));
        }
    }

    private static int? FindMatchingLandId(GameState state, PlayerState player, string[]? allowedSubtypes)
    {
        foreach (var id in player.Library)
        {
            var def = state.GetCard(id).Definition;
            if (!CardTypeHelper.IsLand(def))
            {
                continue;
            }

            if (allowedSubtypes is null)
            {
                if (def.Supertypes.Any(s => s.Equals("Basic", StringComparison.OrdinalIgnoreCase)))
                {
                    return id;
                }

                continue;
            }

            if (def.Subtypes.Any(st => allowedSubtypes.Contains(st, StringComparer.OrdinalIgnoreCase)))
            {
                return id;
            }
        }

        return null;
    }
}
