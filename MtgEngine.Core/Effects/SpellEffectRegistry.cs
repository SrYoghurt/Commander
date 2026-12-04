using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.Scripting;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Registro centralizado de efectos Nivel 1–3 por nombre de carta sin cadenas de switch.
/// </summary>
public static class SpellEffectRegistry
{
    private static readonly Dictionary<string, SpellEffectDefinition> Registry = BuildRegistry();

    public static bool HasManualDefinition(string cardName) => Registry.ContainsKey(cardName);

    public static SpellEffectDefinition? GetDefinition(string cardName) =>
        Registry.TryGetValue(cardName, out var def) ? def : CompiledScriptRegistry.TryGetSpellDefinition(cardName);

    public static TargetKind GetTargetKind(string cardName) =>
        GetDefinition(cardName)?.TargetKind ?? TargetKind.None;

    public static string GetTargetPrompt(string cardName) =>
        GetDefinition(cardName)?.TargetPrompt ?? string.Empty;

    public static bool TryResolve(GameState state, StackItem item, string cardName, List<GameEvent> events)
    {
        var def = GetDefinition(cardName);
        if (def is null)
        {
            return false;
        }

        if (def.Modes is { Count: > 0 } modes) { ResolveModalSpell(state, item, modes, events); return true; }

        if (item.CastOption != CastOptionKind.Overload && def.TargetSlots is null)
        {
            var effKind = item.CastOption == CastOptionKind.Kicker && def.KickedTargetKind is TargetKind kk ? kk : def.TargetKind;
            if (effKind != TargetKind.None &&
                (item.TargetIds.Count == 0 || !SpellTargetValidator.IsTargetStillLegal(state, item.ControllerId, effKind, item.TargetIds[0])))
                return true;
        }

        def.Resolve(state, item, events);
        return true;
    }

    private static void ResolveModalSpell(GameState state, StackItem item, IReadOnlyList<SpellModeDefinition> modes, List<GameEvent> events)
    {
        var cursor = 0;
        foreach (var modeIdx in item.SelectedModes)
        {
            if (modeIdx < 0 || modeIdx >= modes.Count) continue;
            var mode = modes[modeIdx];
            if (mode.TargetKind == TargetKind.None) { mode.Resolve(state, item, events); continue; }
            if (cursor >= item.TargetIds.Count) continue;
            var tid = item.TargetIds[cursor++];
            if (SpellTargetValidator.IsTargetStillLegal(state, item.ControllerId, mode.TargetKind, tid))
                mode.Resolve(state, item with { TargetIds = [tid] }, events);
        }
    }

    private static Dictionary<string, SpellEffectDefinition> BuildRegistry()
    {
        var map = new Dictionary<string, SpellEffectDefinition>(StringComparer.OrdinalIgnoreCase);
        RegisterRampAndMana(map);
        RegisterDrawAndGraveyard(map);
        RegisterInteractionAndWipes(map);
        DeckInteractionSpellRegistry.Register(map);
        ModalSpellRegistry.Register(map);
        TutorSpellRegistry.Register(map);
        return map;
    }

