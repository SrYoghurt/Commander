using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using static MtgEngine.Tests.Support.FourPlayerMatchHelper;

namespace MtgEngine.Tests.Effects;

public sealed class MultiTargetAndCastOptionsBlockFourTests
{
    [Fact]
    public void PeelFromRealityAndPestInfestation_ShouldValidateAndResolveMultiTargetSlots()
    {
        var (engine, state) = CreateMain1();
        var ownBear = state.CreateCardInstance(Def("ob", "Grizzly Bears", ["Creature"], "2", "2"), 0, Zone.Battlefield);
        var oppBear = state.CreateCardInstance(Def("eb", "Hill Giant", ["Creature"], "3", "3"), 1, Zone.Battlefield);
        var peel = state.CreateCardInstance(Def("pr", "Peel from Reality", ["Instant"], manaCost: "{1}{U}", mv: 2), 0, Zone.Hand);

        var ring = state.CreateCardInstance(Def("sr", "Sol Ring", ["Artifact"]), 1, Zone.Battlefield);
        var study = state.CreateCardInstance(Def("rs", "Rhystic Study", ["Enchantment"]), 2, Zone.Battlefield);
        var pest = state.CreateCardInstance(Def("pi", "Pest Infestation", ["Sorcery"], manaCost: "{X}{X}{G}", mv: 1), 0, Zone.Hand);

        // 1) Peel from Reality requiere 1 criatura propia + 1 criatura rival
        state.GetPlayer(0).ManaPool.Add(ManaColor.Blue, 2);
        Assert.False(engine.ExecuteAction(new CastSpellAction(0, peel.InstanceId, [ownBear.InstanceId])).IsSuccess);
        Assert.False(engine.ExecuteAction(new CastSpellAction(0, peel.InstanceId, [oppBear.InstanceId, ownBear.InstanceId])).IsSuccess);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, peel.InstanceId, [ownBear.InstanceId, oppBear.InstanceId])).IsSuccess);
        PassRound(engine);
        Assert.Equal(Zone.Hand, ownBear.CurrentZone);
        Assert.Equal(Zone.Hand, oppBear.CurrentZone);

        // 2) Pest Infestation (X=2, coste {2}{2}{G} = 5 maná) destruye 2 objetivos y crea 4 Pests 1/1
        state.GetPlayer(0).ManaPool.Add(ManaColor.Green, 5);
        var castPest = engine.ExecuteAction(new CastSpellAction(0, pest.InstanceId, [ring.InstanceId, study.InstanceId], XValue: 2));
        Assert.True(castPest.IsSuccess, castPest.ErrorReason);
        PassRound(engine);
        Assert.Equal(Zone.Graveyard, ring.CurrentZone);
        Assert.Equal(Zone.Graveyard, study.CurrentZone);
        var pests = state.Battlefield.Select(state.GetCard).Where(c => c.Definition.Name == "Pest").ToArray();
        Assert.Equal(4, pests.Length);

        // Al morir un Pest, su controlador gana 1 vida
        var bolt = state.CreateCardInstance(Def("lb", "Lightning Bolt", ["Instant"], manaCost: "{R}", mv: 1), 0, Zone.Hand);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Red, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, bolt.InstanceId, [pests[0].InstanceId])).IsSuccess);
        PassRound(engine); // Bolt mata Pest -> trigger Pest dies
        PassRound(engine); // resuelve trigger -> +1 vida
        Assert.Equal(41, state.GetPlayer(0).Life);
    }

    [Fact]
    public void OverloadKickerAndMultikicker_ShouldUseUnifiedCastOptions()
    {
        var (engine, state) = CreateMain1();
        var ownPerm = state.CreateCardInstance(Def("op", "Sol Ring", ["Artifact"]), 0, Zone.Battlefield);
        var oppPerm1 = state.CreateCardInstance(Def("e1", "Arcane Signet", ["Artifact"]), 1, Zone.Battlefield);
        var oppPerm2 = state.CreateCardInstance(Def("e2", "Hill Giant", ["Creature"], "3", "3"), 2, Zone.Battlefield);

        var riftDef = Def("cr", "Cyclonic Rift", ["Instant"], manaCost: "{1}{U}", mv: 2) with
        {
            OracleText = "Return target nonland permanent you don't control to its owner's hand.\nOverload {6}{U}"
        };
        var rift = state.CreateCardInstance(riftDef, 0, Zone.Hand);

        var tearDef = Def("ta", "Tear Asunder", ["Instant"], manaCost: "{1}{G}", mv: 2) with
        {
            OracleText = "Kicker {1}{B}\nExile target artifact or enchantment. If this spell was kicked, exile target nonland permanent instead."
        };
        var tear = state.CreateCardInstance(tearDef, 0, Zone.Hand);

        var zethiDef = Def("zt", "Zethi, Arcane Blademaster", ["Creature"], "3", "3", supertypes: ["Legendary"], manaCost: "{1}{W}{U}", mv: 3) with
        {
            OracleText = "Multikicker {W/U}\nWhen Zethi, Arcane Blademaster enters, exile up to X target instant cards from your graveyard, where X is the number of times Zethi was kicked."
        };
        var zethi = state.CreateCardInstance(zethiDef, 0, Zone.Hand);
        var i1 = state.CreateCardInstance(Def("i1", "Opt", ["Instant"]), 0, Zone.Graveyard).InstanceId;
        var i2 = state.CreateCardInstance(Def("i2", "Consider", ["Instant"]), 0, Zone.Graveyard).InstanceId;
        var i3 = state.CreateCardInstance(Def("i3", "Curate", ["Instant"]), 0, Zone.Graveyard).InstanceId;

        // 1) Tear Asunder sin Kicker rechaza criatura; con Kicker {1}{B} la exilia
        state.GetPlayer(0).ManaPool.Add(ManaColor.Green, 2);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 2);
        Assert.False(engine.ExecuteAction(new CastSpellAction(0, tear.InstanceId, [oppPerm2.InstanceId])).IsSuccess);
        var kickedTear = engine.ExecuteAction(new CastSpellAction(0, tear.InstanceId, [oppPerm2.InstanceId], CastOption: CastOptionKind.Kicker, KickerCount: 1));
        Assert.True(kickedTear.IsSuccess, kickedTear.ErrorReason);
        PassRound(engine);
        Assert.Equal(Zone.Exile, oppPerm2.CurrentZone);

        // 2) Cyclonic Rift con Overload {6}{U} no requiere objetivo y devuelve todos los permanentes no-tierra rivales
        state.GetPlayer(0).ManaPool.Add(ManaColor.Blue, 7);
        var overloaded = engine.ExecuteAction(new CastSpellAction(0, rift.InstanceId, CastOption: CastOptionKind.Overload));
        Assert.True(overloaded.IsSuccess, overloaded.ErrorReason);
        PassRound(engine);
        Assert.Equal(Zone.Hand, oppPerm1.CurrentZone);
        Assert.Equal(Zone.Battlefield, ownPerm.CurrentZone);

        // 3) Zethi con Multikicker x3 ({1}{W}{U} + 3x {W/U}) permite exiliar hasta 3 instantáneos
        state.GetPlayer(0).ManaPool.Add(ManaColor.White, 3);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Blue, 3);
        var castZethi = engine.ExecuteAction(new CastSpellAction(0, zethi.InstanceId, CastOption: CastOptionKind.Kicker, KickerCount: 3));
        Assert.True(castZethi.IsSuccess, castZethi.ErrorReason);
        PassRound(engine); // resuelve Zethi -> encola ETB
        PassRound(engine); // resuelve ETB -> abre CardChoice con MaxSelect == 3
        var zethiChoice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(3, zethiChoice.MaxSelect);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, zethiChoice.ChoiceId, [i1, i2, i3])).IsSuccess);
        Assert.Equal(Zone.Exile, state.GetCard(i3).CurrentZone);
    }

    [Fact]
    public void FlashbackSpectacleAndSpree_ShouldPayOptionsAndResolveProperly()
    {
        var (engine, state) = CreateMain1();
        var mendingDef = Def("fm", "Faithful Mending", ["Instant"], manaCost: "{W}{U}", mv: 2) with
        {
            OracleText = "You gain 2 life, draw two cards, then discard two cards.\nFlashback {1}{W}{U}"
        };
        var mending = state.CreateCardInstance(mendingDef, 0, Zone.Graveyard);

        var lutsDef = Def("lu", "Light Up the Stage", ["Sorcery"], manaCost: "{2}{R}", mv: 3) with
        {
            OracleText = "Spectacle {R}\nExile the top two cards of your library. Until the end of your next turn, you may play those cards."
        };
        var luts = state.CreateCardInstance(lutsDef, 0, Zone.Hand);

        var avariceDef = Def("ia", "Insatiable Avarice", ["Sorcery"], manaCost: "{B}", mv: 1) with
        {
            OracleText = "Spree (Choose one or more additional costs.)\n+ {2} — Search your library for a card, then shuffle and put that card on top.\n+ {B}{B} — Target player draws three cards and loses 3 life."
        };
        var avarice = state.CreateCardInstance(avariceDef, 0, Zone.Hand);

        // 1) Flashback desde cementerio con {1}{W}{U} -> se exilia al resolver
        state.GetPlayer(0).ManaPool.Add(ManaColor.White, 2);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Blue, 1);
        var fbRes = engine.ExecuteAction(new CastSpellAction(0, mending.InstanceId, CastOption: CastOptionKind.Flashback));
        Assert.True(fbRes.IsSuccess, fbRes.ErrorReason);
        PassRound(engine);
        Assert.Equal(Zone.Exile, mending.CurrentZone);
        Assert.Equal(42, state.GetPlayer(0).Life);
        var discardChoice = Assert.Single(state.PendingCardChoices);
        var toDiscard = discardChoice.EligibleCardInstanceIds
            .Where(id => id != luts.InstanceId && id != avarice.InstanceId)
            .Take(2)
            .ToArray();
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, discardChoice.ChoiceId, toDiscard)).IsSuccess);

        // 2) Spectacle {R} falla si ningún oponente perdió vida; tras Spree de Insatiable Avarice (ambos modos sobre J1 -> -3 vida), Spectacle funciona por {R}!
        state.GetPlayer(0).ManaPool.Add(ManaColor.Red, 1);
        Assert.False(engine.ExecuteAction(new CastSpellAction(0, luts.InstanceId, CastOption: CastOptionKind.Spectacle)).IsSuccess);

        // 3) Insatiable Avarice Spree: ambos modos [0, 1] -> coste {B} + {2} + {B}{B} = {2}{B}{B}{B} (5 maná negro)
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 5);
        var spreeRes = engine.ExecuteAction(new CastSpellAction(0, avarice.InstanceId, TargetIds: [1], SelectedModes: [0, 1], CastOption: CastOptionKind.Spree));
        Assert.True(spreeRes.IsSuccess, spreeRes.ErrorReason);
        PassRound(engine);
        var search = Assert.Single(state.PendingLibrarySearches);
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, search.SearchId, [search.EligibleCardInstanceIds[0]])).IsSuccess);
        Assert.Equal(37, state.GetPlayer(1).Life); // J1 perdió 3 vidas

        // Ahora Spectacle {R} sí es legal porque J1 perdió vida este turno!
        var specRes = engine.ExecuteAction(new CastSpellAction(0, luts.InstanceId, CastOption: CastOptionKind.Spectacle));
        Assert.True(specRes.IsSuccess, specRes.ErrorReason);
        PassRound(engine);
        Assert.Equal(2, state.GetPlayer(0).Exile.Count(id => state.GetCard(id).ExilePlayPermission is not null));
    }

    [Fact]
    public void UnderworldBreachEscape_ShouldExileThreeOtherGraveyardCards()
    {
        var (engine, state) = CreateMain1();
        state.CreateCardInstance(Def("ub", "Underworld Breach", ["Enchantment"], manaCost: "{R}"), 0, Zone.Battlefield);
        var spell = state.CreateCardInstance(Def("esc", "Unmarked Sorcery", ["Sorcery"], manaCost: "{R}", mv: 1), 0, Zone.Graveyard);
        var costCards = new[]
        {
            state.CreateCardInstance(Def("cost1", "Grizzly Bears", ["Creature"], "2", "2"), 0, Zone.Graveyard),
            state.CreateCardInstance(Def("cost2", "Hill Giant", ["Creature"], "3", "3"), 0, Zone.Graveyard),
            state.CreateCardInstance(Def("cost3", "Elvish Mystic", ["Creature"], "1", "1"), 0, Zone.Graveyard)
        };
        state.GetPlayer(0).ManaPool.Add(ManaColor.Red, 1);

        var tooFewCards = engine.ExecuteAction(new CastSpellAction(
            0, spell.InstanceId, CastOption: CastOptionKind.Escape,
            AdditionalCostCardIds: [costCards[0].InstanceId, costCards[1].InstanceId]));
        Assert.False(tooFewCards.IsSuccess);
        Assert.All(costCards, card => Assert.Equal(Zone.Graveyard, card.CurrentZone));

        var escaped = engine.ExecuteAction(new CastSpellAction(
            0, spell.InstanceId, CastOption: CastOptionKind.Escape,
            AdditionalCostCardIds: costCards.Select(card => card.InstanceId).ToArray()));
        Assert.True(escaped.IsSuccess, escaped.ErrorReason);
        Assert.All(costCards, card => Assert.Equal(Zone.Exile, card.CurrentZone));
        Assert.Equal(Zone.Stack, spell.CurrentZone);

        PassRound(engine);
        Assert.Equal(Zone.Exile, spell.CurrentZone);
    }

    [Fact]
    public void CounteredEscapeAndFlashbackSpells_ShouldBeExiledInsteadOfReturningToGraveyard()
    {
        var (engine, state) = CreateMain1();
        state.CreateCardInstance(Def("ub", "Underworld Breach", ["Enchantment"]), 0, Zone.Battlefield);
        var spell = state.CreateCardInstance(Def("esc", "Unmarked Sorcery", ["Sorcery"], manaCost: "{R}", mv: 1), 0, Zone.Graveyard);
        var costs = new[]
        {
            state.CreateCardInstance(Def("c1", "Grizzly Bears", ["Creature"], "2", "2"), 0, Zone.Graveyard),
            state.CreateCardInstance(Def("c2", "Hill Giant", ["Creature"], "3", "3"), 0, Zone.Graveyard),
            state.CreateCardInstance(Def("c3", "Elvish Mystic", ["Creature"], "1", "1"), 0, Zone.Graveyard)
        };
        var counterspell = state.CreateCardInstance(Def("counter", "Counterspell", ["Instant"], manaCost: "{U}{U}", mv: 2), 1, Zone.Hand);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Red, 1);
        state.GetPlayer(1).ManaPool.Add(ManaColor.Blue, 2);

        var cast = engine.ExecuteAction(new CastSpellAction(
            0, spell.InstanceId, CastOption: CastOptionKind.Escape,
            AdditionalCostCardIds: costs.Select(card => card.InstanceId).ToArray()));
        Assert.True(cast.IsSuccess, cast.ErrorReason);
        var spellStackId = Assert.Single(state.Stack, item => item.SourceInstanceId == spell.InstanceId).StackItemId;
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        var counter = engine.ExecuteAction(new CastSpellAction(1, counterspell.InstanceId, [spellStackId]));
        Assert.True(counter.IsSuccess, counter.ErrorReason);

        PassRound(engine);
        Assert.Equal(Zone.Exile, spell.CurrentZone);

        var flashbackSpell = state.CreateCardInstance(Def("fb", "Unmarked Instant", ["Instant"], manaCost: "{R}", mv: 1) with
        {
            OracleText = "Flashback {R}"
        }, 0, Zone.Graveyard);
        var secondCounterspell = state.CreateCardInstance(Def("counter2", "Counterspell", ["Instant"], manaCost: "{U}{U}", mv: 2), 1, Zone.Hand);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Red, 1);
        state.GetPlayer(1).ManaPool.Add(ManaColor.Blue, 2);

        var flashbackCast = engine.ExecuteAction(new CastSpellAction(0, flashbackSpell.InstanceId, CastOption: CastOptionKind.Flashback));
        Assert.True(flashbackCast.IsSuccess, flashbackCast.ErrorReason);
        var flashbackStackId = Assert.Single(state.Stack, item => item.SourceInstanceId == flashbackSpell.InstanceId).StackItemId;
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        var secondCounter = engine.ExecuteAction(new CastSpellAction(1, secondCounterspell.InstanceId, [flashbackStackId]));
        Assert.True(secondCounter.IsSuccess, secondCounter.ErrorReason);

        PassRound(engine);
        Assert.Equal(Zone.Exile, flashbackSpell.CurrentZone);
    }

    [Fact]
    public void SixRetrace_ShouldDiscardALandToCastNonlandPermanentFromGraveyard()
    {
        var (engine, state) = CreateMain1();
        state.CreateCardInstance(Def("six", "Six", ["Creature"], "2", "4"), 0, Zone.Battlefield);
        var creature = state.CreateCardInstance(Def("creature", "Grizzly Bears", ["Creature"], "2", "2", manaCost: "{1}{G}", mv: 2), 0, Zone.Graveyard);
        var discardedLand = state.CreateCardInstance(Def("forest", "Forest", ["Land"]), 0, Zone.Hand);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Green, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 1);

        var result = engine.ExecuteAction(new CastSpellAction(
            0, creature.InstanceId, AdditionalCostCardId: discardedLand.InstanceId, CastOption: CastOptionKind.Retrace));

        Assert.True(result.IsSuccess, result.ErrorReason);
        Assert.Equal(Zone.Graveyard, discardedLand.CurrentZone);
        Assert.Equal(Zone.Stack, creature.CurrentZone);
        PassRound(engine);
        Assert.Equal(Zone.Battlefield, creature.CurrentZone);
    }
}
