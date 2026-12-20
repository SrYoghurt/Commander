using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Events;
using MtgEngine.Core.Scripting;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Gestiona elecciones pendientes de objetivo para disparadores, scripts Forge y copias de hechizos (Zethi).
/// Si hay un único objetivo obligatorio se aplica sin prompt.
/// </summary>
public static partial class TargetChoiceManager
{
    public static void Queue(
        GameState state, int chooserId, int sourceInstanceId, string sourceName, string promptText,
        TargetKind targetKind, TargetChoiceEffectKind effectKind, int amount, bool isOptional, List<GameEvent> events,
        Func<int, bool>? playerFilter = null, Func<int, bool>? cardFilter = null)
    {
        QueueInternal(state, chooserId, sourceInstanceId, sourceName, promptText, targetKind, effectKind, amount, isOptional, null, null, events, playerFilter, cardFilter);
    }

    public static void QueueScriptStep(
        GameState state, StackItem item, string sourceName, ScriptStep step, List<GameEvent> events)
    {
        var prompt = string.IsNullOrWhiteSpace(step.TargetPrompt) ? "Elige un objetivo" : step.TargetPrompt;
        QueueInternal(state, item.ControllerId, item.SourceInstanceId, sourceName, prompt,
            step.TargetKind, TargetChoiceEffectKind.ExecuteScriptStep, 0, isOptional: false, item, step, events);
    }

    public static void QueueSpellCopy(
        GameState state, int chooserId, CardInstance exiledSpell, string sourceName, TargetKind targetKind, List<GameEvent> events)
    {
        var prompt = $"Elige objetivo para lanzar copia de {exiledSpell.Definition.Name}";
        QueueInternal(state, chooserId, exiledSpell.InstanceId, $"{sourceName} → {exiledSpell.Definition.Name}", prompt,
            targetKind, TargetChoiceEffectKind.CastSpellCopy, 0, isOptional: true, null, null, events);
    }

    public static void QueueStackTarget(
        GameState state, StackItem item, TargetKind targetKind, string prompt, List<GameEvent> events) =>
        QueueInternal(state, item.ControllerId, item.SourceInstanceId,
            item.DisplayLabel ?? CardFaceHelper.GetName(state.GetCard(item.SourceInstanceId)), prompt,
            targetKind, TargetChoiceEffectKind.SetStackTarget, 0, isOptional: false, item, null, events);

    public static void CastSpellCopyOnStack(
        GameState state, int controllerId, int sourceCardId, IReadOnlyList<int> targetIds, string sourceLabel, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(sourceCardId, out var card)) return;
        var player = state.GetPlayer(controllerId);
        player.SpellsCastThisTurn++;
        if (CardTypeHelper.IsInstantOrSorcery(card.Definition)) player.InstantSorceryCastThisTurn++;
        if (CardTypeHelper.HasColor(card.Definition, "U") || CardTypeHelper.HasColor(card.Definition, "B"))
            player.CastBlueOrBlackSpellThisTurn = true;

