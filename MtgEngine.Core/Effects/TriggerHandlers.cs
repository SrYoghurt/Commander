using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Resolvers reutilizables para triggers de comandantes y staples Nivel 4.
/// </summary>
public static class TriggerHandlers
{
    /// <summary>
    /// Korvold: el controlador elige otro permanente que controle y lo sacrifica.
    /// Si no controla otro permanente no sucede nada (no hay penalización).
    /// </summary>
    public static void ResolveKorvoldSacrificeOther(GameState state, StackItem item, List<GameEvent> events)
    {
        CardChoiceManager.Queue(
            state, item.ControllerId, "Korvold, Fae-Cursed King", "Elige otro permanente que controles para sacrificarlo",
            Zone.Battlefield, CardChoiceScope.Own, new CardChoiceFilter(ExcludeCardIds: [item.SourceInstanceId]),
            CardChoiceOperation.Sacrifice, 1, 1, events);
    }

    public static void ResolveKorvoldOnSacrifice(GameState state, StackItem item, List<GameEvent> events)
    {
        if (state.Cards.TryGetValue(item.SourceInstanceId, out var korvold) && korvold.CurrentZone == Zone.Battlefield)
        {
            korvold.Counters[CounterType.PlusOnePlusOne] = korvold.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne, 0) + 1;
        }

