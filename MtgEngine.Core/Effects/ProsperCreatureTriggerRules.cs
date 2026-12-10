using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Disparadores automáticos de criaturas y Paradigm del mazo Prosper (P-24).
/// </summary>
internal static class ProsperCreatureTriggerRules
{
    public static void Register(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        // P-24: daño por entrada de artefacto y salida de tokens.
        map["Reckless Fireweaver"] =
        [
            new TriggerDefinition("reckless_fireweaver_etb", TriggerKind.EntersBattlefield,
                "Entra un artefacto que controlas: 1 daño a cada oponente",
                (s, self, ev) => ev is PermanentEnteredBattlefieldEvent pe
                    && pe.ControllerId == self.ControllerId
                    && LayerEvaluator.Evaluate(s, s.GetCard(pe.PermanentId)).Types.Contains("Artifact", StringComparer.OrdinalIgnoreCase),
                (s, i, e) => TriggerHandlers.DamageEachOpponent(s, i.SourceInstanceId, i.ControllerId, 1, e))
        ];

        map["Nadier's Nightblade"] =
        [
            new TriggerDefinition("nadiers_nightblade_token_leaves", TriggerKind.LeavesBattlefield,
                "Un token que controlas sale del campo: cada oponente pierde 1 vida y ganas 1 vida",
                (s, self, ev) => ev is ZoneChangedEvent { FromZone: Zone.Battlefield } zc
                    && s.Cards.TryGetValue(zc.CardInstanceId, out var left)
                    && left.IsToken
                    && left.LastBattlefieldControllerId == self.ControllerId,
                ResolveNightbladeDrain)
        ];

        // P-24: disparadores de hechizos (Winter, Dragon's Rage Channeler, Birgi, Electro).
        map["Winter, Team Player"] =
        [
            new TriggerDefinition("winter_noncreature_pump", TriggerKind.SpellCast,
                "Lanzas un hechizo no criatura: tus criaturas obtienen +1/+0 hasta fin de turno",
                IsOwnNoncreatureSpellCast,
                ResolveWinterPump)
        ];

        map["Dragon's Rage Channeler"] =
        [
            new TriggerDefinition("drc_surveil", TriggerKind.SpellCast,
                "Lanzas un hechizo no criatura: Surveil 1",
                IsOwnNoncreatureSpellCast,
                (s, i, e) => CardChoiceManager.QueueSurveil(s, i.ControllerId, "Dragon's Rage Channeler", 1, e))
        ];

        map["Birgi, God of Storytelling // Harnfel, Horn of Bounty"] =
        [
            new TriggerDefinition("birgi_spell_mana", TriggerKind.SpellCast,
                "Lanzas un hechizo: agrega {R} y no pierdes maná rojo al cambiar pasos/fases este turno",
                (s, self, ev) => self.CurrentZone == Zone.Battlefield
                    && !self.IsTransformed
                    && ev is SpellPutOnStackEvent spell
                    && spell.ControllerId == self.ControllerId
                    && NewDeckCommanderTriggerRules.IsNotCopy(s, spell),
                (s, i, e) =>
                {
                    s.GetPlayer(i.ControllerId).KeepsRedManaUntilEndOfTurn = true;
                    ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Red, 1, e);
                })
        ];

        map["Electro, Assaulting Battery"] =
        [
            new TriggerDefinition("electro_spell_mana", TriggerKind.SpellCast,
                "Lanzas un instantáneo o conjuro: agrega {R}",
                (s, self, ev) => self.CurrentZone == Zone.Battlefield
                    && ev is SpellPutOnStackEvent spell
                    && spell.ControllerId == self.ControllerId
                    && NewDeckCommanderTriggerRules.IsNotCopy(s, spell)
                    && CardTypeHelper.IsInstantOrSorcery(s.GetCard(spell.CardInstanceId).Definition),
                (s, i, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Red, 1, e)),
            new TriggerDefinition("electro_leaves_discharge", TriggerKind.LeavesBattlefield,
                "Sale del campo: puedes pagar {X} para hacer X daños a jugador objetivo",
                (_, self, ev) => ev is ZoneChangedEvent { FromZone: Zone.Battlefield } zc
                    && zc.CardInstanceId == self.InstanceId,
                ResolveElectroLeavesBattlefield)
        ];

        // P-24: disparadores de combate y objetivo (Treasonous Ogre, Goldspan Dragon, Professional Face-Breaker).
        map["Treasonous Ogre"] =
        [
            new TriggerDefinition("treasonous_ogre_dethrone", TriggerKind.Attacks,
                "Dethrone: ataca al jugador con más vida → contador +1/+1",
                MatchesDethroneAttack,
                (s, i, e) =>
                {
                    if (s.Cards.TryGetValue(i.SourceInstanceId, out var ogre) && ogre.CurrentZone == Zone.Battlefield)
                        PermanentLifecycleHelper.AddCounters(ogre, i.ControllerId, CounterType.PlusOnePlusOne, 1, e);
                })
        ];

