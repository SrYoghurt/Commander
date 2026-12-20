using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: Permanentes, tierras y disparadores de cierre para chunli.txt
/// (Fortified Beachhead, Maze of Ith, Mystic Sanctuary, Hurkyl, Mangara,
/// Metallurgic Summonings, Sentinel Tower, Sphinx-Bone Wand, Case of the Ransacked Lab).
/// </summary>
internal static class ChunLiCompletionPermanentRules
{
    public static void RegisterActivatedAbilities(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Fortified Beachhead"] =
        [
            new ActivatedAbilityDefinition(0, "{5}, {T}: Tus Soldiers ganan +1/+1 hasta fin de turno",
                ManaCost: "{5}", RequiresTap: true,
                Resolve: (s, i, _, _) =>
                {
                    foreach (var id in s.Battlefield)
                    {
                        var c = s.GetCard(id);
                        if (c.ControllerId == i.ControllerId
                            && CardCharacteristicEvaluator.GetEffectiveSubtypes(s, c).Any(st => st.Equals("Soldier", StringComparison.OrdinalIgnoreCase)))
                        {
                            c.UntilEndOfTurnPowerBonus += 1;
                            c.UntilEndOfTurnToughnessBonus += 1;
                        }
                    }
                })
        ];

        map["Maze of Ith"] =
        [
            new ActivatedAbilityDefinition(0, "{T}: Enderezar criatura atacante y prevenir todo su daño de combate",
                RequiresTap: true, TargetKind: TargetKind.Creature,
                Resolve: ResolveMazeOfIth)
        ];

        map["Metallurgic Summonings"] =
        [
            new ActivatedAbilityDefinition(0, "{3}{U}{U}, Exiliar: Devolver todos los instantáneos y conjuros de tu cementerio a tu mano (6+ artefactos)",
                ManaCost: "{3}{U}{U}", ExileSelf: true,
                ExtraValidator: (s, c) => s.Battlefield.Count(id =>
                    s.GetCard(id).ControllerId == c.ControllerId && CardCharacteristicEvaluator.HasType(s, s.GetCard(id), "Artifact")) >= 6
                    ? null : "Metallurgic Summonings requiere controlar 6 o más artefactos.",
                Resolve: ResolveMetallurgicReturn)
        ];
    }

    public static void RegisterTriggers(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Mystic Sanctuary"] =
        [
            new TriggerDefinition("mystic_sanctuary_etb", TriggerKind.EntersBattlefield, "ETB enderezada: poner instantáneo/conjuro del cementerio al tope",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId && !pe.Tapped,
                (s, i, e) => CardChoiceManager.Queue(s, i.ControllerId, "Mystic Sanctuary",
                    "Puedes poner un instantáneo o conjuro de tu cementerio al tope de tu biblioteca",
                    Zone.Graveyard, CardChoiceScope.Own, new CardChoiceFilter(Types: ["Instant", "Sorcery"]),
                    CardChoiceOperation.SelectOnly, 0, 1, e,
                    new CardChoiceContinuation(ChunLiCompletionSpellRegistry.MysticSanctuaryTopKey, i.ControllerId, [])))
        ];

        map["Hurkyl, Master Wizard"] =
        [
            new TriggerDefinition("hurkyl_endstep", TriggerKind.EndStep, "End Step: revelar top 5 y tomar cartas según tipos no criatura lanzados",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.EndStep }
                    && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId
                    && s.GetPlayer(self.ControllerId).NoncreatureSpellTypesCastThisTurn.Count > 0,
                ResolveHurkylEndStep)
        ];

        map["Mangara, the Diplomat"] =
        [
            new TriggerDefinition("mangara_attacked", TriggerKind.Attacks, "2+ criaturas atacándote: robar 1 carta",
                MatchesMangaraAttack,
                (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e)),
            new TriggerDefinition("mangara_second_spell", TriggerKind.SpellCast, "2.º hechizo rival en el turno: robar 1 carta",
                (s, self, ev) => ev is SpellPutOnStackEvent sp && sp.ControllerId != self.ControllerId
                    && s.GetPlayer(sp.ControllerId).SpellsCastThisTurn == 2,
                (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))
        ];

