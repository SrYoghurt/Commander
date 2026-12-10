using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

internal static class ProsperDeckSpellRegistry
{
    public static void Register(Dictionary<string, SpellEffectDefinition> map)
    {
        // P-24: hechizos de impulso, exilio y ventaja del mazo Prosper.
        map["Apex of Power"] = NoTarget(ResolveApexOfPower);
        map["Commune with Lava"] = NoTarget((s, i, e) => PermanentLifecycleHelper.ExileTopPlayable(
            s, i.ControllerId, i.XValue, ExilePlayExpiry.EndOfAllowedPlayerNextTurn, e));
        map["Galvanic Relay"] = NoTarget((s, i, e) => PermanentLifecycleHelper.ExileTopPlayable(
            s, i.ControllerId, 1, ExilePlayExpiry.EndOfAllowedPlayerNextTurn, e));
        map["Glimpse the Impossible"] = NoTarget(ResolveGlimpseTheImpossible);
        map["Ignite the Future"] = NoTarget((s, i, e) => PermanentLifecycleHelper.ExileTopPlayable(
            s, i.ControllerId, 3, ExilePlayExpiry.EndOfAllowedPlayerNextTurn, e,
            freeCast: i.CastFromZone == Zone.Graveyard));
        map["Inspired Tinkering"] = NoTarget(ResolveInspiredTinkering);
        map["March of Reckless Joy"] = new(TargetKind.None, string.Empty, ResolveMarchOfRecklessJoy,
            AdditionalCost: SpellAdditionalCostKind.ExileRedCards);
        map["Reckless Impulse"] = NoTarget((s, i, e) => PermanentLifecycleHelper.ExileTopPlayable(
            s, i.ControllerId, 2, ExilePlayExpiry.EndOfCurrentTurn, e));
        map["Zenith Festival"] = NoTarget((s, i, e) => PermanentLifecycleHelper.ExileTopPlayable(
            s, i.ControllerId, i.XValue, ExilePlayExpiry.EndOfAllowedPlayerNextTurn, e));
        map["Improvisation Capstone"] = new(TargetKind.None, string.Empty, ResolveImprovisationCapstone, ExileOnResolve: true);
        map["Bloodsoaked Insight // Sanguine Morass"] = new(TargetKind.Player, "Elige oponente objetivo",
            ResolveBloodsoakedInsight, ExtraTargetCheck: SpellCastRules.RequireOpponentPlayer);

        // P-24: rituales, aceleración y manipulación de cementerio/pila de Prosper.
        map["Seething Song"] = NoTarget((s, i, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Red, 5, e));
        map["Cabal Ritual"] = NoTarget(ResolveCabalRitual);
        map["Rite of Flame"] = NoTarget(ResolveRiteOfFlame);
        map["Mana Geyser"] = NoTarget(ResolveManaGeyser);
        map["Bubbling Muck"] = NoTarget((s, _, _) => s.BubblingMuckCountThisTurn++);
        map["Faithless Looting"] = NoTarget((s, i, e) => DeckSpellHandlers.DrawThenDiscard(s, i.ControllerId, 2, 2, 0, 0, e, "Faithless Looting"));
        map["Bonus Round"] = NoTarget((s, _, _) => s.BonusRoundCountThisTurn++);
        map["Past in Flames"] = NoTarget(ResolvePastInFlames);
        map["Tendrils of Agony"] = new(TargetKind.Player, "Elige jugador objetivo", ResolveTendrilsOfAgony);

        // P-24: hechizos modales de Prosper (Abrade, Jeska's Will, You Find Some Prisoners).
        map["Abrade"] = new(TargetKind.None, string.Empty, (_, _, _) => { }, Modes:
        [
            new("Hacer 3 daños a criatura objetivo", TargetKind.Creature, "Elige criatura objetivo",
                (s, i, e) => InteractionEffectHandlers.DamageTarget(s, i, 3, e)),
            new("Destruir artefacto objetivo", TargetKind.Artifact, "Elige artefacto objetivo",
                (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e))
        ]);

        map["Jeska's Will"] = new(TargetKind.None, string.Empty, (_, _, _) => { },
            AllowMultipleModesIfControlsCommander: true,
            Modes:
            [
                new("Agregar {R} por cada carta en la mano del oponente objetivo", TargetKind.Player, "Elige oponente objetivo",
                    ResolveJeskasWillMana, ExtraTargetCheck: SpellCastRules.RequireOpponentPlayer),
                new("Exiliar las 3 cartas superiores de tu biblioteca (jugables este turno)", TargetKind.None, string.Empty,
                    (s, i, e) => PermanentLifecycleHelper.ExileTopPlayable(s, i.ControllerId, 3, ExilePlayExpiry.EndOfCurrentTurn, e))
            ]);

        map["You Find Some Prisoners"] = new(TargetKind.None, string.Empty, (_, _, _) => { }, Modes:
        [
            new("Break Their Chains — Destruir artefacto objetivo", TargetKind.Artifact, "Elige artefacto objetivo",
                (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e)),
            new("Interrogate Them — Exiliar top 3 del oponente y elegir 1 jugable con cualquier maná", TargetKind.Player, "Elige oponente objetivo",
                ResolveYouFindSomePrisonersInterrogate, ExtraTargetCheck: SpellCastRules.RequireOpponentPlayer)
        ]);
    }

