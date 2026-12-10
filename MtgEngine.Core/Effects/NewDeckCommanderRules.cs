namespace MtgEngine.Core.Effects;

internal static class NewDeckCommanderRules
{
    public static void RegisterTriggers(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        NewDeckCommanderTriggerRules.Register(map);
        NecromancyTriggerRules.Register(map);
        AminatouDeckTriggerRules.Register(map);
        NewDeckSpellCastTriggerRules.Register(map);
        ProsperCommanderTriggerRules.Register(map);
        ProsperCreatureTriggerRules.Register(map);
        GlimpseDelayedTriggerRules.Register(map);
        GalvanicRelayTriggerRules.Register(map);
        AetherfluxReservoirRules.RegisterTriggers(map);
        YgraFoodTriggerRules.Register(map);
    }
}