        ResourceEffectHandlers.DrawCards(state, item.ControllerId, 1, 0, events);
    }

    public static void ResolveKujaEndStep(GameState state, StackItem item, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(item.SourceInstanceId, out var kuja)
            || kuja.CurrentZone != Zone.Battlefield
            || kuja.IsTransformed)
        {
            return;
        }

        var tokenDef = new CardDefinition
        {
            OracleId = "token:wizard",
            ScryfallId = string.Empty,
            Name = "Wizard",
            TypeLine = "Creature Token — Wizard",
            Types = ["Creature"],
            Subtypes = ["Wizard"],
            BasePower = "0",
            BaseToughness = "1",
            ImagePath = "images/tokens/wizard.jpg"
        };

        var token = state.CreateCardInstance(tokenDef, item.ControllerId, Zone.Battlefield, isToken: true);
        token.IsTapped = true;
        token.HasSummoningSickness = true;
        events.Add(new PermanentEnteredBattlefieldEvent(token.InstanceId, token.Definition.Name, token.ControllerId, true));

        var wizardCount = state.Battlefield.Count(id =>
        {
            var c = state.GetCard(id);
            return c.ControllerId == item.ControllerId
                && c.Definition.Subtypes.Any(st => st.Equals("Wizard", StringComparison.OrdinalIgnoreCase));
        });

        if (wizardCount >= 4)
        {
            kuja.IsTransformed = true;
            events.Add(new PermanentTransformedEvent(kuja.InstanceId, "Trance Kuja, Fate Defied"));
        }
    }

    public static void ResolveKujaWizardPing(GameState state, StackItem item, List<GameEvent> events)
    {
        var hasTranceKuja = state.Battlefield.Any(id =>
        {
            var c = state.GetCard(id);
            return c.ControllerId == item.ControllerId
                && c.IsTransformed
                && c.Definition.Name.StartsWith("Kuja, Genome Sorcerer", StringComparison.OrdinalIgnoreCase);
        });

        DamageEachOpponent(state, item.SourceInstanceId, item.ControllerId, hasTranceKuja ? 2 : 1, events);
    }

    public static void ResolveValgavothDraw(GameState state, StackItem item, List<GameEvent> events)
    {
        if (state.Cards.TryGetValue(item.SourceInstanceId, out var valgavoth) && valgavoth.CurrentZone == Zone.Battlefield)
        {
            valgavoth.Counters[CounterType.PlusOnePlusOne] = valgavoth.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne, 0) + 1;
        }

        ResourceEffectHandlers.DrawCards(state, item.ControllerId, 1, 0, events);
    }

    /// <summary>
    /// Zethi: el controlador elige de cero a dos instantáneos de su cementerio para exiliarlos con un contador Kick.
    /// El máximo de 2 se conserva porque el motor no expone cuántas veces se pagó multikicker.
    /// </summary>
    public static void ResolveZethiEtb(GameState state, StackItem item, List<GameEvent> events)
    {
        CardChoiceManager.Queue(
            state, item.ControllerId, "Zethi, Arcane Blademaster", "Elige hasta 2 instantáneos de tu cementerio para exiliarlos",
            Zone.Graveyard, CardChoiceScope.Own, new CardChoiceFilter(Types: ["Instant"]),
            CardChoiceOperation.Exile, 0, 2, events,
            CardChoiceContinuations.MarkKickCountersFor(item.ControllerId));
    }

    public static void ResolveZethiAttack(GameState state, StackItem item, List<GameEvent> events)
    {
        var player = state.GetPlayer(item.ControllerId);
        foreach (var exileId in player.Exile.ToArray())
        {
            var exiled = state.GetCard(exileId);
            if (exiled.Counters.GetValueOrDefault(CounterType.Kick, 0) <= 0)
            {
                continue;
            }

            if (SpellEffectRegistry.GetTargetKind(exiled.Definition.Name) != TargetKind.None)
            {
                continue;
            }

            var copyItem = new StackItem
            {
                StackItemId = state.AllocateStackItemId(),
                SourceInstanceId = exiled.InstanceId,
                ControllerId = player.PlayerId,
                IsSpell = true,
                DisplayLabel = $"{exiled.Definition.Name} (Copia Zethi)"
            };
            SpellEffectRegistry.TryResolve(state, copyItem, exiled.Definition.Name, events);
        }
    }

    /// <summary>
    /// The Gitrog Monster: el controlador puede elegir una tierra para sacrificar; si no elige ninguna
    /// (o no controla tierras), se sacrifica The Gitrog Monster.
    /// </summary>
    public static void ResolveGitrogUpkeep(GameState state, StackItem item, List<GameEvent> events)
    {
        CardChoiceManager.Queue(
            state, item.ControllerId, "The Gitrog Monster",
            "Elige una tierra para sacrificar, o ninguna para sacrificar a The Gitrog Monster",
            Zone.Battlefield, CardChoiceScope.Own, new CardChoiceFilter(Types: ["Land"]),
            CardChoiceOperation.Sacrifice, 0, 1, events,
            CardChoiceContinuations.SacrificeSourceUnlessChosenFor(item.ControllerId, item.SourceInstanceId));
    }

    public static void ResolveLumraEtb(GameState state, StackItem item, List<GameEvent> events)
    {
        PermanentLifecycleHelper.MillCards(state, item.ControllerId, 4, events);
        var player = state.GetPlayer(item.ControllerId);
        foreach (var gyId in player.Graveyard.ToArray())
        {
            if (CardTypeHelper.IsLand(state.GetCard(gyId).Definition))
            {
                PermanentLifecycleHelper.ReturnCardFromGraveyardToBattlefield(state, gyId, player.PlayerId, entersTapped: true, events);
            }
        }
    }

    public static void ResolveAvengerEtb(GameState state, StackItem item, List<GameEvent> events)
    {
        var lands = state.Battlefield.Count(id =>
        {
            var c = state.GetCard(id);
            return c.ControllerId == item.ControllerId && CardTypeHelper.IsLand(c.Definition);
        });

        for (var i = 0; i < lands; i++)
        {
            ResourceEffectHandlers.CreateToken(state, item.ControllerId, "Plant", 0, 1, events);
        }
    }

    public static void ResolveAvengerLandfall(GameState state, StackItem item, List<GameEvent> _)
    {
        foreach (var id in state.Battlefield)
        {
            var c = state.GetCard(id);
            if (c.ControllerId == item.ControllerId && c.Definition.Subtypes.Any(st => st.Equals("Plant", StringComparison.OrdinalIgnoreCase)))
            {
                c.Counters[CounterType.PlusOnePlusOne] = c.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne, 0) + 1;
            }
        }
    }

    public static void DamageEachOpponent(GameState state, int sourceId, int controllerId, int amount, List<GameEvent> events)
    {
        var source = state.Cards.GetValueOrDefault(sourceId);
        foreach (var player in state.Players)
        {
            if (player.PlayerId == controllerId || player.HasLost)
            {
                continue;
            }

            var finalDmg = DamageReplacementCalculator.ComputeModifiedDamage(state, source, player.PlayerId, amount, isCombatDamage: false);
            ResourceEffectHandlers.AdjustLife(player, -finalDmg, events);
            events.Add(new DamageDealtEvent(sourceId, player.PlayerId, finalDmg, IsCombatDamage: false, IsCommanderDamage: false));
        }
    }

    public static void DamageDefaultOpponent(GameState state, int sourceId, int controllerId, int amount, List<GameEvent> events)
    {
        var opponent = state.Players
            .Where(p => p.PlayerId != controllerId && !p.HasLost)
            .OrderByDescending(p => p.Life)
            .FirstOrDefault();
        if (opponent is null)
        {
            return;
        }

        ResourceEffectHandlers.AdjustLife(opponent, -amount, events);
        events.Add(new DamageDealtEvent(sourceId, opponent.PlayerId, amount, IsCombatDamage: false, IsCommanderDamage: false));
    }
}