    private static void ResolveApexOfPower(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.CastFromZone == Zone.Hand)
            ResourceEffectHandlers.AddMana(state, item.ControllerId, ManaColor.Red, 10, events);
        PermanentLifecycleHelper.ExileTopPlayable(state, item.ControllerId, 7, ExilePlayExpiry.EndOfCurrentTurn, events,
            card => !CardTypeHelper.IsLand(card.Definition), freeCast: true);
    }

    private static void ResolveInspiredTinkering(GameState state, StackItem item, List<GameEvent> events)
    {
        PermanentLifecycleHelper.ExileTopPlayable(
            state, item.ControllerId, 3, ExilePlayExpiry.EndOfAllowedPlayerNextTurn, events);
        ResourceEffectHandlers.CreateTokens(state, item.ControllerId, 3, "Treasure", 0, 0, events,
            "Artifact Token — Treasure");
    }

    private static void ResolveMarchOfRecklessJoy(GameState state, StackItem item, List<GameEvent> events)
    {
        var exiledIds = PermanentLifecycleHelper.ExileTopPlayable(state, item.ControllerId, item.XValue,
            ExilePlayExpiry.EndOfAllowedPlayerNextTurn, events, permissionFilter: _ => false);
        CardChoiceManager.Queue(state, item.ControllerId, "March of Reckless Joy",
            "Elige hasta dos de esas cartas para poder jugarlas hasta el final de tu próximo turno",
            Zone.Exile, CardChoiceScope.Own,
            new CardChoiceFilter(IncludeCardIds: exiledIds, OnlyIncludedIds: true),
            CardChoiceOperation.GrantExilePlayPermission, 0, 2, events,
            grantedExilePlayPermission: new PlayFromExilePermission(
                item.ControllerId, ExilePlayExpiry.EndOfAllowedPlayerNextTurn, state.TurnNumber));
    }

    private static void ResolveGlimpseTheImpossible(GameState state, StackItem item, List<GameEvent> events)
    {
        var exiledIds = PermanentLifecycleHelper.ExileTopPlayable(state, item.ControllerId, 3,
            ExilePlayExpiry.EndOfCurrentTurn, events, linkedSourceId: item.SourceInstanceId);
        if (exiledIds.Count > 0)
            state.PendingDelayedEffects.Add(new PendingDelayedEffect(
                "glimpse_delayed_cleanup", item.SourceInstanceId, item.ControllerId, state.TurnNumber, exiledIds));
    }

    private static void ResolveCabalRitual(GameState state, StackItem item, List<GameEvent> events)
    {
        var hasThreshold = state.GetPlayer(item.ControllerId).Graveyard.Count(id => id != item.SourceInstanceId) >= 7;
        ResourceEffectHandlers.AddMana(state, item.ControllerId, ManaColor.Black, hasThreshold ? 5 : 3, events);
    }

    private static void ResolveRiteOfFlame(GameState state, StackItem item, List<GameEvent> events)
    {
        var copiesInGraveyards = state.Players.SelectMany(p => p.Graveyard)
            .Count(id => id != item.SourceInstanceId
                && state.GetCard(id).Definition.Name.Equals("Rite of Flame", StringComparison.OrdinalIgnoreCase));
        ResourceEffectHandlers.AddMana(state, item.ControllerId, ManaColor.Red, 2 + copiesInGraveyards, events);
    }

    private static void ResolveManaGeyser(GameState state, StackItem item, List<GameEvent> events)
    {
        var tappedOpponentLands = state.Battlefield.Count(id =>
        {
            var perm = state.GetCard(id);
            return perm.ControllerId != item.ControllerId && perm.IsTapped && CardFaceHelper.IsLand(perm);
        });
        if (tappedOpponentLands > 0)
            ResourceEffectHandlers.AddMana(state, item.ControllerId, ManaColor.Red, tappedOpponentLands, events);
    }

    private static void ResolvePastInFlames(GameState state, StackItem item, List<GameEvent> _)
    {
        var player = state.GetPlayer(item.ControllerId);
        foreach (var cardId in player.Graveyard)
        {
            if (cardId == item.SourceInstanceId) continue;
            var card = state.GetCard(cardId);
            if (CardTypeHelper.IsInstantOrSorcery(card.Definition))
                card.GrantedFlashbackUntilEndOfTurn = true;
        }
    }

    private static void ResolveTendrilsOfAgony(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0) return;
        var target = state.Players.FirstOrDefault(p => p.PlayerId == item.TargetIds[0] && !p.HasLost);
        if (target is null) return;
        ResourceEffectHandlers.AdjustLife(target, -2, events);
        ResourceEffectHandlers.AdjustLife(state, state.GetPlayer(item.ControllerId), 2, events);
    }

    private static void ResolveJeskasWillMana(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0) return;
        var opponent = state.Players.FirstOrDefault(p => p.PlayerId == item.TargetIds[0] && !p.HasLost);
        if (opponent is not null && opponent.Hand.Count > 0)
            ResourceEffectHandlers.AddMana(state, item.ControllerId, ManaColor.Red, opponent.Hand.Count, events);
    }

    private static void ResolveBloodsoakedInsight(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0) return;
        var opponent = state.Players.FirstOrDefault(p => p.PlayerId == item.TargetIds[0] && !p.HasLost);
        if (opponent is null) return;
        for (var n = 0; n < 3 && opponent.Library.Count > 0; n++)
        {
            var topId = opponent.Library[^1];
            state.MoveCardZone(topId, Zone.Exile);
            state.GetCard(topId).ExilePlayPermission = new PlayFromExilePermission(
                item.ControllerId, ExilePlayExpiry.EndOfAllowedPlayerNextTurn, state.TurnNumber, SpendManaAsAnyColor: true);
            events.Add(new ZoneChangedEvent(topId, Zone.Library, Zone.Exile));
        }
    }

    private static void ResolveYouFindSomePrisonersInterrogate(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0) return;
        var opponent = state.Players.FirstOrDefault(p => p.PlayerId == item.TargetIds[0] && !p.HasLost);
        if (opponent is null) return;
        var exiledIds = new List<int>();
        for (var n = 0; n < 3 && opponent.Library.Count > 0; n++)
        {
            var topId = opponent.Library[^1];
            state.MoveCardZone(topId, Zone.Exile);
            events.Add(new ZoneChangedEvent(topId, Zone.Library, Zone.Exile));
            exiledIds.Add(topId);
        }

        if (exiledIds.Count == 0) return;
        CardChoiceManager.Queue(state, item.ControllerId, "You Find Some Prisoners",
            "Elige 1 carta exiliada para jugarla hasta el final de tu próximo turno con maná de cualquier color",
            Zone.Exile, CardChoiceScope.AnyPlayer,
            new CardChoiceFilter(IncludeCardIds: exiledIds, OnlyIncludedIds: true),
            CardChoiceOperation.GrantExilePlayPermission, 1, 1, events,
            grantedExilePlayPermission: new PlayFromExilePermission(
                item.ControllerId, ExilePlayExpiry.EndOfAllowedPlayerNextTurn, state.TurnNumber, SpendManaAsAnyColor: true));
    }

    private static void ResolveImprovisationCapstone(GameState state, StackItem item, List<GameEvent> events)
    {
        var player = state.GetPlayer(item.ControllerId);
        decimal totalMv = 0;
        while (totalMv < 4 && player.Library.Count > 0)
        {
            var topId = player.Library[^1];
            var card = state.GetCard(topId);
            state.MoveCardZone(topId, Zone.Exile);
            if (!CardTypeHelper.IsLand(card.Definition))
                card.ExilePlayPermission = new PlayFromExilePermission(
                    item.ControllerId, ExilePlayExpiry.EndOfCurrentTurn, state.TurnNumber, FreeCast: true);
            events.Add(new ZoneChangedEvent(topId, Zone.Library, Zone.Exile));
            totalMv += card.Definition.ManaValue;
        }

        if (!item.IsCopy && !player.ParadigmExiledCardIds.Contains(item.SourceInstanceId))
            player.ParadigmExiledCardIds.Add(item.SourceInstanceId);
    }

    private static SpellEffectDefinition NoTarget(Action<GameState, StackItem, List<GameEvent>> resolve) =>
        new(TargetKind.None, string.Empty, resolve);
}
