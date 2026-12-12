using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;
using static MtgEngine.Tests.Support.FourPlayerMatchHelper;

namespace MtgEngine.Tests.Effects;

public sealed class PlayFromExileBlockTwoTests
{
    [Fact]
    public void ActOnImpulse_ShouldAllowPlayingLandAndSpellFromExileAndExpireAtCleanup()
    {
        var (engine, state) = CreateMain1();
        var lib = state.GetPlayer(0).Library;
        var exiledLand = state.CreateCardInstance(Def("el", "Mountain", ["Land"], subtypes: ["Mountain"]), 0, Zone.Library);
        var exiledBolt = state.CreateCardInstance(Def("eb", "Lightning Bolt", ["Instant"], manaCost: "{R}", mv: 1), 0, Zone.Library);
        var exiledUnplayed = state.CreateCardInstance(Def("eu", "Shock", ["Instant"], manaCost: "{R}", mv: 1), 0, Zone.Library);
        // Asegurar top 3 exactos (últimos 3 de la lista)
        lib.Remove(exiledLand.InstanceId); lib.Remove(exiledBolt.InstanceId); lib.Remove(exiledUnplayed.InstanceId);
        lib.Add(exiledUnplayed.InstanceId); lib.Add(exiledBolt.InstanceId); lib.Add(exiledLand.InstanceId);

        var actId = state.CreateCardInstance(Def("aoi", "Act on Impulse", ["Sorcery"], manaCost: "{2}{R}", mv: 3), 0, Zone.Hand).InstanceId;
        state.GetPlayer(0).ManaPool.Add(ManaColor.Red, 4);

        Assert.True(engine.ExecuteAction(new CastSpellAction(0, actId)).IsSuccess);
        PassRound(engine);

        Assert.Equal(Zone.Exile, exiledLand.CurrentZone);
        Assert.Equal(Zone.Exile, exiledBolt.CurrentZone);
        Assert.Equal(Zone.Exile, exiledUnplayed.CurrentZone);

        var view = PlayerViewStateBuilder.Build(state, 0);
        Assert.Contains(view.ViewerPlayableExile, c => c.InstanceId == exiledBolt.InstanceId);
        Assert.Empty(PlayerViewStateBuilder.Build(state, 1).ViewerPlayableExile);

        // Jugar tierra y lanzar hechizo desde el exilio
        Assert.True(engine.ExecuteAction(new PlayLandAction(0, exiledLand.InstanceId)).IsSuccess);
        Assert.Equal(Zone.Battlefield, exiledLand.CurrentZone);

        Assert.True(engine.ExecuteAction(new CastSpellAction(0, exiledBolt.InstanceId, [1])).IsSuccess);
        PassRound(engine);
        Assert.Equal(37, state.GetPlayer(1).Life);
        Assert.Null(exiledBolt.ExilePlayPermission);

        // Al terminar el turno actual, la carta no jugada pierde el permiso de exilio
        AdvanceToNextTurn(engine);
        Assert.Null(exiledUnplayed.ExilePlayPermission);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Red, 1);
        Assert.False(engine.ExecuteAction(new CastSpellAction(0, exiledUnplayed.InstanceId, [1])).IsSuccess);
    }

    [Fact]
    public void WrennsResolveAndObNixilis_ShouldPersistUntilEndOfAllowedPlayersNextTurn()
    {
        var (engine, state) = CreateMain1();
        var ob = state.CreateCardInstance(Def("ob", "Ob Nixilis, Captive Kingpin", ["Creature"], "4", "3", supertypes: ["Legendary"]), 0, Zone.Battlefield);
        var exiledSpell = state.CreateCardInstance(Def("es", "Opt", ["Instant"], manaCost: "{U}", mv: 1), 0, Zone.Library);
        var lib = state.GetPlayer(0).Library;
        lib.Remove(exiledSpell.InstanceId);
        lib.Add(exiledSpell.InstanceId);

        // 1) Pérdida exacta de 1 vida en oponente dispara Ob Nixilis -> +1/+1 y exilia top jugable hasta tu próximo fin de turno
        ResourceEffectHandlers.AdjustLife(state.GetPlayer(1), -1, []);
        var events = new List<MtgEngine.Core.Events.GameEvent>();
        // Usar trigger real vía Mayhem Devil (1 daño -> 1 vida perdida)
        state.CreateCardInstance(Def("md", "Mayhem Devil", ["Creature"], "3", "3"), 0, Zone.Battlefield);
        ResourceEffectHandlers.CreateToken(state, 0, "Treasure", 0, 0, events, "Artifact Token — Treasure");
        var treasure = state.Battlefield.First(id => state.GetCard(id).Definition.Name == "Treasure");
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, treasure, 0, ManaChoice: ManaColor.Red)).IsSuccess);
        PassRound(engine); // resuelve Mayhem Devil -> elegir J1
        var mdChoice = Assert.Single(state.PendingTargetChoices);
        Assert.True(engine.ExecuteAction(new ResolveTargetChoiceAction(0, mdChoice.ChoiceId, 1, TargetIsPlayer: true)).IsSuccess);
        PassRound(engine); // resuelve Ob Nixilis

        Assert.Equal(1, ob.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne, 0));
        Assert.Equal(Zone.Exile, exiledSpell.CurrentZone);
        Assert.NotNull(exiledSpell.ExilePlayPermission);

        // Al terminar el turno 1 de J0, el permiso SIGUE vigente (dura hasta el fin del próximo turno de J0)
        AdvanceToNextTurn(engine); // Turno 2 (J1)
        Assert.NotNull(exiledSpell.ExilePlayPermission);

        // Avanzar hasta que J0 vuelva a tener turno (Turno 5) y luego pase su turno (Turno 6)
        while (state.Players[state.ActivePlayerIndex].PlayerId != 0) AdvanceToNextTurn(engine);
        Assert.NotNull(exiledSpell.ExilePlayPermission); // Todavía jugable en el siguiente turno de J0!
        AdvanceToNextTurn(engine); // Terminó el siguiente turno de J0 -> ahora sí caduca
        Assert.Null(exiledSpell.ExilePlayPermission);
    }

    [Fact]
    public void OppositionAgent_ShouldAllowCastingOpponentsExiledCardWithAnyColorMana()
    {
        var (engine, state) = CreateMain1();
        state.CreateCardInstance(Def("oa", "Opposition Agent", ["Creature"], "3", "2"), 0, Zone.Battlefield);
        var oppSpell = state.CreateCardInstance(Def("cs", "Lightning Bolt", ["Instant"], manaCost: "{R}", mv: 1), 1, Zone.Library);
        state.GetPlayer(1).Library.Remove(oppSpell.InstanceId);
        state.GetPlayer(1).Library.Insert(0, oppSpell.InstanceId); // evitar que J1 la robe en su Draw step
        var tutor = state.CreateCardInstance(Def("dt", "Demonic Tutor", ["Sorcery"], manaCost: "{1}{B}", mv: 2), 1, Zone.Hand);

        // Pasar hasta Main1 de J1
        AdvanceToNextTurn(engine);
        while (state.CurrentStep != TurnStep.Main1)
            Assert.True(engine.ExecuteAction(new PassPriorityAction(state.Players[state.PriorityPlayerIndex].PlayerId)).IsSuccess);

        state.GetPlayer(1).ManaPool.Add(ManaColor.Black, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(1, tutor.InstanceId)).IsSuccess);
        PassRound(engine); // Opposition Agent intercepta la búsqueda de J1 -> J0 elige carta a exiliar

        var search = Assert.Single(state.PendingLibrarySearches);
        Assert.Equal(0, search.PlayerId);
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, search.SearchId, [oppSpell.InstanceId])).IsSuccess);
        Assert.Equal(Zone.Exile, oppSpell.CurrentZone);

        // J0 puede lanzar el Lightning Bolt ({R}) de J1 usando maná NEGRO ({B}) gracias a SpendManaAsAnyColor
        Assert.True(engine.ExecuteAction(new PassPriorityAction(1)).IsSuccess); // pasar prioridad a J2
        Assert.True(engine.ExecuteAction(new PassPriorityAction(2)).IsSuccess); // a J3
        Assert.True(engine.ExecuteAction(new PassPriorityAction(3)).IsSuccess); // a J0
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 1);
        var castStolen = engine.ExecuteAction(new CastSpellAction(0, oppSpell.InstanceId, [1]));
        Assert.True(castStolen.IsSuccess, castStolen.ErrorReason);
        PassRound(engine);
        Assert.Equal(37, state.GetPlayer(1).Life);
    }

    [Fact]
    public void MosswortBridge_Hideaway4_ShouldExileChosenCardAndAllowFreeCastWhenPowerAtLeast10()
    {
        var (engine, state) = CreateMain1();
        var bridge = state.CreateCardInstance(Def("mb", "Mosswort Bridge", ["Land"]), 0, Zone.Hand);
        var bigCreature = state.CreateCardInstance(Def("bc", "Colossal Dreadmaw", ["Creature"], "6", "6"), 0, Zone.Battlefield);
        var bigCreature2 = state.CreateCardInstance(Def("bc2", "Craw Wurm", ["Creature"], "6", "4"), 0, Zone.Battlefield);
        var hiddenBolt = state.CreateCardInstance(Def("hb", "Lightning Bolt", ["Instant"], manaCost: "{R}", mv: 1), 0, Zone.Library);
        var lib = state.GetPlayer(0).Library;
        lib.Remove(hiddenBolt.InstanceId);
        lib.Add(hiddenBolt.InstanceId); // en el top 4
        _ = bigCreature; _ = bigCreature2;

        Assert.True(engine.ExecuteAction(new PlayLandAction(0, bridge.InstanceId)).IsSuccess);
        PassRound(engine); // resuelve ETB Hideaway 4 -> PendingCardChoice sobre top 4
        var hideaway = Assert.Single(state.PendingCardChoices);
        Assert.Contains(hiddenBolt.InstanceId, hideaway.EligibleCardInstanceIds);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, hideaway.ChoiceId, [hiddenBolt.InstanceId])).IsSuccess);
        Assert.Equal(Zone.Exile, hiddenBolt.CurrentZone);

        // Enderezar Mosswort Bridge y activar {G}, {T} con poder total 12 >= 10 -> pregunta si lanzar gratis
        bridge.IsTapped = false;
        state.GetPlayer(0).ManaPool.Add(ManaColor.Green, 1);
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, bridge.InstanceId, 0)).IsSuccess);
        PassRound(engine);
        var hideawayPrompt = Assert.Single(state.PendingOptionChoices);
        Assert.Equal("Mosswort Bridge", hideawayPrompt.SourceName);
        Assert.Equal(0, state.GetPlayer(0).ManaPool.Total);

        // Aceptar lanzar Lightning Bolt gratis -> elegir objetivo J1 -> resuelve con 0 maná
        Assert.True(engine.ExecuteAction(new ResolveOptionChoiceAction(0, hideawayPrompt.ChoiceId, 0)).IsSuccess);
        var targetChoice = Assert.Single(state.PendingTargetChoices);
        Assert.True(engine.ExecuteAction(new ResolveTargetChoiceAction(0, targetChoice.ChoiceId, 1, TargetIsPlayer: true)).IsSuccess);
        PassRound(engine);
        Assert.Equal(37, state.GetPlayer(1).Life);
    }

    private static void AdvanceToNextTurn(GameEngine engine)
    {
        var startTurn = engine.State.TurnNumber;
        for (var guard = 0; guard < 120 && engine.State.TurnNumber == startTurn; guard++)
        {
            if (engine.State.PendingCardChoices.Count > 0)
            {
                var c = engine.State.PendingCardChoices[0];
                Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(c.PlayerId, c.ChoiceId, c.EligibleCardInstanceIds.Take(c.MinSelect).ToArray())).IsSuccess);
                continue;
            }
            var holder = engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId;
            Assert.True(engine.ExecuteAction(new PassPriorityAction(holder)).IsSuccess);
        }
        Assert.True(engine.State.TurnNumber > startTurn);
    }
}
