using System;

namespace MochiGrove.Gameplay.Runtime.Food
{
    public sealed class FoodDefinition
    {
        public string Id { get; }
        public string ItemId { get; }
        public FoodRate FreshnessLoss { get; }
        public FoodRate CookRate { get; }
        public FoodRate BurnRate { get; }
        public FoodRate ScentByTemperature { get; }
        public FoodTraceSpec Smoke { get; }
        public FoodTraceSpec BurntSmoke { get; }
        private readonly FoodTraceSpec[] scents;

        public FoodDefinition(string id, string itemId, FoodRate freshnessLoss, FoodRate cookRate, FoodRate burnRate,
            FoodRate scentByTemperature, FoodTraceSpec rawScent, FoodTraceSpec cookedScent,
            FoodTraceSpec burntScent, FoodTraceSpec spoiledScent, FoodTraceSpec smoke, FoodTraceSpec burntSmoke)
        {
            Id = FoodMath.Id(id, nameof(id));
            ItemId = FoodMath.Id(itemId, nameof(itemId));
            FreshnessLoss = freshnessLoss ?? throw new ArgumentNullException(nameof(freshnessLoss));
            CookRate = cookRate ?? throw new ArgumentNullException(nameof(cookRate));
            BurnRate = burnRate ?? throw new ArgumentNullException(nameof(burnRate));
            ScentByTemperature = scentByTemperature ?? throw new ArgumentNullException(nameof(scentByTemperature));
            scents = new[] { rawScent, cookedScent, burntScent, spoiledScent };
            (Smoke, BurntSmoke) = (smoke, burntSmoke);
        }

        internal FoodTraceSpec Scent(FoodStage stage) => scents[(int)stage];
    }
}
