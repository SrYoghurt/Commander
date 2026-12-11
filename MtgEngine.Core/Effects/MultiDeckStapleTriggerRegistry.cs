using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Lote P-21 de permanentes con disparadores automáticos multi-mazo (ETB, robo, casteo, muertes y tierras).
/// </summary>
internal static class MultiDeckStapleTriggerRegistry
{
    public static void Register(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        // P-21: Authority of the Consuls (3 mazos) — criaturas rivales entran giradas y ganas 1 vida.
        map["Authority of the Consuls"] =
        [
            new("authority_consuls_etb", TriggerKind.EntersBattlefield, "Criatura rival entra: ganas 1 vida",
                (s, self, ev) => ev is PermanentEnteredBattlefieldEvent pe
                    && pe.ControllerId != self.ControllerId
                    && CardCharacteristicEvaluator.IsCreature(s, s.GetCard(pe.PermanentId)),
                (s, i, e) => ResourceEffectHandlers.AdjustLife(s, s.GetPlayer(i.ControllerId), 1, e))
        ];

        // P-21: Baleful Strix — ETB roba 1 carta.
        map["Baleful Strix"] =
        [
            new("baleful_strix_etb", TriggerKind.EntersBattlefield, "ETB: Robar 1 carta",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))
        ];

        // P-21: Blood Seeker — criatura rival entra, ese oponente pierde 1 vida.
        map["Blood Seeker"] =
        [
            new("blood_seeker_etb", TriggerKind.EntersBattlefield, "Criatura rival entra: ese jugador pierde 1 vida",
                (s, self, ev) => ev is PermanentEnteredBattlefieldEvent pe
                    && pe.ControllerId != self.ControllerId
                    && CardCharacteristicEvaluator.IsCreature(s, s.GetCard(pe.PermanentId)),
                (s, i, e) => { if (i.TriggeredPlayerId is int pid) ResourceEffectHandlers.AdjustLife(s, s.GetPlayer(pid), -1, e); })
        ];

        // P-21: castigadores de robo rival (polilla / Valgavoth).
        map["Underworld Dreams"] =
        [
            new("underworld_dreams_draw", TriggerKind.CardDrawn, "Oponente roba: 1 daño a ese jugador",
                (_, self, ev) => ev is CardDrawnEvent cd && cd.PlayerId != self.ControllerId,
                ResolveDrawPunishDamage)
        ];
        map["Razorkin Needlehead"] =
        [
            new("razorkin_needlehead_draw", TriggerKind.CardDrawn, "Oponente roba: 1 daño a ese jugador",
                (_, self, ev) => ev is CardDrawnEvent cd && cd.PlayerId != self.ControllerId,
                ResolveDrawPunishDamage)
        ];
        map["Kederekt Parasite"] =
        [
            new("kederekt_parasite_draw", TriggerKind.CardDrawn, "Oponente roba con permanente rojo: 1 daño",
                (s, self, ev) => ev is CardDrawnEvent cd
                    && cd.PlayerId != self.ControllerId
                    && ControlsColorPermanent(s, self.ControllerId, "R"),
                ResolveDrawPunishDamage)
        ];

        // P-21: Nightshade Harvester — tierra rival entra -> pierde 1 vida y +1/+1.
        map["Nightshade Harvester"] =
        [
            new("nightshade_harvester_land", TriggerKind.Landfall, "Tierra rival entra: pierde 1 vida y +1/+1",
                (s, self, ev) => ev is PermanentEnteredBattlefieldEvent pe
                    && pe.ControllerId != self.ControllerId
                    && CardFaceHelper.IsLand(s.GetCard(pe.PermanentId)),
                (s, i, e) =>
                {
                    if (i.TriggeredPlayerId is int pid) ResourceEffectHandlers.AdjustLife(s, s.GetPlayer(pid), -1, e);
                    if (s.Cards.TryGetValue(i.SourceInstanceId, out var src) && src.CurrentZone == Zone.Battlefield)
                        PermanentLifecycleHelper.AddCounters(src, i.ControllerId, CounterType.PlusOnePlusOne, 1, e);
                })
        ];

