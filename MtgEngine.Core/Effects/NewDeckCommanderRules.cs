namespace MtgEngine.Core.Effects;

internal static class NewDeckCommanderRules
{
    public static void RegisterTriggers(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        NewDeckCommanderTriggerRules.Register(map);
        NewDeckSpellCastTriggerRules.Register(map);
        YgraFoodTriggerRules.Register(map);
    }
}