        map["Goldspan Dragon"] =
        [
            new TriggerDefinition("goldspan_attack", TriggerKind.Attacks,
                "Ataca: crea un Treasure",
                (_, self, ev) => ev is AttackersDeclaredEvent ad && ad.AttackerToDefenderMap.ContainsKey(self.InstanceId),
                (s, i, e) => ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Treasure", 0, 0, e, "Artifact Token — Treasure")),
            new TriggerDefinition("goldspan_targeted", TriggerKind.Targeted,
                "Objetivo de un hechizo: crea un Treasure",
                (_, self, ev) => ev is SpellPutOnStackEvent spell && spell.TargetIds.Contains(self.InstanceId),
                (s, i, e) => ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Treasure", 0, 0, e, "Artifact Token — Treasure"))
        ];

        map["Professional Face-Breaker"] =
        [
            new TriggerDefinition("professional_face_breaker_combat", TriggerKind.CombatDamageToPlayer,
                "Una o más criaturas que controlas hacen daño de combate a un jugador: crea un Treasure",
                (s, self, ev) => ev is DamageDealtEvent { IsCombatDamage: true, Amount: > 0 } damage
                    && s.Cards.TryGetValue(damage.SourceId, out var attacker)
                    && attacker.ControllerId == self.ControllerId
                    && s.Players.Any(p => p.PlayerId == damage.TargetId),
                (s, i, e) => ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Treasure", 0, 0, e, "Artifact Token — Treasure"))
        ];

        // P-24: disparadores de Main 1 (Party Thrasher y Paradigm de Improvisation Capstone).
        map["Party Thrasher"] =
        [
            new TriggerDefinition("party_thrasher_main1", TriggerKind.PrecombatMain,
                "Inicio de Main 1: puedes descartar una carta para exiliar top 2 y elegir 1 jugable este turno",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.Main1 }
                    && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId
                    && s.GetPlayer(self.ControllerId).Hand.Count > 0,
                (s, i, e) => CardChoiceManager.Queue(
                    s, i.ControllerId, "Party Thrasher",
                    "Puedes descartar 1 carta para exiliar las 2 superiores y jugar 1 este turno",
                    Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(),
                    CardChoiceOperation.Discard, 0, 1, e,
                    CardChoiceContinuations.PartyThrasherImpulseFor(i.ControllerId)))
        ];

        map["Improvisation Capstone"] =
        [
            new TriggerDefinition("improvisation_capstone_paradigm", TriggerKind.PrecombatMain,
                "Paradigm: puedes lanzar una copia gratis de Improvisation Capstone desde el exilio",
                (s, self, ev) => self.CurrentZone == Zone.Exile
                    && ev is PhaseChangedEvent { Step: TurnStep.Main1 }
                    && s.Players[s.ActivePlayerIndex].PlayerId == self.OwnerId
                    && s.GetPlayer(self.OwnerId).ParadigmExiledCardIds.Contains(self.InstanceId),
                (s, i, e) => OptionChoiceManager.Queue(
                    s, i.ControllerId, "Improvisation Capstone",
                    "Paradigm: ¿lanzar una copia gratis de Improvisation Capstone?",
                    ["Lanzar copia gratis", "Declinar"],
                    new OptionChoiceContinuation(OptionChoiceContinuations.ParadigmCastCopy, i.ControllerId, [i.SourceInstanceId]),
                    e))
        ];
    }

    private static bool IsOwnNoncreatureSpellCast(GameState state, CardInstance self, GameEvent ev) =>
        self.CurrentZone == Zone.Battlefield
        && ev is SpellPutOnStackEvent spell
        && spell.ControllerId == self.ControllerId
        && NewDeckCommanderTriggerRules.IsNotCopy(state, spell)
        && !CardTypeHelper.IsCreature(state.GetCard(spell.CardInstanceId).Definition);

    private static void ResolveNightbladeDrain(GameState state, StackItem item, List<GameEvent> events)
    {
        foreach (var opponent in state.Players.Where(p => p.PlayerId != item.ControllerId && !p.HasLost))
            ResourceEffectHandlers.AdjustLife(opponent, -1, events);
        ResourceEffectHandlers.AdjustLife(state, state.GetPlayer(item.ControllerId), 1, events);
    }

    private static void ResolveWinterPump(GameState state, StackItem item, List<GameEvent> _)
    {
        foreach (var id in state.Battlefield)
        {
            var creature = state.GetCard(id);
            if (creature.ControllerId == item.ControllerId && CardCharacteristicEvaluator.IsCreature(state, creature))
                creature.UntilEndOfTurnPowerBonus++;
        }
    }

    private static bool MatchesDethroneAttack(GameState state, CardInstance self, GameEvent ev)
    {
        if (ev is not AttackersDeclaredEvent ad || !ad.AttackerToDefenderMap.TryGetValue(self.InstanceId, out var defenderId))
            return false;
        var alivePlayers = state.Players.Where(p => !p.HasLost).ToArray();
        if (alivePlayers.Length == 0) return false;
        var maxLife = alivePlayers.Max(p => p.Life);
        var defender = alivePlayers.FirstOrDefault(p => p.PlayerId == defenderId);
        return defender is not null && defender.Life == maxLife;
    }

    private static void ResolveElectroLeavesBattlefield(GameState state, StackItem item, List<GameEvent> events)
    {
        var controllerId = item.TriggeredPlayerId ?? item.ControllerId;
        var poolTotal = state.GetPlayer(controllerId).ManaPool.Total;
        if (poolTotal <= 0) return;

        TargetChoiceManager.Queue(
            state, controllerId, item.SourceInstanceId, "Electro, Assaulting Battery",
            $"Puedes pagar {poolTotal} de maná para hacer {poolTotal} daños a un jugador objetivo",
            TargetKind.Player, TargetChoiceEffectKind.ElectroDischarge, poolTotal, isOptional: true, events);
    }
}
