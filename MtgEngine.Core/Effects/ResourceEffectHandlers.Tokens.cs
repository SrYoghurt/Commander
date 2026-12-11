using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

public static partial class ResourceEffectHandlers
{
    private static readonly HashSet<string> AcademyManufactorTokenTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "Clue", "Food", "Treasure"
    };

    public static void CreateToken(
        GameState state,
        int controllerId,
        string name,
        int power,
        int toughness,
        List<GameEvent> events,
        string typeLine = "Creature Token",
        string[]? keywords = null,
        string[]? supertypes = null,
        bool applyReplacement = true,
        bool entersTapped = false,
        string[]? colorIdentity = null,
        string[]? colors = null)
    {
        CreateTokens(state, controllerId, 1, name, power, toughness, events, typeLine, keywords, supertypes,
            applyReplacement, entersTapped, colorIdentity, colors);
    }

    public static void CreateTokens(
        GameState state,
        int controllerId,
        int count,
        string name,
        int power,
        int toughness,
        List<GameEvent> events,
        string typeLine = "Creature Token",
        string[]? keywords = null,
        string[]? supertypes = null,
        bool applyReplacement = true,
        bool entersTapped = false,
        string[]? colorIdentity = null,
        string[]? colors = null)
    {
        if (count <= 0) return;
        if (applyReplacement) count += TokenReplacementRegistry.GetAdditionalTokenCount(state, controllerId, name);
        var multiplier = applyReplacement ? TokenReplacementRegistry.GetTokenMultiplier(state, controllerId) : 1;
        var bonusTreasures = applyReplacement ? TokenReplacementRegistry.GetBonusTreasuresForFood(state, controllerId, name, count) : 0;
        count *= multiplier;
        bonusTreasures *= multiplier;

        var addsFood = applyReplacement && ControlsCard(state, controllerId, "Peregrin Took");
        var manufactors = applyReplacement ? CountAcademyManufactors(state, controllerId) : 0;
        var academySetsPerToken = manufactors == 0 ? 0 : Math.Min(27, (int)Math.Pow(3, manufactors - 1));
        var createdTokenCount = 0;

        if (academySetsPerToken > 0 && AcademyManufactorTokenTypes.Contains(name))
        {
            var tokenEvents = count + (addsFood ? 1 : 0);
            for (var set = 0; set < tokenEvents * academySetsPerToken; set++)
            {
                CreateTokenInstance(state, controllerId, "Clue", 0, 0, events, "Artifact Token — Clue");
                CreateTokenInstance(state, controllerId, "Food", 0, 0, events, "Artifact Token — Food");
                CreateTokenInstance(state, controllerId, "Treasure", 0, 0, events, "Artifact Token — Treasure");
            }
            createdTokenCount = tokenEvents * academySetsPerToken * 3;
        }
        else
        {
            for (var i = 0; i < count; i++)
                CreateTokenInstance(state, controllerId, name, power, toughness, events, typeLine, keywords, supertypes,
                    entersTapped, colorIdentity, colors);
            createdTokenCount = count;

            if (addsFood)
            {
                if (academySetsPerToken > 0)
                {
                    for (var set = 0; set < academySetsPerToken; set++)
                    {
                        CreateTokenInstance(state, controllerId, "Clue", 0, 0, events, "Artifact Token — Clue");
                        CreateTokenInstance(state, controllerId, "Food", 0, 0, events, "Artifact Token — Food");
                        CreateTokenInstance(state, controllerId, "Treasure", 0, 0, events, "Artifact Token — Treasure");
                    }
                    createdTokenCount += academySetsPerToken * 3;
                }
                else
                {
                    CreateTokenInstance(state, controllerId, "Food", 0, 0, events, "Artifact Token — Food", entersTapped: entersTapped);
                    createdTokenCount++;
                }
            }
        }

        if (bonusTreasures > 0)
        {
            for (var t = 0; t < bonusTreasures; t++)
                CreateTokenInstance(state, controllerId, "Treasure", 0, 0, events, "Artifact Token — Treasure");
            createdTokenCount += bonusTreasures;
        }

        if (applyReplacement) AddChatterfangSquirrels(state, controllerId, createdTokenCount, events);
    }

    public static void CreateTokenCopies(GameState state, int controllerId, CardInstance template, int count, List<GameEvent> events)
    {
        if (count <= 0) return;
        count += TokenReplacementRegistry.GetAdditionalTokenCount(state, controllerId, CardFaceHelper.GetName(template));
        count *= TokenReplacementRegistry.GetTokenMultiplier(state, controllerId);
        var addsFood = ControlsCard(state, controllerId, "Peregrin Took");
        var manufactors = CountAcademyManufactors(state, controllerId);
        var academySetsPerToken = manufactors == 0 ? 0 : Math.Min(27, (int)Math.Pow(3, manufactors - 1));
        var isAcademyToken = AcademyManufactorTokenTypes.Contains(CardFaceHelper.GetName(template))
            || template.Definition.Subtypes.Any(AcademyManufactorTokenTypes.Contains);
        var createdTokenCount = 0;

        if (academySetsPerToken > 0 && isAcademyToken)
        {
            var tokenEvents = count + (addsFood ? 1 : 0);
            CreateAcademyTokenSets(state, controllerId, academySetsPerToken * tokenEvents, events);
            createdTokenCount = academySetsPerToken * tokenEvents * 3;
        }
        else
        {
            for (var i = 0; i < count; i++) CreateTokenCopyInstance(state, controllerId, template, events);
            createdTokenCount = count;
            if (addsFood)
            {
                if (academySetsPerToken > 0)
                {
                    CreateAcademyTokenSets(state, controllerId, academySetsPerToken, events);
                    createdTokenCount += academySetsPerToken * 3;
                }
                else
                {
                    CreateTokenInstance(state, controllerId, "Food", 0, 0, events, "Artifact Token — Food");
                    createdTokenCount++;
                }
            }
        }

        AddChatterfangSquirrels(state, controllerId, createdTokenCount, events);
    }

    private static void CreateAcademyTokenSets(GameState state, int controllerId, int setCount, List<GameEvent> events)
    {
        for (var set = 0; set < setCount; set++)
        {
            CreateTokenInstance(state, controllerId, "Clue", 0, 0, events, "Artifact Token — Clue");
            CreateTokenInstance(state, controllerId, "Food", 0, 0, events, "Artifact Token — Food");
            CreateTokenInstance(state, controllerId, "Treasure", 0, 0, events, "Artifact Token — Treasure");
        }
    }

    private static void CreateTokenCopyInstance(GameState state, int controllerId, CardInstance template, List<GameEvent> events)
    {
        var token = state.CreateCardInstance(template.Definition, controllerId, Zone.Battlefield, isToken: true);
        token.CopiedDefinition = template.Definition;
        token.IsTapped = PermanentLifecycleHelper.ShouldEnterTappedByStaticRules(state, token);
        token.HasSummoningSickness = CardTypeHelper.IsCreature(token.Definition)
            && !CardCharacteristicEvaluator.HasKeyword(state, token, "Haste");
        events.Add(new PermanentEnteredBattlefieldEvent(token.InstanceId, CardFaceHelper.GetName(token), controllerId, token.IsTapped));
    }

    private static void CreateTokenInstance(
        GameState state,
        int controllerId,
        string name,
        int power,
        int toughness,
        List<GameEvent> events,
        string typeLine,
        string[]? keywords = null,
        string[]? supertypes = null,
        bool entersTapped = false,
        string[]? colorIdentity = null,
        string[]? colors = null)
    {
        var isCreature = typeLine.Contains("Creature", StringComparison.OrdinalIgnoreCase);
        var isArtifact = typeLine.Contains("Artifact", StringComparison.OrdinalIgnoreCase);
        var tokenDef = new CardDefinition
        {
            OracleId = $"token:{name.ToLowerInvariant()}",
            ScryfallId = string.Empty,
            Name = name,
            TypeLine = typeLine,
            Types = isCreature && isArtifact ? ["Artifact", "Creature"] : isCreature ? ["Creature"] : ["Artifact"],
            Subtypes = [name],
            Supertypes = supertypes ?? [],
            Colors = colors ?? colorIdentity ?? [],
            ColorIdentity = colorIdentity ?? [],
            Keywords = keywords ?? [],
            BasePower = isCreature ? power.ToString() : null,
            BaseToughness = isCreature ? toughness.ToString() : null,
            ImagePath = CardNameNormalizer.GetTokenImagePath(name)
        };

        var token = state.CreateCardInstance(tokenDef, controllerId, Zone.Battlefield, isToken: true);
        token.IsTapped = entersTapped || PermanentLifecycleHelper.ShouldEnterTappedByStaticRules(state, token);
        token.HasSummoningSickness = isCreature && !CardCharacteristicEvaluator.HasKeyword(token, "Haste");
        events.Add(new PermanentEnteredBattlefieldEvent(token.InstanceId, token.Definition.Name, token.ControllerId, token.IsTapped));
    }

    private static void AddChatterfangSquirrels(GameState state, int controllerId, int count, List<GameEvent> events)
    {
        if (count <= 0 || !ControlsCard(state, controllerId, "Chatterfang, Squirrel General")) return;
        for (var i = 0; i < count; i++)
            CreateToken(state, controllerId, "Squirrel", 1, 1, events, "Creature Token — Squirrel",
                applyReplacement: false, colors: ["G"]);
    }

    private static int CountAcademyManufactors(GameState state, int controllerId) =>
        state.Battlefield.Count(id =>
        {
            var permanent = state.GetCard(id);
            return permanent.ControllerId == controllerId
                && CardFaceHelper.GetName(permanent).Equals("Academy Manufactor", StringComparison.OrdinalIgnoreCase);
        });
}