        // P-21: Morbid Opportunist — cuando muere otra criatura, roba 1 carta (una vez por turno).
        map["Morbid Opportunist"] =
        [
            new("morbid_opportunist_dies", TriggerKind.Dies, "Otra criatura muere: robar 1 carta (1/turno)",
                (s, self, ev) => ev is ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } zc
                    && zc.CardInstanceId != self.InstanceId
                    && CardTypeHelper.IsCreature(s.GetCard(zc.CardInstanceId).Definition)
                    && self.LastOncePerTurnTriggerTurn != s.TurnNumber,
                (s, i, e) =>
                {
                    if (!s.Cards.TryGetValue(i.SourceInstanceId, out var src)) return;
                    if (src.LastOncePerTurnTriggerTurn == s.TurnNumber) return;
                    src.LastOncePerTurnTriggerTurn = s.TurnNumber;
                    ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e);
                })
        ];

        // P-21: Horn of Greed — solo al jugar una tierra (no ramp), ese jugador roba 1 carta.
        map["Horn of Greed"] =
        [
            new("horn_of_greed_play_land", TriggerKind.Landfall, "Jugador juega tierra: roba 1 carta",
                (_, _, ev) => ev is PermanentEnteredBattlefieldEvent { PlayedAsLand: true },
                (s, i, e) => { if (i.TriggeredPlayerId is int pid) ResourceEffectHandlers.DrawCards(s, pid, 1, 0, e); })
        ];

        // P-21: Amulet of Vigor — permanente propio entra girado -> enderezarlo.
        map["Amulet of Vigor"] =
        [
            new("amulet_of_vigor_etb", TriggerKind.EntersBattlefield, "Permanente propio entra girado: enderezar",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent { Tapped: true } pe && pe.ControllerId == self.ControllerId,
                ResolveAmuletUntap)
        ];

        // P-21: Oath of Gideon — ETB crea dos Kor Ally 1/1 blancos (el +1 lealtad vive en PermanentLifecycleHelper).
        map["Oath of Gideon"] =
        [
            new("oath_of_gideon_etb", TriggerKind.EntersBattlefield, "ETB: Crear dos Kor Ally 1/1",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => ResourceEffectHandlers.CreateTokens(s, i.ControllerId, 2, "Kor Ally", 1, 1, e,
                    "Creature Token — Kor Ally", colorIdentity: ["W"], colors: ["W"]))
        ];

        // P-21: Prismari Pianist — instantáneo/conjuro crea 1 Elemental 1/1 (o 3 si MV >= 5).
        map["Prismari Pianist"] =
        [
            new("prismari_pianist_cast", TriggerKind.SpellCast, "Instantáneo/Conjuro: crear Elemental(es) 1/1",
                (s, self, ev) => ev is SpellPutOnStackEvent sp
                    && sp.ControllerId == self.ControllerId
                    && CardTypeHelper.IsInstantOrSorcery(s.GetCard(sp.CardInstanceId).Definition),
                (s, i, e) => ResourceEffectHandlers.CreateTokens(s, i.ControllerId, i.TriggerValue >= 5 ? 3 : 1,
                    "Elemental", 1, 1, e, "Creature Token — Elemental", colorIdentity: ["U", "R"], colors: ["U", "R"]))
        ];

        // P-21: Hermes, Overseer of Elpis — no-criatura crea Bird 1/1 flying/vigilance; atacar con Birds hace Scry 2.
        map["Hermes, Overseer of Elpis"] =
        [
            new("hermes_noncreature_cast", TriggerKind.SpellCast, "Hechizo no criatura: crear Bird 1/1",
                (s, self, ev) => ev is SpellPutOnStackEvent sp
                    && sp.ControllerId == self.ControllerId
                    && !CardTypeHelper.IsCreature(s.GetCard(sp.CardInstanceId).Definition),
                (s, i, e) => ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Bird", 1, 1, e,
                    "Creature Token — Bird", keywords: ["Flying", "Vigilance"], colorIdentity: ["U"], colors: ["U"])),
            new("hermes_bird_attack", TriggerKind.Attacks, "Atacar con Birds: Scry 2",
                (s, self, ev) => ev is AttackersDeclaredEvent ad
                    && ad.ActivePlayerId == self.ControllerId
                    && ad.AttackerToDefenderMap.Keys.Any(id =>
                        CardCharacteristicEvaluator.GetEffectiveSubtypes(s, s.GetCard(id))
                            .Any(st => st.Equals("Bird", StringComparison.OrdinalIgnoreCase))),
                (s, i, e) => CardChoiceManager.QueueScry(s, i.ControllerId, "Hermes, Overseer of Elpis", 2, e))
        ];

        // P-21: Guardian Project — criatura no ficha propia con nombre único en mesa y cementerio roba 1 carta.
        map["Guardian Project"] =
        [
            new("guardian_project_etb", TriggerKind.EntersBattlefield, "Criatura no ficha única entra: robar 1 carta",
                IsUniqueNontokenOwnCreatureEntered,
                (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))
        ];

        // P-21: Consecrated Sphinx — oponente roba carta -> opción de robar 2 cartas.
        map["Consecrated Sphinx"] =
        [
            new("consecrated_sphinx_draw", TriggerKind.CardDrawn, "Oponente roba: puedes robar 2 cartas",
                (_, self, ev) => ev is CardDrawnEvent cd && cd.PlayerId != self.ControllerId,
                (s, i, e) => OptionChoiceManager.Queue(
                    s, i.ControllerId, "Consecrated Sphinx",
                    "Un oponente robó una carta. ¿Robar 2 cartas con Consecrated Sphinx?",
                    ["Robar 2 cartas", "No robar"],
                    new OptionChoiceContinuation(OptionChoiceContinuations.MayDrawCards, i.ControllerId, [2]),
                    e))
        ];

        // P-21: Manabarbs — girar tierra para maná hace 1 daño a ese jugador.
        map["Manabarbs"] =
        [
            new("manabarbs_tap_land", TriggerKind.LandTappedForMana, "Tierra girada para maná: 1 daño",
                (s, _, ev) => ev is PermanentTappedEvent { IsTapped: true } tapped
                    && CardFaceHelper.IsLand(s.GetCard(tapped.PermanentId)),
                ResolveDrawPunishDamage)
        ];
    }

    private static void ResolveDrawPunishDamage(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TriggeredPlayerId is not int pid) return;
        var source = state.Cards.TryGetValue(item.SourceInstanceId, out var c) ? c : null;
        var dmg = DamageReplacementCalculator.ComputeModifiedDamage(state, source, pid, 1, isCombatDamage: false, targetIsPlayer: true);
        if (dmg <= 0) return;
        ResourceEffectHandlers.AdjustLife(state, state.GetPlayer(pid), -dmg, events);
        events.Add(new DamageDealtEvent(item.SourceInstanceId, pid, dmg, false, false));
    }

    private static void ResolveAmuletUntap(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var perm)
            || perm.CurrentZone != Zone.Battlefield || !perm.IsTapped) return;
        perm.IsTapped = false;
        events.Add(new PermanentTappedEvent(perm.InstanceId, false));
    }

    private static bool ControlsColorPermanent(GameState state, int controllerId, string colorSymbol) =>
        state.Battlefield.Any(id =>
        {
            var perm = state.GetCard(id);
            return perm.ControllerId == controllerId && CardTypeHelper.HasColor(perm.Definition, colorSymbol);
        });

    private static bool IsUniqueNontokenOwnCreatureEntered(GameState state, CardInstance self, GameEvent ev)
    {
        if (ev is not PermanentEnteredBattlefieldEvent pe || pe.ControllerId != self.ControllerId) return false;
        var entered = state.GetCard(pe.PermanentId);
        if (entered.IsToken || !CardCharacteristicEvaluator.IsCreature(state, entered)) return false;

        var enteredName = CardFaceHelper.GetName(entered);
        var duplicateOnBoard = state.Battlefield.Any(id =>
        {
            if (id == entered.InstanceId) return false;
            var other = state.GetCard(id);
            return other.ControllerId == self.ControllerId
                && CardCharacteristicEvaluator.IsCreature(state, other)
                && CardFaceHelper.GetName(other).Equals(enteredName, StringComparison.OrdinalIgnoreCase);
        });
        if (duplicateOnBoard) return false;

        var ownerGraveyard = state.GetPlayer(self.ControllerId).Graveyard;
        return !ownerGraveyard.Any(id =>
        {
            var gyCard = state.GetCard(id);
            return CardTypeHelper.IsCreature(gyCard.Definition)
                && gyCard.Definition.Name.Equals(enteredName, StringComparison.OrdinalIgnoreCase);
        });
    }
}
