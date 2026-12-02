using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Scripting;

/// <summary>
/// Construye predicados de coincidencia deterministas para <see cref="CompiledTrigger"/>.
/// </summary>
internal static class CompiledTriggerMatcher
{
    public static Func<GameState, CardInstance, GameEvent, bool> Build(CompiledTrigger t) => t.Kind switch
    {
        TriggerKind.EntersBattlefield => (s, self, ev) => MatchesEtb(s, self, t, ev),
        TriggerKind.Dies => (s, self, ev) => MatchesDies(s, self, t, ev),
        TriggerKind.Landfall => (s, self, ev) =>
            ev is PermanentEnteredBattlefieldEvent pe && pe.ControllerId == self.ControllerId && CardFaceHelper.IsLand(s.GetCard(pe.PermanentId)),
        TriggerKind.SpellCast => (s, self, ev) => MatchesSpellCast(s, self, t, ev),
        TriggerKind.Attacks => (_, self, ev) =>
            ev is AttackersDeclaredEvent ad && ad.AttackerToDefenderMap.ContainsKey(self.InstanceId),
        TriggerKind.Upkeep => (s, self, ev) =>
            ev is PhaseChangedEvent { Step: TurnStep.Upkeep } && MatchesActivePlayerScope(s, self, t.PlayerScope),
        TriggerKind.PrecombatMain => (s, self, ev) =>
            ev is PhaseChangedEvent { Step: TurnStep.Main1 } && MatchesActivePlayerScope(s, self, t.PlayerScope),
        TriggerKind.BeginningOfCombat => (s, self, ev) =>
            ev is PhaseChangedEvent { Step: TurnStep.BeginningOfCombat } && MatchesActivePlayerScope(s, self, t.PlayerScope),
        TriggerKind.EndStep => (s, self, ev) =>
            ev is PhaseChangedEvent { Step: TurnStep.EndStep } && MatchesActivePlayerScope(s, self, t.PlayerScope),
        TriggerKind.CardDrawn => (s, self, ev) => MatchesCardDrawn(s, self, t, ev),
        TriggerKind.Sacrificed => (s, self, ev) => MatchesSacrificed(s, self, t, ev),
        TriggerKind.CombatDamageToPlayer => (_, self, ev) =>
            ev is DamageDealtEvent { IsCombatDamage: true, Amount: > 0 } dd && dd.SourceId == self.InstanceId,
        TriggerKind.DamageDealt => (s, self, ev) => MatchesDamageDealt(s, self, t, ev),
        TriggerKind.OpponentLostLife => (_, self, ev) => MatchesLifeLost(self, t, ev),
        TriggerKind.LandTappedForMana => (s, _, ev) =>
            ev is PermanentTappedEvent { IsTapped: true } pt && CardFaceHelper.IsLand(s.GetCard(pt.PermanentId)),
        _ => (_, _, _) => false
    };

    private static bool MatchesEtb(GameState s, CardInstance self, CompiledTrigger t, GameEvent ev)
    {
        if (ev is not PermanentEnteredBattlefieldEvent pe) return false;
        if (t.SelfOnly || t.CardFilter == TriggerCardFilter.Self) return pe.PermanentId == self.InstanceId;
        if (!MatchesScope(self.ControllerId, pe.ControllerId, t.PlayerScope)) return false;

        var card = s.GetCard(pe.PermanentId);
        return t.CardFilter switch
        {
            TriggerCardFilter.Creature => CardCharacteristicEvaluator.IsCreature(s, card),
            TriggerCardFilter.Land => CardFaceHelper.IsLand(card),
            TriggerCardFilter.TappedPermanent => pe.Tapped,
            TriggerCardFilter.TappedLand => pe.Tapped && CardFaceHelper.IsLand(card),
            TriggerCardFilter.Subtype => card.Definition.Subtypes.Any(st => st.Equals(t.FilterSubtype, StringComparison.OrdinalIgnoreCase)),
            _ => true
        };
    }

