using MtgEngine.Core.Cards;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Testing;

/// <summary>
/// Catálogo de escenarios deterministas (Rigs) con manos y mesas fijas para reproducir reglas
/// complejas tanto en tests automatizados como directamente desde el Lobby de Godot.
/// </summary>
public static class DebugRigCatalog
{
    public const string Combat4P = "combat-4p";
    public const string StackResponse = "stack-response";
    public const string XAndCostReduction = "x-and-cost-reduction";
    public const string TutorShockland = "tutor-shockland";
    public const string Sandbox = "sandbox";

    public static IReadOnlyList<DebugRigDefinition> All { get; } =
    [
        new(Sandbox, "Rig: Sandbox de Cartas (Dummy Auto-Pass)", "Maná/tierras listas, rival en Auto-Pass y herramientas para spawnear cartas en cualquier zona.", 2),
        new(Combat4P, "Rig: Combate 4P + Cmdr 21", "Korvold con 18 de daño de comandante previo, Swiftfoot Boots y 3 rivales.", 4),
        new(StackResponse, "Rig: Pila y Respuestas", "Instants, Counterspell, Pyroblast y Rakdos Charm listos para responder en pila.", 4),
        new(XAndCostReduction, "Rig: Hechizos X + Reducción", "Baral, Jet Medallion, Exsanguinate, Blasphemous Act y auto-tap reducido.", 2),
        new(TutorShockland, "Rig: Tutor + Fetch + Shockland", "Bloodstained Mire, Blood Crypt, Demonic Tutor y biblioteca preparada.", 2)
    ];

    public static DebugRigDefinition? FindById(string rigId) =>
        All.FirstOrDefault(r => r.Id.Equals(rigId, StringComparison.OrdinalIgnoreCase));

    public static GameState CreateState(
        string rigId,
        IReadOnlyList<string> playerNames,
        CardCatalog? catalog = null)
    {
        var def = FindById(rigId) ?? throw new ArgumentException($"Rig desconocido: '{rigId}'.", nameof(rigId));
        var players = Enumerable.Range(0, def.PlayerCount)
            .Select(i => new PlayerState(i, i < playerNames.Count && !string.IsNullOrWhiteSpace(playerNames[i])
                ? playerNames[i]
                : i == 0 ? "Jugador 1" : def.Id == Sandbox ? "Dummy (Auto-Pass)" : $"Bot {i + 1}"))
            .ToList();

        var state = new GameState(players);
        FillBaseLibraries(state, catalog);

        switch (def.Id)
        {
            case Sandbox: BuildSandbox(state, catalog); break;
            case Combat4P: BuildCombat4P(state, catalog); break;
            case StackResponse: BuildStackResponse(state, catalog); break;
            case XAndCostReduction: BuildXAndCostReduction(state, catalog); break;
            case TutorShockland: BuildTutorShockland(state, catalog); break;
        }

        state.CurrentPhase = TurnPhase.PrecombatMain;
        state.CurrentStep = TurnStep.Main1;
        state.ActivePlayerIndex = 0;
        state.PriorityPlayerIndex = 0;
        return state;
    }

    private static void BuildSandbox(GameState state, CardCatalog? catalog)
    {
        AddLands(state, catalog, 0, ["Plains", "Plains", "Island", "Island", "Swamp", "Swamp", "Mountain", "Mountain", "Forest", "Forest"]);
        AddCard(state, catalog, "Sol Ring", 0, Zone.Hand);
        AddCard(state, catalog, "Lightning Bolt", 0, Zone.Hand);
        AddCard(state, catalog, "Demonic Tutor", 0, Zone.Hand);

        var dummy = state.Players[1];
        dummy.AutoPassTurn = true;
        AddLands(state, catalog, 1, ["Forest", "Forest", "Island", "Swamp"]);
        var bear = AddCard(state, catalog, "Grizzly Bears", 1, Zone.Battlefield);
        bear.HasSummoningSickness = false;
        AddCard(state, catalog, "Sol Ring", 1, Zone.Battlefield);
        AddCard(state, catalog, "Grizzly Bears", 1, Zone.Graveyard);
    }