    private static void RegisterRampAndMana(Dictionary<string, SpellEffectDefinition> map)
    {
        map["Rampant Growth"] = NoTarget((s, i, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, true, null, e, "Rampant Growth"));
        map["Farseek"] = NoTarget((s, i, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, true, ["Plains", "Island", "Swamp", "Mountain"], e, "Farseek"));
        map["Nature's Lore"] = NoTarget((s, i, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, false, ["Forest"], e, "Nature's Lore"));
        map["Three Visits"] = NoTarget((s, i, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, false, ["Forest"], e, "Three Visits"));
        map["Skyshroud Claim"] = NoTarget((s, i, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 2, 0, false, ["Forest"], e, "Skyshroud Claim"));
        map["Cultivate"] = NoTarget((s, i, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 1, true, null, e, "Cultivate"));
        map["Kodama's Reach"] = NoTarget((s, i, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 1, true, null, e, "Kodama's Reach"));
        map["Harrow"] = new(TargetKind.None, string.Empty, (s, i, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 2, 0, false, null, e, "Harrow"),
            ExtraCastCheck: (s, p, _) => SpellCastRules.RequireControlledLands(s, p, 1), AdditionalCost: SpellAdditionalCostKind.SacrificeLand);
        map["Roiling Regrowth"] = NoTarget((s, i, e) => DeckSpellHandlers.SacrificeLandsAndRamp(s, i.ControllerId, 1, 2, true, e, "Roiling Regrowth"));
        map["Planar Engineering"] = NoTarget((s, i, e) => DeckSpellHandlers.SacrificeLandsAndRamp(s, i.ControllerId, 2, 4, true, e, "Planar Engineering"));
        map["Splendid Reclamation"] = NoTarget((s, i, e) => DeckSpellHandlers.ReturnAllLandsFromGraveyard(s, i.ControllerId, e));
        map["Summer Bloom"] = NoTarget((s, i, _) => s.GetPlayer(i.ControllerId).BonusLandsThisTurn += 3);
        map["Dark Ritual"] = NoTarget((s, i, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Black, 3, e));
        map["Pyretic Ritual"] = NoTarget((s, i, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Red, 3, e));
        map["Desperate Ritual"] = NoTarget((s, i, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Red, 3, e));
        map["High Tide"] = NoTarget((s, _, _) => s.HighTideCountThisTurn++);
        map["Culling the Weak"] = new(TargetKind.None, string.Empty, (s, i, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Black, 4, e),
            ExtraCastCheck: (s, p, _) => SpellCastRules.RequireControlledCreature(s, p), AdditionalCost: SpellAdditionalCostKind.SacrificeCreature);
        map["Infernal Plunge"] = new(TargetKind.None, string.Empty, (s, i, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Red, 3, e),
            ExtraCastCheck: (s, p, _) => SpellCastRules.RequireControlledCreature(s, p), AdditionalCost: SpellAdditionalCostKind.SacrificeCreature);
        map["Battle Hymn"] = NoTarget((s, i, e) =>
        {
            var count = s.Battlefield.Count(id => s.GetCard(id).ControllerId == i.ControllerId && CardCharacteristicEvaluator.IsCreature(s, s.GetCard(id)));
            if (count > 0) ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Red, count, e);
        });
    }

    private static void RegisterDrawAndGraveyard(Dictionary<string, SpellEffectDefinition> map)
    {
        map["Opt"] = NoTarget((s, i, e) => CardChoiceManager.QueueScry(s, i.ControllerId, "Opt", 1, e, CardChoiceContinuations.DrawCardsAfterFor(i.ControllerId, 1)));
        map["Consider"] = NoTarget((s, i, e) => CardChoiceManager.QueueSurveil(s, i.ControllerId, "Consider", 1, e, CardChoiceContinuations.DrawCardsAfterFor(i.ControllerId, 1)));
        map["Curate"] = NoTarget((s, i, e) => CardChoiceManager.QueueSurveil(s, i.ControllerId, "Curate", 2, e, CardChoiceContinuations.DrawCardsAfterFor(i.ControllerId, 1)));
        map["Thought Scour"] = Target(TargetKind.Player, "Elige jugador objetivo", (s, i, e) => { PermanentLifecycleHelper.MillCards(s, i.TargetIds[0], 2, e); ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e); });
        map["Night's Whisper"] = NoTarget((s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 2, 2, e));
        map["Sign in Blood"] = Target(TargetKind.Player, "Elige jugador objetivo", (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.TargetIds[0], 2, 2, e));
        map["Brainstorm"] = NoTarget((s, i, e) =>
        {
            ResourceEffectHandlers.DrawCards(s, i.ControllerId, 3, 0, e);
            CardChoiceManager.Queue(
                s, i.ControllerId, "Brainstorm", "Elige 2 cartas de tu mano para poner en el tope de tu biblioteca",
                Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(),
                CardChoiceOperation.PutOnTopOfLibrary, 2, 2, e);
        });
        map["Harmonize"] = NoTarget((s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 3, 0, e));
        map["Thrill of Possibility"] = DiscardCostSpell((s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 2, 0, e));
        map["Tormenting Voice"] = DiscardCostSpell((s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 2, 0, e));
        map["Demand Answers"] = new(TargetKind.None, string.Empty, (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 2, 0, e),
            ExtraCastCheck: (s, p, id) => SpellCastRules.RequireOtherCardInHand(s, p, id) is null || s.Battlefield.Any(b => s.GetCard(b).ControllerId == p && CardTypeHelper.HasType(s.GetCard(b).Definition, "Artifact")) ? null : "Debes tener otra carta en mano o un artefacto que controles.",
            AdditionalCost: SpellAdditionalCostKind.SacrificeArtifactOrDiscardCard);
        map["Unexpected Windfall"] = DiscardCostSpell((s, i, e) =>
        {
            ResourceEffectHandlers.DrawCards(s, i.ControllerId, 2, 0, e);
            ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Treasure", 0, 0, e, "Artifact Token — Treasure");
            ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Treasure", 0, 0, e, "Artifact Token — Treasure");
        });
        map["Sazacap's Brew"] = new(TargetKind.Player, "Elige jugador objetivo", (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.TargetIds[0], 2, 0, e),
            ExtraCastCheck: SpellCastRules.RequireOtherCardInHand, AdditionalCost: SpellAdditionalCostKind.DiscardCard);
        map["Grab the Prize"] = DiscardCostSpell((s, i, e) =>
        {
            ResourceEffectHandlers.DrawCards(s, i.ControllerId, 2, 0, e);
            if (i.DiscardedNonlandCard) TriggerHandlers.DamageEachOpponent(s, i.SourceInstanceId, i.ControllerId, 2, e);
        });
        map["Faithful Mending"] = NoTarget((s, i, e) => DeckSpellHandlers.DrawThenDiscard(s, i.ControllerId, 2, 2, 2, 0, e, "Faithful Mending"));
        map["Frantic Search"] = NoTarget((s, i, e) => DeckSpellHandlers.DrawThenDiscard(s, i.ControllerId, 2, 2, 0, 3, e, "Frantic Search"));
        map["Windfall"] = NoTarget((s, i, e) => DeckSpellHandlers.WindfallEffect(s, i.ControllerId, e));
        map["Circle of Power"] = NoTarget((s, i, e) =>
        {
            ResourceEffectHandlers.DrawCards(s, i.ControllerId, 2, 2, e);
            ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Wizard", 0, 1, e, "Creature Token — Wizard");
            foreach (var id in s.Battlefield)
            {
                var c = s.GetCard(id);
                if (c.ControllerId == i.ControllerId && c.Definition.Subtypes.Any(st => st.Equals("Wizard", StringComparison.OrdinalIgnoreCase)))
                { c.UntilEndOfTurnPowerBonus += 1; c.UntilEndOfTurnKeywords.Add("Lifelink"); }
            }
        });
        map["Peer into the Abyss"] = Target(TargetKind.Player, "Elige jugador objetivo", (s, i, e) =>
        {
            var p = s.GetPlayer(i.TargetIds[0]);
            var halfLib = (p.Library.Count + 1) / 2;
            var halfLife = (p.Life + 1) / 2;
            ResourceEffectHandlers.DrawCards(s, p.PlayerId, halfLib, halfLife, e);
        });
        map["Reanimate"] = Target(TargetKind.CreatureInGraveyard, "Elige criatura en cementerio", (s, i, e) => DeckSpellHandlers.ReanimateCreature(s, i, true, e));
        map["Unearth"] = Target(TargetKind.CreatureInGraveyard, "Elige criatura MV<=3 en tu cementerio", (s, i, e) => DeckSpellHandlers.ReanimateCreature(s, i, false, e), (s, c, t) => SpellCastRules.RequireOwnGraveyardCreatureMaxMv(s, c, t, 3));
        map["Life from the Loam"] = NoTarget((s, i, e) => CardChoiceManager.Queue(
            s, i.ControllerId, "Life from the Loam", "Elige hasta 3 tierras de tu cementerio para devolverlas a tu mano",
            Zone.Graveyard, CardChoiceScope.Own, new CardChoiceFilter(Types: ["Land"]),
            CardChoiceOperation.ReturnToHand, 0, 3, e));
        // Simplificación documentada: Hexproof general en lugar de Hexproof solo contra azul/negro (sí valida robo condicional e incontrarrestable).
        map["Veil of Summer"] = NoTarget((s, i, e) =>
        {
            if (s.Players.Any(p => p.PlayerId != i.ControllerId && p.CastBlueOrBlackSpellThisTurn))
                ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e);
            s.GetPlayer(i.ControllerId).SpellsCannotBeCounteredThisTurn = true;
            foreach (var id in s.Battlefield) { var c = s.GetCard(id); if (c.ControllerId == i.ControllerId) c.UntilEndOfTurnKeywords.Add("Hexproof"); }
        });
    }

    private static void RegisterInteractionAndWipes(Dictionary<string, SpellEffectDefinition> map)
    {
        map["Lightning Bolt"] = Target(TargetKind.CreatureOrPlayer, "Elige criatura o jugador objetivo", (s, i, e) => InteractionEffectHandlers.DamageTarget(s, i, 3, e));
        map["Swords to Plowshares"] = Target(TargetKind.Creature, "Elige criatura objetivo", (s, i, e) => InteractionEffectHandlers.ExileTarget(s, i, true, false, e));
        map["Path to Exile"] = Target(TargetKind.Creature, "Elige criatura objetivo", (s, i, e) => InteractionEffectHandlers.ExileTarget(s, i, false, true, e));
        map["Beast Within"] = Target(TargetKind.Permanent, "Elige permanente objetivo", (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, true, false, 0, e));
        map["Assassin's Trophy"] = Target(TargetKind.Permanent, "Elige permanente de oponente", (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, true, 0, e, basicLandEntersTapped: false), SpellCastRules.RequireOpponentControl);
        map["Abrupt Decay"] = Target(TargetKind.NonlandPermanent, "Elige permanente no tierra MV<=3", (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e), (s, _, t) => SpellCastRules.RequireMaxManaValue(s, t, 3));
        map["Terminate"] = Target(TargetKind.Creature, "Elige criatura objetivo", (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e));
        map["Infernal Grasp"] = Target(TargetKind.Creature, "Elige criatura objetivo", (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 2, e));
        map["Feed the Swarm"] = Target(TargetKind.CreatureOrEnchantment, "Elige criatura o encantamiento de oponente", (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e, casterLoseLifeEqualToTargetMv: true), SpellCastRules.RequireOpponentControl);
        map["Bedevil"] = Target(TargetKind.NonlandPermanent, "Elige artefacto/criatura/planeswalker", (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e), (s, _, t) => SpellCastRules.RequireArtifactCreatureOrPlaneswalker(s, t));
        map["Withering Torment"] = Target(TargetKind.CreatureOrEnchantment, "Elige criatura o encantamiento", (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 2, e));
        map["Fatal Push"] = Target(TargetKind.Creature, "Elige criatura objetivo", DeckSpellHandlers.FatalPushEffect);
        map["Disenchant"] = Target(TargetKind.ArtifactOrEnchantment, "Elige artefacto o encantamiento", (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e));
        map["Nature's Claim"] = Target(TargetKind.ArtifactOrEnchantment, "Elige artefacto o encantamiento", (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e, targetControllerLifeGain: 4));
        map["Wear Down"] = Target(TargetKind.ArtifactOrEnchantment, "Elige artefacto o encantamiento", (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e));
        map["Tear Asunder"] = new(TargetKind.ArtifactOrEnchantment, "Elige artefacto o encantamiento (o no-tierra si fue Kicked)", (s, i, e) => InteractionEffectHandlers.ExileTarget(s, i, false, false, e), KickedTargetKind: TargetKind.NonlandPermanent);
        map["Chaos Warp"] = Target(TargetKind.Permanent, "Elige permanente objetivo", InteractionEffectHandlers.ChaosWarpTarget);
        map["Counterspell"] = Target(TargetKind.SpellOnStack, "Elige hechizo en la pila", (s, i, e) => InteractionEffectHandlers.CounterTargetSpell(s, i, 0, e));
        map["Dovin's Veto"] = Target(TargetKind.SpellOnStack, "Elige hechizo no-criatura en la pila", (s, i, e) => InteractionEffectHandlers.CounterTargetSpell(s, i, 0, e), (s, _, t) => SpellCastRules.RequireNoncreatureSpellOnStack(s, t));
        map["An Offer You Can't Refuse"] = Target(TargetKind.SpellOnStack, "Elige hechizo no-criatura en la pila", (s, i, e) => InteractionEffectHandlers.CounterTargetSpell(s, i, 2, e), (s, _, t) => SpellCastRules.RequireNoncreatureSpellOnStack(s, t));
        map["Tibalt's Trickery"] = Target(TargetKind.SpellOnStack, "Elige hechizo en la pila", (s, i, e) => InteractionEffectHandlers.CounterTargetSpell(s, i, 0, e));
        map["Snap"] = Target(TargetKind.Creature, "Elige criatura objetivo", (s, i, e) => DeckSpellHandlers.BounceTarget(s, i, 2, e, "Snap"));
        map["Cyclonic Rift"] = Target(TargetKind.NonlandPermanent, "Elige permanente no tierra que no controlas", (s, i, e) => DeckSpellHandlers.CyclonicRiftEffect(s, i, e), SpellCastRules.RequireOpponentControl);
        map["Condemn"] = Target(TargetKind.Creature, "Elige criatura atacante", DeckSpellHandlers.CondemnTarget, (s, _, t) => SpellCastRules.RequireAttackingCreature(s, t));
        map["Cornered by Black Mages"] = Target(TargetKind.Player, "Elige oponente objetivo", (s, i, e) =>
        {
            CardChoiceManager.Queue(
                s, i.TargetIds[0], "Cornered by Black Mages", "Elige una criatura que controles para sacrificarla",
                Zone.Battlefield, CardChoiceScope.Own, new CardChoiceFilter(Types: ["Creature"]),
                CardChoiceOperation.Sacrifice, 1, 1, e);
            ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Wizard", 0, 1, e, "Creature Token — Wizard");
        });
        map["Leap"] = Target(TargetKind.Creature, "Elige criatura objetivo", (s, i, e) => DeckSpellHandlers.GrantUntilEndOfTurn(s, i, ["Flying"], false, true, e));
        map["Shadow Rift"] = Target(TargetKind.Creature, "Elige criatura objetivo", (s, i, e) => DeckSpellHandlers.GrantUntilEndOfTurn(s, i, ["Shadow"], false, true, e));
        map["Might of the Meek"] = Target(TargetKind.Creature, "Elige criatura objetivo", (s, i, e) => DeckSpellHandlers.GrantUntilEndOfTurn(s, i, ["Trample"], false, true, e));
        map["Take Up the Shield"] = Target(TargetKind.Creature, "Elige criatura objetivo", (s, i, e) => DeckSpellHandlers.GrantUntilEndOfTurn(s, i, ["Lifelink", "Indestructible"], true, false, e));
        map["Show of Confidence"] = Target(TargetKind.Creature, "Elige criatura objetivo", (s, i, e) => DeckSpellHandlers.GrantUntilEndOfTurn(s, i, ["Vigilance"], true, false, e));
        map["Temur Battle Rage"] = Target(TargetKind.Creature, "Elige criatura objetivo", (s, i, e) => DeckSpellHandlers.GrantUntilEndOfTurn(s, i, ["Double Strike", "Trample"], false, false, e));
        map["Chandra's Ignition"] = Target(TargetKind.ControlledCreature, "Elige criatura controlada", DeckSpellHandlers.ChandrasIgnitionEffect);
        map["Exsanguinate"] = NoTarget(DeckSpellHandlers.ExsanguinateEffect);
        // Simplificación documentada: daño directo 3*X por oponente (evita 3*X prompts secuenciales en 4P hasta tener UI de elección múltiple).
        map["Torment of Hailfire"] = NoTarget((s, i, e) => { if (i.XValue > 0) TriggerHandlers.DamageEachOpponent(s, i.SourceInstanceId, i.ControllerId, i.XValue * 3, e); });
        map["Gaze of Granite"] = NoTarget((s, i, e) => InteractionEffectHandlers.DestroyAllMatching(s, c => !CardFaceHelper.IsLand(c) && c.Definition.ManaValue <= i.XValue, e));
        map["Worldsoul's Rage"] = Target(TargetKind.CreatureOrPlayer, "Elige criatura o jugador objetivo", DeckSpellHandlers.WorldsoulsRageEffect);
        map["Blasphemous Act"] = NoTarget((s, i, e) => InteractionEffectHandlers.DamageAllCreatures(s, i.SourceInstanceId, 13, e));
        map["Anger of the Gods"] = NoTarget((s, i, e) => InteractionEffectHandlers.DamageAllCreatures(s, i.SourceInstanceId, 3, e, exileIfDiesThisTurn: true));
        map["Supreme Verdict"] = NoTarget((s, _, e) => InteractionEffectHandlers.DestroyAllMatching(s, (CardInstance c) => CardCharacteristicEvaluator.IsCreature(s, c), e));
        map["Time Wipe"] = NoTarget(DeckSpellHandlers.TimeWipeEffect);
        map["Culling Ritual"] = NoTarget(DeckSpellHandlers.CullingRitualEffect);
        map["Planetary Annihilation"] = NoTarget(DeckSpellHandlers.PlanetaryAnnihilationEffect);
    }

    private static SpellEffectDefinition NoTarget(
        Action<GameState, StackItem, List<GameEvent>> resolve,
        Func<GameState, int, int, string?>? extraCastCheck = null) =>
        new(TargetKind.None, string.Empty, resolve, ExtraCastCheck: extraCastCheck);

    private static SpellEffectDefinition DiscardCostSpell(Action<GameState, StackItem, List<GameEvent>> resolve) =>
        new(TargetKind.None, string.Empty, resolve, ExtraCastCheck: SpellCastRules.RequireOtherCardInHand, AdditionalCost: SpellAdditionalCostKind.DiscardCard);

    private static SpellEffectDefinition Target(
        TargetKind kind,
        string prompt,
        Action<GameState, StackItem, List<GameEvent>> resolve,
        Func<GameState, int, int, string?>? extraTargetCheck = null) =>
        new(kind, prompt, resolve, ExtraTargetCheck: extraTargetCheck);
}