        map["Metallurgic Summonings"] =
        [
            new TriggerDefinition("metallurgic_summonings_cast", TriggerKind.SpellCast, "Instantáneo/conjuro: crear Construct X/X",
                (s, self, ev) => ev is SpellPutOnStackEvent sp && sp.ControllerId == self.ControllerId
                    && CardTypeHelper.IsInstantOrSorcery(s.GetCard(sp.CardInstanceId).Definition),
                (s, i, e) => ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Construct",
                    i.TriggerValue, i.TriggerValue, e, "Artifact Creature Token — Construct", colorIdentity: []))
        ];

        map["Sentinel Tower"] =
        [
            new TriggerDefinition("sentinel_tower_cast", TriggerKind.SpellCast, "Instantáneo/conjuro en tu turno: hacer daño a cualquier objetivo",
                (s, self, ev) => ev is SpellPutOnStackEvent sp
                    && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId
                    && CardTypeHelper.IsInstantOrSorcery(s.GetCard(sp.CardInstanceId).Definition),
                (s, i, e) => TargetChoiceManager.Queue(s, i.ControllerId, i.SourceInstanceId, "Sentinel Tower",
                    $"Elige cualquier objetivo para {i.TriggerValue} punto(s) de daño",
                    TargetKind.CreatureOrPlayer, TargetChoiceEffectKind.DealDamage, i.TriggerValue, isOptional: false, e),
                GetTriggerValue: (s, _, _) => Math.Max(1, s.TotalInstantSorceryCastThisTurn))
        ];

        map["Sphinx-Bone Wand"] =
        [
            new TriggerDefinition("sphinx_bone_wand_cast", TriggerKind.SpellCast, "Instantáneo/conjuro: +1 Charge y daño a cualquier objetivo",
                (s, self, ev) => ev is SpellPutOnStackEvent sp && sp.ControllerId == self.ControllerId
                    && CardTypeHelper.IsInstantOrSorcery(s.GetCard(sp.CardInstanceId).Definition),
                (s, i, e) => TargetChoiceManager.Queue(s, i.ControllerId, i.SourceInstanceId, "Sphinx-Bone Wand",
                    "Puedes añadir un contador Charge y hacer daño igual a los contadores a cualquier objetivo",
                    TargetKind.CreatureOrPlayer, TargetChoiceEffectKind.SphinxBoneWandDamage, 0, isOptional: true, e))
        ];

        map["Case of the Ransacked Lab"] =
        [
            new TriggerDefinition("case_ransacked_solve", TriggerKind.EndStep, "End Step (4+ instant/conjuros): resolver Caso",
                (s, self, ev) => !self.IsCaseSolved && ev is PhaseChangedEvent { Step: TurnStep.EndStep }
                    && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId
                    && s.GetPlayer(self.ControllerId).InstantSorceryCastThisTurn >= 4,
                (s, i, _) => { if (s.Cards.TryGetValue(i.SourceInstanceId, out var c)) c.IsCaseSolved = true; }),
            new TriggerDefinition("case_ransacked_draw", TriggerKind.SpellCast, "Caso resuelto: robar 1 al lanzar instantáneo/conjuro",
                (s, self, ev) => self.IsCaseSolved && ev is SpellPutOnStackEvent sp && sp.ControllerId == self.ControllerId
                    && CardTypeHelper.IsInstantOrSorcery(s.GetCard(sp.CardInstanceId).Definition),
                (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))
        ];
    }

    private static bool MatchesMangaraAttack(GameState state, CardInstance self, GameEvent ev)
    {
        if (ev is not AttackersDeclaredEvent ad) return false;
        var activeId = state.Players[state.ActivePlayerIndex].PlayerId;
        if (activeId == self.ControllerId) return false;
        var attackingSelf = ad.AttackerToDefenderMap.Values.Count(def => def == self.ControllerId);
        return attackingSelf >= 2;
    }

    private static void ResolveMazeOfIth(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var creature)
            || creature.CurrentZone != Zone.Battlefield
            || (!state.Combat.AttackerToDefender.ContainsKey(creature.InstanceId)
                && !state.Combat.AttackerToPlaneswalker.ContainsKey(creature.InstanceId)))
            return;
        if (creature.IsTapped) { creature.IsTapped = false; events.Add(new PermanentTappedEvent(creature.InstanceId, false)); }
        creature.PreventAllCombatDamageThisTurn = true;
    }

    private static void ResolveMetallurgicReturn(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        var player = state.GetPlayer(item.ControllerId);
        foreach (var id in player.Graveyard.ToArray())
        {
            if (!CardTypeHelper.IsInstantOrSorcery(state.GetCard(id).Definition)) continue;
            state.MoveCardZone(id, Zone.Hand);
            events.Add(new ZoneChangedEvent(id, Zone.Graveyard, Zone.Hand));
        }
    }

    private static void ResolveHurkylEndStep(GameState state, StackItem item, List<GameEvent> events)
    {
        var player = state.GetPlayer(item.ControllerId);
        var take = Math.Min(5, player.Library.Count);
        if (take == 0) return;
        var topIds = Enumerable.Range(1, take).Select(off => player.Library[^off]).ToArray();
        var castTypes = player.NoncreatureSpellTypesCastThisTurn;
        var matching = topIds.Where(id =>
            state.GetCard(id).Definition.Types.Any(t => castTypes.Contains(t, StringComparer.OrdinalIgnoreCase))).ToArray();
        if (matching.Length == 0)
        {
            foreach (var id in topIds) state.MoveCardToBottomOfLibrary(id);
            return;
        }
        CardChoiceManager.Queue(state, item.ControllerId, "Hurkyl, Master Wizard",
            "Elige cartas de tipos coincidentes con tus hechizos no criatura del turno (el resto va al fondo)",
            Zone.Library, CardChoiceScope.Own, new CardChoiceFilter(IncludeCardIds: matching, OnlyIncludedIds: true),
            CardChoiceOperation.ReturnToHand, 0, Math.Min(matching.Length, castTypes.Count), events,
            new CardChoiceContinuation(ChunLiCompletionSpellRegistry.HurkylRevealKey, item.ControllerId, topIds));
    }
}