        var copyItem = new StackItem
        {
            StackItemId = state.AllocateStackItemId(),
            SourceInstanceId = card.InstanceId,
            ControllerId = controllerId,
            IsSpell = true,
            IsCopy = true,
            DisplayLabel = $"{card.Definition.Name} (Copia {sourceLabel})",
            TargetIds = targetIds
        };
        state.Stack.Add(copyItem);
        events.Add(new SpellPutOnStackEvent(copyItem.StackItemId, card.InstanceId, controllerId, targetIds, Zone.Exile, NoManaSpent: true));
    }

    public static string? Validate(GameState state, ResolveTargetChoiceAction action)
    {
        var pending = Find(state, action.ChoiceId, action.PlayerId);
        if (pending is null) return "No existe una elección de objetivo pendiente para este jugador.";

        if (action.TargetId is not int targetId)
            return pending.IsOptional ? null : "Debes elegir un objetivo válido.";

        if (action.TargetIsPlayer)
        {
            var alive = state.Players.Any(p => p.PlayerId == targetId && !p.HasLost);
            return pending.EligiblePlayerIds.Contains(targetId) && alive
                ? null
                : "El jugador objetivo no es válido para esta elección.";
        }

        var nonPlayerKind = pending.TargetKind == TargetKind.CreatureOrPlayer ? TargetKind.CreatureOrPlaneswalker : pending.TargetKind;
        return pending.EligibleCardIds.Contains(targetId)
            && SpellTargetValidator.IsTargetStillLegal(state, pending.PlayerId, nonPlayerKind, targetId)
            ? null
            : "El objetivo seleccionado no es válido o ya no es legal.";
    }

    public static void Execute(GameState state, ResolveTargetChoiceAction action, List<GameEvent> events)
    {
        var pending = Find(state, action.ChoiceId, action.PlayerId)
            ?? throw new InvalidOperationException("Elección de objetivo pendiente inexistente.");
        state.PendingTargetChoices.Remove(pending);

        if (action.TargetId is int targetId)
            Apply(state, pending, targetId, action.TargetIsPlayer, events);
        else if (pending.EffectKind == TargetChoiceEffectKind.HazelBrewmasterExileAndFood)
            ResourceEffectHandlers.CreateToken(state, pending.PlayerId, "Food", 0, 0, events, "Artifact Token — Food");
        else if (pending.EffectKind == TargetChoiceEffectKind.CastFreeExiledSpell)
            FreeCastPromptRules.ApplyDeclineById(state, pending.SourceInstanceId, pending.Amount, events);
    }

    private static void QueueInternal(
        GameState state, int chooserId, int sourceInstanceId, string sourceName, string promptText,
        TargetKind targetKind, TargetChoiceEffectKind effectKind, int amount, bool isOptional,
        StackItem? pendingStackItem, ScriptStep? pendingScriptStep, List<GameEvent> events,
        Func<int, bool>? playerFilter = null, Func<int, bool>? cardFilter = null)
    {
        var eligiblePlayers = GetEligiblePlayerIds(state, targetKind);
        if (playerFilter is not null) eligiblePlayers = eligiblePlayers.Where(playerFilter).ToArray();
        var eligibleCards = GetEligibleCardIds(state, chooserId, targetKind);
        if (cardFilter is not null) eligibleCards = eligibleCards.Where(cardFilter).ToArray();
        var totalEligible = eligiblePlayers.Length + eligibleCards.Length;
        if (totalEligible == 0)
        {
            if (effectKind == TargetChoiceEffectKind.HazelBrewmasterExileAndFood)
                ResourceEffectHandlers.CreateToken(state, chooserId, "Food", 0, 0, events, "Artifact Token — Food");
            else if (effectKind == TargetChoiceEffectKind.CastFreeExiledSpell)
                FreeCastPromptRules.ApplyDeclineById(state, sourceInstanceId, amount, events);
            return;
        }

        var choice = new PendingTargetChoice(
            state.AllocateChoiceId(), chooserId, sourceInstanceId, sourceName, promptText,
            targetKind, effectKind, amount, isOptional, eligiblePlayers, eligibleCards,
            pendingStackItem, pendingScriptStep);

        if (!isOptional && totalEligible == 1)
        {
            var isPlayer = eligiblePlayers.Length == 1;
            Apply(state, choice, isPlayer ? eligiblePlayers[0] : eligibleCards[0], isPlayer, events);
            return;
        }

        state.PendingTargetChoices.Add(choice);
    }

    private static PendingTargetChoice? Find(GameState state, int choiceId, int playerId) =>
        state.PendingTargetChoices.FirstOrDefault(c => c.ChoiceId == choiceId && c.PlayerId == playerId);

    private static int[] GetEligiblePlayerIds(GameState state, TargetKind kind) =>
        kind is TargetKind.Player or TargetKind.CreatureOrPlayer
            ? state.Players.Where(p => !p.HasLost).Select(p => p.PlayerId).ToArray()
            : [];

    private static int[] GetEligibleCardIds(GameState state, int chooserId, TargetKind kind)
    {
        if (kind is TargetKind.None or TargetKind.Player) return [];
        if (kind == TargetKind.SpellOnStack) return state.Stack.Where(s => s.IsSpell).Select(s => s.StackItemId).ToArray();
        if (kind == TargetKind.SpellOrPermanent)
            return state.Stack.Where(s => s.IsSpell).Select(s => s.SourceInstanceId)
                .Concat(state.Battlefield.Where(id => SpellTargetValidator.IsTargetStillLegal(state, chooserId, TargetKind.Permanent, id))).ToArray();
        if (kind is TargetKind.LandInOwnGraveyard or TargetKind.CreatureInGraveyard or TargetKind.CardInGraveyard
            or TargetKind.NonlandPermanentInOwnGraveyard or TargetKind.InstantOrSorceryInOwnGraveyard)
            return state.Players.SelectMany(p => p.Graveyard).Where(id => SpellTargetValidator.IsTargetStillLegal(state, chooserId, kind, id)).ToArray();

        var boardKind = kind == TargetKind.CreatureOrPlayer ? TargetKind.CreatureOrPlaneswalker : kind;
        return state.Battlefield.Where(id => SpellTargetValidator.IsTargetStillLegal(state, chooserId, boardKind, id)).ToArray();
    }

    private static void Apply(GameState state, PendingTargetChoice choice, int targetId, bool isPlayer, List<GameEvent> events)
    {
        switch (choice.EffectKind)
        {
            case TargetChoiceEffectKind.ExilePlayerGraveyard when isPlayer: ExilePlayerGraveyard(state, targetId, events); break;
            case TargetChoiceEffectKind.ExileColoredPermanent when !isPlayer: ExileColoredPermanent(state, targetId, events); break;
            case TargetChoiceEffectKind.GiveControl when isPlayer: TransferPermanentControl(state, choice.SourceInstanceId, targetId); break;
            case TargetChoiceEffectKind.DealDamage: DealDamage(state, choice.SourceInstanceId, targetId, isPlayer, choice.Amount, events); break;
            case TargetChoiceEffectKind.DrainLife when isPlayer:
                if (choice.Amount > 0 && !state.GetPlayer(targetId).HasLost)
                {
                    ResourceEffectHandlers.AdjustLife(state.GetPlayer(targetId), -choice.Amount, events);
                    ResourceEffectHandlers.AdjustLife(state, state.GetPlayer(choice.PlayerId), choice.Amount, events);
                }
                break;
            case TargetChoiceEffectKind.LoseLife when isPlayer:
                if (choice.Amount > 0 && !state.GetPlayer(targetId).HasLost)
                    ResourceEffectHandlers.AdjustLife(state.GetPlayer(targetId), -choice.Amount, events);
                break;
            case TargetChoiceEffectKind.CreateTokenCopy when !isPlayer
                && state.Cards.TryGetValue(targetId, out var token) && token.CurrentZone == Zone.Battlefield && token.IsToken:
                var isHazel = choice.SourceName.Contains("Hazel", StringComparison.OrdinalIgnoreCase);
                var copies = isHazel && CardCharacteristicEvaluator.GetEffectiveSubtypes(state, token)
                    .Any(subtype => subtype.Equals("Squirrel", StringComparison.OrdinalIgnoreCase)) ? 2 : 1;
                ResourceEffectHandlers.CreateTokenCopies(state, choice.PlayerId, token, copies, events);
                break;
            case TargetChoiceEffectKind.HazelBrewmasterExileAndFood when !isPlayer
                && state.Cards.TryGetValue(targetId, out var exiled) && exiled.CurrentZone == Zone.Graveyard:
                state.MoveCardZone(targetId, Zone.Exile);
                events.Add(new ZoneChangedEvent(targetId, Zone.Graveyard, Zone.Exile));
                if (CardTypeHelper.IsCreature(exiled.Definition)
                    && state.Cards.TryGetValue(choice.SourceInstanceId, out var brewmaster)
                    && !brewmaster.HazelBrewmasterExiledCreatureIds.Contains(targetId))
                    brewmaster.HazelBrewmasterExiledCreatureIds.Add(targetId);
                ResourceEffectHandlers.CreateToken(state, choice.PlayerId, "Food", 0, 0, events, "Artifact Token — Food");
                break;
            case TargetChoiceEffectKind.ExecuteScriptStep when choice.PendingStackItem is not null && choice.PendingScriptStep is not null:
                ScriptStepExecutor.ExecuteStepWithResolvedTarget(
                    state, choice.PendingStackItem with { TargetIds = [targetId] }, choice.SourceName, choice.PendingScriptStep, events);
                break;
            case TargetChoiceEffectKind.CastSpellCopy:
                CastSpellCopyOnStack(state, choice.PlayerId, choice.SourceInstanceId, [targetId], choice.SourceName, events);
                break;
            case TargetChoiceEffectKind.CastFreeExiledSpell
                when state.Cards.TryGetValue(choice.SourceInstanceId, out var freeCard):
                FreeCastPromptRules.CastExiledCardFreeOnStack(state, choice.PlayerId, freeCard, [targetId], events);
                break;
            case TargetChoiceEffectKind.DoubleCreaturePower when !isPlayer && state.Cards.TryGetValue(targetId, out var boosted) && boosted.CurrentZone == Zone.Battlefield:
                boosted.UntilEndOfTurnPowerBonus += Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(state, boosted));
                break;
            case TargetChoiceEffectKind.RedirectStackTarget:
                StackManipulationRules.ApplyRedirectTarget(state, choice, targetId);
                break;
            case TargetChoiceEffectKind.SetStackTarget when choice.PendingStackItem is not null:
                var stackIndex = state.Stack.FindIndex(item => item.StackItemId == choice.PendingStackItem.StackItemId);
                if (stackIndex >= 0) state.Stack[stackIndex] = state.Stack[stackIndex] with { TargetIds = [targetId] };
                break;
            case TargetChoiceEffectKind.ElectroDischarge when isPlayer:
                ApplyElectroDischarge(state, choice, targetId, events);
                break;
            default:
                if (!BelloTargetChoiceRules.TryApply(state, choice, targetId, isPlayer, events)
                    && !YgraTargetChoiceRules.TryApply(state, choice, targetId, isPlayer, events)
                    && !MultiverseCompletionSpellRegistry.TryApplyTargetChoice(state, choice, targetId, isPlayer, events)
                    && !AminatouPermanentRules.TryApplyTargetChoice(state, choice, targetId, isPlayer, events)
                    && !WindgraceCompletionRules.TryApplyTargetChoice(state, choice, targetId, isPlayer, events)
                    && !KujaCompletionPermanentRules.TryApplyTargetChoice(state, choice, targetId, isPlayer, events)
                    && !PolillaCompletionRules.TryApplyTargetChoice(state, choice, targetId, isPlayer, events)
                    && !NekoWaifuSpellRegistry.TryApplyTargetChoice(state, choice, targetId, isPlayer, events))
                    ChunLiCompletionSpellRegistry.TryApplyTargetChoice(state, choice, targetId, isPlayer, events);
                break;
        }
    }

    private static void ExilePlayerGraveyard(GameState state, int playerId, List<GameEvent> events)
    {
        var player = state.GetPlayer(playerId);
        foreach (var cardId in player.Graveyard.ToArray())
        {
            state.MoveCardZone(cardId, Zone.Exile);
            events.Add(new ZoneChangedEvent(cardId, Zone.Graveyard, Zone.Exile));
        }
    }

}
