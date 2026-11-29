using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Resolvers reutilizables para triggers de comandantes y staples Nivel 4.
/// </summary>
public static class TriggerHandlers
{
    public static void ResolveKorvoldSacrificeOther(GameState state, StackItem item, List<GameEvent> events)
    {
        var victimId = PickExpendablePermanent(state, item.ControllerId, item.SourceInstanceId);
        if (victimId is int id)
        {
            PermanentLifecycleHelper.SacrificePermanent(state, id, events);
        }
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

    public static void ResolveZethiEtb(GameState state, StackItem item, List<GameEvent> events)
    {
        var player = state.GetPlayer(item.ControllerId);
        var instants = player.Graveyard
            .Where(id => CardTypeHelper.HasType(state.GetCard(id).Definition, "Instant"))
            .Take(2)
            .ToArray();

        foreach (var id in instants)
        {
            var card = state.GetCard(id);
            state.MoveCardZone(id, Zone.Exile);
            card.Counters[CounterType.Kick] = 1;
            events.Add(new ZoneChangedEvent(id, Zone.Graveyard, Zone.Exile));
        }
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

    public static void ResolveGitrogUpkeep(GameState state, StackItem item, List<GameEvent> events)
    {
        var landId = state.Battlefield.FirstOrDefault(id =>
        {
            var c = state.GetCard(id);
            return c.ControllerId == item.ControllerId && CardTypeHelper.IsLand(c.Definition);
        });

        if (landId != 0)
        {
            PermanentLifecycleHelper.SacrificePermanent(state, landId, events);
            return;
        }

        PermanentLifecycleHelper.SacrificePermanent(state, item.SourceInstanceId, events);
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

    private static int? PickExpendablePermanent(GameState state, int controllerId, int excludedId)
    {
        var candidates = state.Battlefield
            .Where(id => id != excludedId && state.GetCard(id).ControllerId == controllerId)
            .Select(state.GetCard)
            .OrderBy(c => c.Definition.Name.Equals("Treasure", StringComparison.OrdinalIgnoreCase) ? 0
                : c.IsToken ? 1
                : c.IsCommander ? 3 : 2)
            .ThenBy(c => c.Definition.ManaValue)
            .ToArray();
        return candidates.Length > 0 ? candidates[0].InstanceId : null;
    }
}