    private static void BuildCombat4P(GameState state, CardCatalog? catalog)
    {
        var korvold = AddCard(state, catalog, "Korvold, Fae-Cursed King", 0, Zone.Battlefield, isCommander: true);
        korvold.HasSummoningSickness = false;
        state.Players[0].CommanderIds.Add(korvold.InstanceId);
        state.Players[1].CommanderDamageReceived[korvold.InstanceId] = 18;

        AddCard(state, catalog, "Swiftfoot Boots", 0, Zone.Battlefield);
        AddLands(state, catalog, 0, ["Swamp", "Swamp", "Mountain", "Mountain", "Forest", "Forest"]);
        AddCard(state, catalog, "Lightning Bolt", 0, Zone.Hand);
        AddCard(state, catalog, "Sol Ring", 0, Zone.Hand);

        for (var seat = 1; seat < state.Players.Count; seat++)
        {
            var bear = AddCard(state, catalog, "Grizzly Bears", seat, Zone.Battlefield);
            bear.HasSummoningSickness = false;
            AddLands(state, catalog, seat, ["Forest", "Forest", "Mountain"]);
        }
    }

    private static void BuildStackResponse(GameState state, CardCatalog? catalog)
    {
        AddLands(state, catalog, 0, ["Island", "Island", "Island", "Mountain", "Mountain", "Swamp", "Swamp"]);
        AddCard(state, catalog, "Lightning Bolt", 0, Zone.Hand);
        AddCard(state, catalog, "Counterspell", 0, Zone.Hand);
        AddCard(state, catalog, "Pyroblast", 0, Zone.Hand);
        AddCard(state, catalog, "Rakdos Charm", 0, Zone.Hand);

        AddLands(state, catalog, 1, ["Island", "Island", "Swamp"]);
        var talrand = AddCard(state, catalog, "Talrand, Sky Summoner", 1, Zone.Battlefield);
        talrand.HasSummoningSickness = false;
        AddCard(state, catalog, "Sol Ring", 1, Zone.Battlefield);
        AddCard(state, catalog, "Counterspell", 1, Zone.Hand);
        AddCard(state, catalog, "Grizzly Bears", 1, Zone.Graveyard);
    }

    private static void BuildXAndCostReduction(GameState state, CardCatalog? catalog)
    {
        AddLands(state, catalog, 0, ["Swamp", "Swamp", "Swamp", "Swamp", "Island", "Island", "Mountain", "Mountain"]);
        var baral = AddCard(state, catalog, "Baral, Chief of Compliance", 0, Zone.Battlefield);
        baral.HasSummoningSickness = false;
        AddCard(state, catalog, "Jet Medallion", 0, Zone.Battlefield);
        AddCard(state, catalog, "Exsanguinate", 0, Zone.Hand);
        AddCard(state, catalog, "Blasphemous Act", 0, Zone.Hand);
        AddCard(state, catalog, "Rakdos Charm", 0, Zone.Hand);

        AddLands(state, catalog, 1, ["Forest", "Forest", "Forest"]);
        for (var i = 0; i < 3; i++)
        {
            var bear = AddCard(state, catalog, "Grizzly Bears", 1, Zone.Battlefield);
            bear.HasSummoningSickness = false;
        }
    }

    private static void BuildTutorShockland(GameState state, CardCatalog? catalog)
    {
        AddLands(state, catalog, 0, ["Bloodstained Mire", "Swamp", "Swamp", "Swamp", "Mountain", "Mountain"]);
        AddCard(state, catalog, "Demonic Tutor", 0, Zone.Hand);
        AddCard(state, catalog, "Blood Crypt", 0, Zone.Hand);
        AddCard(state, catalog, "Cultivate", 0, Zone.Hand);

        AddCard(state, catalog, "Blood Crypt", 0, Zone.Library);
        AddCard(state, catalog, "Sol Ring", 0, Zone.Library);
        AddCard(state, catalog, "Dark Ritual", 0, Zone.Library);
        AddCard(state, catalog, "Lightning Bolt", 0, Zone.Library);
        AddLands(state, catalog, 1, ["Island", "Island", "Forest"]);
    }

    private static void FillBaseLibraries(GameState state, CardCatalog? catalog)
    {
        string[] basics = ["Swamp", "Mountain", "Forest", "Island", "Plains"];
        foreach (var player in state.Players)
        {
            for (var i = 0; i < 15; i++)
            {
                AddCard(state, catalog, basics[i % basics.Length], player.PlayerId, Zone.Library);
            }
        }
    }

    private static void AddLands(GameState state, CardCatalog? catalog, int ownerId, IReadOnlyList<string> landNames)
    {
        foreach (var name in landNames)
        {
            AddCard(state, catalog, name, ownerId, Zone.Battlefield);
        }
    }

    private static CardInstance AddCard(
        GameState state,
        CardCatalog? catalog,
        string cardName,
        int ownerId,
        Zone zone,
        bool isCommander = false)
    {
        var def = catalog is not null && catalog.TryGetByName(cardName, out var found)
            ? found
            : BuildFallbackDefinition(cardName);
        return state.CreateCardInstance(def, ownerId, zone, isCommander);
    }

