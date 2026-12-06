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
        for (var i = 0; i < count; i++) DrawSingleCard(state, player, events);
        AdjustLife(player, -lifeLoss, events);
    }

    /// <summary>
    /// Ejecuta un robo de carta respetando reemplazos de robo activos (ej. Abundance).
    /// </summary>
    public static void DrawSingleCard(GameState state, PlayerState player, List<GameEvent> events)
    {
        if (player.AbundancePreference != AbundanceDrawMode.Normal && ControlsCard(state, player.PlayerId, "Abundance"))
        {
            ResolveAbundanceDraw(state, player, player.AbundancePreference == AbundanceDrawMode.Land, events);
            return;
        }

        if (player.Library.Count == 0)
        {
            player.AttemptedDrawFromEmptyLibrary = true;
            return;
        }

        var topCardId = player.Library[^1];
        state.MoveCardZone(topCardId, Zone.Hand);
        player.CardsDrawnThisTurn++;
        events.Add(new ZoneChangedEvent(topCardId, Zone.Library, Zone.Hand));
        events.Add(new CardDrawnEvent(player.PlayerId, topCardId));
    }

    private static void ResolveAbundanceDraw(GameState state, PlayerState player, bool wantLand, List<GameEvent> events)
    {
        var revealed = new List<int>();
        int? matchId = null;

        while (player.Library.Count > 0)
        {
            var topId = player.Library[^1];
            player.Library.RemoveAt(player.Library.Count - 1);
            var isLand = CardTypeHelper.IsLand(state.GetCard(topId).Definition);
            if (isLand == wantLand)
            {
                matchId = topId;
                break;
            }

            revealed.Add(topId);
        }

        foreach (var cardId in revealed) player.Library.Insert(0, cardId);
        if (matchId is not int foundId) return;

        player.Library.Add(foundId);
        state.MoveCardZone(foundId, Zone.Hand);
        events.Add(new ZoneChangedEvent(foundId, Zone.Library, Zone.Hand));
    }

    private static bool ControlsCard(GameState state, int controllerId, string cardName) =>
        state.Battlefield.Any(id =>
        {
            var perm = state.GetCard(id);
            return perm.ControllerId == controllerId
                && CardFaceHelper.GetName(perm).Equals(cardName, StringComparison.OrdinalIgnoreCase);
        });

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

    private static readonly HashSet<string> AcademyManufactorTokenTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "Clue", "Food", "Treasure"
    };

    public static void CreateToken(
        GameState state,
        int controllerId,
        string name,
        int power,
        int toughness,
        List<GameEvent> events,
        string typeLine = "Creature Token",
        string[]? keywords = null,
        string[]? supertypes = null,
        bool applyReplacement = true,
        bool entersTapped = false)
    {
        if (applyReplacement && AcademyManufactorTokenTypes.Contains(name))
        {
            var manufactors = CountAcademyManufactors(state, controllerId);
            if (manufactors > 0)
            {
                var sets = Math.Min(27, (int)Math.Pow(3, manufactors - 1));
                for (var s = 0; s < sets; s++)
                {
                    CreateToken(state, controllerId, "Clue", 0, 0, events, "Artifact Token — Clue", applyReplacement: false);
                    CreateToken(state, controllerId, "Food", 0, 0, events, "Artifact Token — Food", applyReplacement: false);
                    CreateToken(state, controllerId, "Treasure", 0, 0, events, "Artifact Token — Treasure", applyReplacement: false);
                }
                AddChatterfangSquirrels(state, controllerId, sets * 3, events);
                return;
            }
        }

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
        token.IsTapped = entersTapped;
        token.HasSummoningSickness = isCreature && !CardCharacteristicEvaluator.HasKeyword(token, "Haste");
        events.Add(new PermanentEnteredBattlefieldEvent(token.InstanceId, token.Definition.Name, token.ControllerId, entersTapped));
        if (applyReplacement) AddChatterfangSquirrels(state, controllerId, 1, events);
    }

    private static void AddChatterfangSquirrels(GameState state, int controllerId, int count, List<GameEvent> events)
    {
        if (count <= 0 || !ControlsCard(state, controllerId, "Chatterfang, Squirrel General")) return;
        for (var i = 0; i < count; i++)
            CreateToken(state, controllerId, "Squirrel", 1, 1, events, "Creature Token — Squirrel", applyReplacement: false);
    }

    public static void AdjustLife(GameState state, PlayerState player, int delta, List<GameEvent> events)
    {
        if (delta > 0 && !StaticPermissionRules.CanPlayerGainLife(state, player.PlayerId)) return;
        AdjustLife(player, delta, events);
    }

    public static void AdjustLife(PlayerState player, int delta, List<GameEvent> events)
    {
        if (delta == 0 || player.LifeTotalCantChangeUntilNextTurn) return;
        var oldLife = player.Life;
        player.Life += delta;
        if (delta < 0) player.LifeLostThisTurn += -delta;
        events.Add(new LifeChangedEvent(player.PlayerId, oldLife, player.Life));
    }

    private static int CountAcademyManufactors(GameState state, int controllerId) =>
        state.Battlefield.Count(id =>
        {
            var perm = state.GetCard(id);
            return perm.ControllerId == controllerId
                && CardFaceHelper.GetName(perm).Equals("Academy Manufactor", StringComparison.OrdinalIgnoreCase);
        });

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
