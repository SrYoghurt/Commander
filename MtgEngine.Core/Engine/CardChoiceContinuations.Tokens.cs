using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

public static partial class CardChoiceContinuations
{
    private static void CreateCatWarriors(GameState state, int controllerId, int count, List<GameEvent> events)
    {
        for (var i = 0; i < count; i++)
        {
            var token = state.CreateCardInstance(new CardDefinition
            {
                OracleId = "token:cat warrior", ScryfallId = string.Empty, Name = "Cat Warrior",
                TypeLine = "Creature Token — Cat Warrior", Types = ["Creature"], Subtypes = ["Cat", "Warrior"],
                Keywords = ["Forestwalk"], BasePower = "2", BaseToughness = "2", Colors = ["G"],
                ImagePath = "images/tokens/cat_warrior.jpg"
            }, controllerId, Zone.Battlefield, isToken: true);
            token.HasSummoningSickness = true;
            events.Add(new PermanentEnteredBattlefieldEvent(token.InstanceId, token.Definition.Name, token.ControllerId, false));
        }
    }
}