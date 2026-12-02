using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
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
        List<GameEvent> events,
        string sourceName = "Búsqueda de tierras",
        bool basicOnly = false,
        int postResolveLifeDelta = 0)
    {
        var filterKind = allowedSubtypes is null
            ? LibrarySearchFilterKind.BasicLand
            : basicOnly
                ? LibrarySearchFilterKind.BasicLandWithSubtypes
                : LibrarySearchFilterKind.LandWithSubtypes;

        var (destination, maxSelect, prompt) = BuildLandSearchSpec(toBattlefield, toHand, entersTapped, allowedSubtypes, basicOnly);
        LibrarySearchManager.QueueSearch(
            state,
            playerId,
            sourceName,
            prompt,
            filterKind,
            destination,
            maxSelect,
            events,
            allowedSubtypes: allowedSubtypes,
            postResolveLifeDelta: postResolveLifeDelta);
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
            ImagePath = CardNameNormalizer.GetTokenImagePath(name)
        };

        var token = state.CreateCardInstance(tokenDef, controllerId, Zone.Battlefield, isToken: true);
        token.HasSummoningSickness = isCreature && !CardCharacteristicEvaluator.HasKeyword(token, "Haste");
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

    private static (LibrarySearchDestination Destination, int MaxSelect, string Prompt) BuildLandSearchSpec(
        int toBattlefield,
        int toHand,
        bool entersTapped,
        string[]? allowedSubtypes,
        bool basicOnly)
    {
        var desc = allowedSubtypes is null
            ? "tierra(s) básica(s)"
            : basicOnly
                ? $"tierra(s) básica(s) ({string.Join("/", allowedSubtypes)})"
                : $"tierra(s) ({string.Join("/", allowedSubtypes)})";

        if (toBattlefield > 0 && toHand > 0)
        {
            return (
                LibrarySearchDestination.SplitBattlefieldTappedAndHand,
                toBattlefield + toHand,
                $"Elige hasta {toBattlefield + toHand} {desc}: 1ª al campo girada, 2ª a tu mano");
        }

        if (toHand > 0)
        {
            return (LibrarySearchDestination.Hand, toHand, $"Elige hasta {toHand} {desc} (va a tu mano)");
        }

        var dest = entersTapped ? LibrarySearchDestination.BattlefieldTapped : LibrarySearchDestination.BattlefieldUntapped;
        var zoneLabel = entersTapped ? "al campo girada(s)" : "al campo";
        return (dest, toBattlefield, $"Elige hasta {toBattlefield} {desc} ({zoneLabel})");
    }
}