    private static bool MatchesDies(GameState s, CardInstance self, CompiledTrigger t, GameEvent ev)
    {
        if (ev is not ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } zc) return false;
        if (t.SelfOnly || t.CardFilter == TriggerCardFilter.Self) return zc.CardInstanceId == self.InstanceId;
        var dead = s.GetCard(zc.CardInstanceId);
        if (t.CardFilter == TriggerCardFilter.OtherCreature) return zc.CardInstanceId != self.InstanceId && CardFaceHelper.IsCreature(dead);
        return t.CardFilter == TriggerCardFilter.Creature ? CardFaceHelper.IsCreature(dead) : true;
    }

    private static bool MatchesSpellCast(GameState s, CardInstance self, CompiledTrigger t, GameEvent ev)
    {
        if (ev is not SpellPutOnStackEvent sp) return false;
        if (t.SelfOnly || t.CardFilter == TriggerCardFilter.Self) return sp.CardInstanceId == self.InstanceId;
        if (!MatchesScope(self.ControllerId, sp.ControllerId, t.PlayerScope)) return false;
        if (t.RequiresYourTurn && s.Players[s.ActivePlayerIndex].PlayerId != self.ControllerId) return false;
        if (t.ExactSpellCountThisTurn > 0 && s.GetPlayer(sp.ControllerId).SpellsCastThisTurn != t.ExactSpellCountThisTurn) return false;

        var def = s.GetCard(sp.CardInstanceId).Definition;
        if (t.OwnInstantOrSorceryOnly || t.CardFilter == TriggerCardFilter.InstantOrSorcery)
            return CardTypeHelper.IsInstantOrSorcery(def);
        if (t.CardFilter == TriggerCardFilter.NonCreature) return !CardTypeHelper.IsCreature(def);
        return true;
    }

    private static bool MatchesCardDrawn(GameState s, CardInstance self, CompiledTrigger t, GameEvent ev)
    {
        if (ev is not CardDrawnEvent cd) return false;
        if (!MatchesScope(self.ControllerId, cd.PlayerId, t.PlayerScope)) return false;
        if (!t.RequiresRedPermanentControlled) return true;
        return s.Battlefield.Any(id =>
        {
            var perm = s.GetCard(id);
            return perm.ControllerId == self.ControllerId && CardTypeHelper.HasColor(perm.Definition, "R");
        });
    }

    private static bool MatchesSacrificed(GameState s, CardInstance self, CompiledTrigger t, GameEvent ev)
    {
        if (ev is not PermanentSacrificedEvent ps) return false;
        if (!MatchesScope(self.ControllerId, ps.ControllerId, t.PlayerScope)) return false;
        if (t.RequiresYourTurn && s.Players[s.ActivePlayerIndex].PlayerId != self.ControllerId) return false;
        if (t.CardFilter == TriggerCardFilter.NonTokenPermanent)
            return !s.GetCard(ps.PermanentId).IsToken && ps.PermanentId != self.InstanceId;
        return true;
    }

    private static bool MatchesDamageDealt(GameState s, CardInstance self, CompiledTrigger t, GameEvent ev)
    {
        if (ev is not DamageDealtEvent { Amount: > 0 } dd) return false;
        if (!s.Cards.TryGetValue(dd.SourceId, out var src) || src.ControllerId != self.ControllerId) return false;
        return !t.RequiresRedSource || CardTypeHelper.HasColor(src.Definition, "R");
    }

    private static bool MatchesLifeLost(CardInstance self, CompiledTrigger t, GameEvent ev)
    {
        if (ev is not LifeChangedEvent lc || lc.NewLife >= lc.OldLife) return false;
        if (!MatchesScope(self.ControllerId, lc.PlayerId, t.PlayerScope)) return false;
        return !t.RequiresExactLifeLossOne || (lc.OldLife - lc.NewLife) == 1;
    }

    private static bool MatchesActivePlayerScope(GameState s, CardInstance self, TriggerPlayerScope scope) =>
        scope == TriggerPlayerScope.Any || MatchesScope(self.ControllerId, s.Players[s.ActivePlayerIndex].PlayerId, scope);

    private static bool MatchesScope(int controllerId, int eventPlayerId, TriggerPlayerScope scope) => scope switch
    {
        TriggerPlayerScope.You => eventPlayerId == controllerId,
        TriggerPlayerScope.Opponent => eventPlayerId != controllerId,
        _ => true
    };
}
