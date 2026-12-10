using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace MtgEngine.Tests.Effects;

public sealed class DoubleFacedAndTokenTests
{
    [Fact]
    public void ModalDfc_ShouldEnterBattlefieldAsBackFaceLandAndCastFrontSpell()
    {
        var malakirDef = new CardDefinition
        {
            OracleId = "mr",
            ScryfallId = "mr",
            Name = "Malakir Rebirth // Malakir Mire",
            ManaCost = "{B}",
            ManaValue = 1,
            TypeLine = "Instant // Land",
            Types = ["Instant"],
            OracleText = "Return target creature tapped if it dies.\n//\nThis land enters tapped.\n{T}: Add {B}.",
            Layout = "modal_dfc",
            ImagePath = "images/mr.jpg",
            BackFace = new CardFaceDefinition
            {
                Name = "Malakir Mire",
                TypeLine = "Land",
                Types = ["Land"],
                OracleText = "This land enters tapped.\n{T}: Add {B}.",
                ImagePath = "images/mr_back.jpg"
            }
        };
        Assert.False(CardTypeHelper.IsLand(malakirDef));
        Assert.True(CardTypeHelper.IsInstantOrSorcery(malakirDef));
        var bear = SimpleDef("br", "Grizzly Bears", "{1}{G}", ["Creature"], "2", "2");
        var terminate = SimpleDef("tm", "Terminate", "{B}{R}", ["Instant"], null, null);

        var state = CreateBaseState();
        var mireInHand = state.CreateCardInstance(malakirDef, 0, Zone.Hand).InstanceId;
        var rebirthInHand = state.CreateCardInstance(malakirDef, 0, Zone.Hand).InstanceId;
        var bearId = state.CreateCardInstance(bear, 0, Zone.Battlefield).InstanceId;
        var termId = state.CreateCardInstance(terminate, 1, Zone.Hand).InstanceId;

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        // Jugar cara posterior como tierra (entra girada y transformada)
        var playBack = engine.ExecuteAction(new PlayLandAction(0, mireInHand, PlayBackFace: true));
        Assert.True(playBack.IsSuccess, playBack.ErrorReason);
        var mireCard = state.GetCard(mireInHand);
        Assert.True(mireCard.IsTransformed);
        Assert.True(mireCard.IsTapped);

        var view = PlayerViewStateBuilder.Build(state, 0);
        var mireView = view.Battlefield.First(c => c.InstanceId == mireInHand);
        Assert.Equal("Malakir Mire", mireView.Name);
        Assert.Equal("images/mr_back.jpg", mireView.ImagePath);
        Assert.Contains(ManaColor.Black, mireView.AvailableTapManaColors);

        var frontView = view.ViewerHand.Single(c => c.InstanceId == rebirthInHand);
        Assert.Equal("Instant", frontView.TypeLine);
        Assert.DoesNotContain("//", frontView.OracleText, StringComparison.Ordinal);

        // Enderezar y girar Malakir Mire genera {B}
        mireCard.IsTapped = false;
        Assert.True(engine.ExecuteAction(new TapPermanentForManaAction(0, mireInHand, ManaColor.Black)).IsSuccess);
        Assert.Equal(1, state.Players[0].ManaPool.Black);

        // Lanzar cara frontal (Malakir Rebirth) y destruir la criatura -> regresa girada
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, rebirthInHand, [bearId])).IsSuccess);
        PassRound(engine);
        Assert.Equal(38, state.Players[0].Life);

        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        state.Players[1].ManaPool.Add(ManaColor.Black, 1);
        state.Players[1].ManaPool.Add(ManaColor.Red, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(1, termId, [bearId])).IsSuccess);
        PassRound(engine);
        Assert.Equal(Zone.Battlefield, state.GetCard(bearId).CurrentZone);
        Assert.True(state.GetCard(bearId).IsTapped);
    }

    [Fact]
    public void P27_ModalDfcPathway_ShouldUseOnlyTheSelectedFaceManaAbility()
    {
        var pathway = new CardDefinition
        {
            OracleId = "bp",
            ScryfallId = "bp",
            Name = "Blightstep Pathway // Searstep Pathway",
            TypeLine = "Land // Land",
            Types = ["Land"],
            OracleText = "{T}: Add {B}.\n//\n{T}: Add {R}.",
            Layout = "modal_dfc",
            BackFace = new CardFaceDefinition
            {
                Name = "Searstep Pathway",
                TypeLine = "Land",
                Types = ["Land"],
                OracleText = "{T}: Add {R}.",
                ImagePath = "images/pathway_back.jpg"
            }
        };
        var state = CreateBaseState();
        var cardId = state.CreateCardInstance(pathway, 0, Zone.Hand).InstanceId;
        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        var result = engine.ExecuteAction(new PlayLandAction(0, cardId, PlayBackFace: true));
        Assert.True(result.IsSuccess, result.ErrorReason);

        var card = state.GetCard(cardId);
        Assert.True(card.IsTransformed);
        var view = PlayerViewStateBuilder.Build(state, 0).Battlefield.Single(c => c.InstanceId == cardId);
        Assert.Equal("Searstep Pathway", view.Name);
        Assert.Equal("images/pathway_back.jpg", view.ImagePath);
        Assert.Equal([ManaColor.Red], view.AvailableTapManaColors);

        Assert.True(engine.ExecuteAction(new TapPermanentForManaAction(0, cardId, ManaColor.Red)).IsSuccess);
        Assert.Equal(1, state.Players[0].ManaPool.Red);
    }

    [Fact]
    public void NissaAndPrimalAmulet_ShouldTransformAndActivateBackFace()
    {
        var nissaDef = new CardDefinition
        {
            OracleId = "nv",
            ScryfallId = "nv",
            Name = "Nissa, Vastwood Seer // Nissa, Sage Animist",
            ManaCost = "{2}{G}",
            ManaValue = 3,
            TypeLine = "Legendary Creature — Elf Scout",
            Types = ["Creature"],
            Supertypes = ["Legendary"],
            Subtypes = ["Elf", "Scout"],
            BasePower = "2",
            BaseToughness = "2",
            Layout = "transform",
            ImagePath = "images/nissa.jpg",
            BackFace = new CardFaceDefinition
            {
                Name = "Nissa, Sage Animist",
                TypeLine = "Legendary Planeswalker — Nissa",
                Types = ["Planeswalker"],
                Supertypes = ["Legendary"],
                Subtypes = ["Nissa"],
                BaseLoyalty = "3",
                ImagePath = "images/nissa_back.jpg"
            }
        };
        var amuletDef = new CardDefinition
        {
            OracleId = "pa",
            ScryfallId = "pa",
            Name = "Primal Amulet // Primal Wellspring",
            ManaCost = "{4}",
            ManaValue = 4,
            TypeLine = "Artifact",
            Types = ["Artifact"],
            Layout = "transform",
            ImagePath = "images/pa.jpg",
            BackFace = new CardFaceDefinition
            {
                Name = "Primal Wellspring",
                TypeLine = "Land",
                Types = ["Land"],
                OracleText = "{T}: Add one mana of any color.",
                ImagePath = "images/pa_back.jpg"
            }
        };
        var forest = new CardDefinition
        {
            OracleId = "fo", ScryfallId = "fo", Name = "Forest", TypeLine = "Basic Land — Forest",
            Types = ["Land"], Supertypes = ["Basic"], Subtypes = ["Forest"]
        };
        var opt = SimpleDef("opt", "Opt", "{U}", ["Instant"], null, null);

        var state = CreateBaseState();
        var nissaId = state.CreateCardInstance(nissaDef, 0, Zone.Hand).InstanceId;
        var amuletId = state.CreateCardInstance(amuletDef, 0, Zone.Battlefield).InstanceId;
        for (var i = 0; i < 6; i++) state.CreateCardInstance(forest, 0, Zone.Battlefield);
        var seventhForestId = state.CreateCardInstance(forest, 0, Zone.Hand).InstanceId;
        var optIds = Enumerable.Range(0, 4).Select(_ => state.CreateCardInstance(opt, 0, Zone.Hand).InstanceId).ToArray();

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        // Nissa entra -> ETB busca Forest; al jugar 7ª tierra -> transforma a Nissa, Sage Animist con 3 Loyalty
        state.Players[0].ManaPool.Add(ManaColor.Green, 3);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, nissaId)).IsSuccess);
        PassRound(engine); // resuelve Nissa
        PassRound(engine); // resuelve ETB Forest

        Assert.True(engine.ExecuteAction(new PlayLandAction(0, seventhForestId)).IsSuccess);
        PassRound(engine); // resuelve Nissa Landfall -> exilia y regresa transformada
        var nissaCard = state.GetCard(nissaId);
        Assert.True(nissaCard.IsTransformed);
        Assert.Equal(3, nissaCard.Counters[CounterType.Loyalty]);
        Assert.False(CardFaceHelper.IsCreature(nissaCard));

        // Activar -2 de Nissa, Sage Animist -> crea token Ashaya 4/4 con imagen de token
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, nissaId, 1)).IsSuccess);
        PassRound(engine);
        var ashaya = state.Battlefield.Select(state.GetCard).First(c => c.Definition.Name == "Ashaya, the Awoken World");
        Assert.Equal("images/tokens/ashaya,_the_awoken_world.jpg", ashaya.Definition.ImagePath);

        // Primal Amulet reduce Opt en {1} (gratis con {U}!) y al 4º carga se transforma en Primal Wellspring (Land)
        foreach (var optId in optIds)
        {
            state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
            Assert.True(engine.ExecuteAction(new CastSpellAction(0, optId)).IsSuccess);
            PassRound(engine); // trigger Charge
            PassRound(engine); // Opt -> Scry 1
            if (state.PendingCardChoices.Count > 0)
            {
                var scry = state.PendingCardChoices[0];
                Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(scry.PlayerId, scry.ChoiceId, [])).IsSuccess);
            }
        }

        var amuletCard = state.GetCard(amuletId);
        Assert.True(amuletCard.IsTransformed);
        Assert.True(CardFaceHelper.IsLand(amuletCard));
        Assert.True(engine.ExecuteAction(new TapPermanentForManaAction(0, amuletId, ManaColor.Red)).IsSuccess);
        Assert.Equal(1, state.Players[0].ManaPool.Red);

        // Con Primal Wellspring (Land) y Nissa, Sage Animist (Planeswalker), Terminate no puede hacer objetivo a Nissa ni Disenchant a Primal Wellspring
        var disenchant = SimpleDef("de", "Disenchant", "{1}{W}", ["Instant"], null, null);
        var disenchantId = state.CreateCardInstance(disenchant, 0, Zone.Hand).InstanceId;
        var termId = SimpleDef("tm", "Terminate", "{B}{R}", ["Instant"], null, null);
        var terminateId = state.CreateCardInstance(termId, 0, Zone.Hand).InstanceId;
        state.Players[0].ManaPool.Add(ManaColor.White, 2);
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        state.Players[0].ManaPool.Add(ManaColor.Red, 1);
        Assert.False(engine.CanExecuteAction(new CastSpellAction(0, disenchantId, [amuletId])));
        Assert.False(engine.CanExecuteAction(new CastSpellAction(0, terminateId, [nissaId])));
    }

    private static GameState CreateBaseState()
    {
        var players = Enumerable.Range(0, 4).Select(i => new PlayerState(i, $"J{i + 1}")).ToList();
        var state = new GameState(players);
        var filler = new CardDefinition { OracleId = "f", ScryfallId = "f", Name = "Island", TypeLine = "Basic Land — Island", Types = ["Land"], Supertypes = ["Basic"], Subtypes = ["Island"] };
        foreach (var p in players) for (var i = 0; i < 16; i++) state.CreateCardInstance(filler, p.PlayerId, Zone.Library);
        return state;
    }

    private static void AdvanceToMain1(GameEngine engine) { PassRound(engine); PassRound(engine); }

    private static void PassRound(GameEngine engine)
    {
        for (var i = 0; i < 4; i++)
        {
            var holderId = engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId;
            var res = engine.ExecuteAction(new PassPriorityAction(holderId));
            Assert.True(res.IsSuccess, res.ErrorReason);
        }
    }

    private static CardDefinition SimpleDef(string id, string name, string mana, string[] types, string? p, string? t) => new()
    {
        OracleId = id, ScryfallId = id, Name = name, ManaCost = mana, ManaValue = 1,
        TypeLine = string.Join(" ", types), Types = types, BasePower = p, BaseToughness = t
    };
}