    private static CardDefinition BuildFallbackDefinition(string name) => name switch
    {
        "Korvold, Fae-Cursed King" => Def(name, "{2}{B}{R}{G}", ["Legendary"], ["Creature"], ["Dragon", "Noble"], "Flying", "4", "4", ["Flying"]),
        "Swiftfoot Boots" => Def(name, "{2}", [], ["Artifact"], ["Equipment"], "Equipped creature has hexproof and haste.\nEquip {1}"),
        "Lightning Bolt" => Def(name, "{R}", [], ["Instant"], [], "Lightning Bolt deals 3 damage to any target."),
        "Sol Ring" => Def(name, "{1}", [], ["Artifact"], [], "{T}: Add {C}{C}."),
        "Grizzly Bears" => Def(name, "{1}{G}", [], ["Creature"], ["Bear"], "", "2", "2"),
        "Counterspell" => Def(name, "{U}{U}", [], ["Instant"], [], "Counter target spell.", colorIdentity: ["U"]),
        "Pyroblast" => Def(name, "{R}", [], ["Instant"], [], "Choose one — Counter target spell if it's blue; or destroy target permanent if it's blue."),
        "Rakdos Charm" => Def(name, "{B}{R}", [], ["Instant"], [], "Choose one — Exile target player's graveyard; or destroy target artifact; or each creature deals 1 damage to its controller."),
        "Talrand, Sky Summoner" => Def(name, "{2}{U}{U}", ["Legendary"], ["Creature"], ["Merfolk", "Wizard"], "", "2", "2", colorIdentity: ["U"]),
        "Baral, Chief of Compliance" => Def(name, "{1}{U}", ["Legendary"], ["Creature"], ["Human", "Wizard"], "Instant and sorcery spells you cast cost {1} less to cast.", "1", "3"),
        "Jet Medallion" => Def(name, "{2}", [], ["Artifact"], [], "Black spells you cast cost {1} less to cast."),
        "Exsanguinate" => Def(name, "{X}{B}{B}", [], ["Sorcery"], [], "Each opponent loses X life. You gain life equal to the life lost this way."),
        "Blasphemous Act" => Def(name, "{8}{R}", [], ["Sorcery"], [], "This spell costs {1} less to cast for each creature on the battlefield. Blasphemous Act deals 13 damage to each creature."),
        "Bloodstained Mire" => Def(name, "", [], ["Land"], [], "{T}, Pay 1 life, Sacrifice Bloodstained Mire: Search your library for a Swamp or Mountain card, put it onto the battlefield, then shuffle."),
        "Blood Crypt" => Def(name, "", [], ["Land"], ["Swamp", "Mountain"], "As Blood Crypt enters the battlefield, you may pay 2 life. If you don't, it enters the battlefield tapped."),
        "Demonic Tutor" => Def(name, "{1}{B}", [], ["Sorcery"], [], "Search your library for a card, put that card into your hand, then shuffle."),
        "Cultivate" => Def(name, "{2}{G}", [], ["Sorcery"], [], "Search your library for up to two basic land cards, reveal those cards, put one onto the battlefield tapped and the other into your hand, then shuffle."),
        "Dark Ritual" => Def(name, "{B}", [], ["Instant"], [], "Add {B}{B}{B}."),
        "Swamp" or "Mountain" or "Forest" or "Island" or "Plains" => Def(name, "", ["Basic"], ["Land"], [name], ""),
        _ => Def(name, "{1}", [], ["Artifact"], [], "")
    };

    private static CardDefinition Def(
        string name,
        string manaCost,
        string[] supertypes,
        string[] types,
        string[] subtypes,
        string oracleText,
        string? power = null,
        string? toughness = null,
        string[]? keywords = null,
        string[]? colorIdentity = null) => new()
    {
        OracleId = $"rig-{CardNameNormalizer.Fold(name)}",
        ScryfallId = $"rig-{CardNameNormalizer.Fold(name)}",
        Name = name,
        ManaCost = manaCost,
        TypeLine = string.Join(" ", supertypes.Concat(types)) + (subtypes.Length > 0 ? $" — {string.Join(" ", subtypes)}" : string.Empty),
        Supertypes = supertypes,
        Types = types,
        Subtypes = subtypes,
        OracleText = oracleText,
        BasePower = power,
        BaseToughness = toughness,
        Keywords = keywords ?? [],
        ColorIdentity = colorIdentity ?? []
    };
}
