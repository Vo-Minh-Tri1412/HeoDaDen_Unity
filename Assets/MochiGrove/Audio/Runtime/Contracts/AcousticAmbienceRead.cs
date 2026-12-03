using MochiGrove.Agents.Runtime;

namespace MochiGrove.Audio.Runtime.Contracts
{
    public readonly struct AcousticAmbienceRead
    {
        public readonly string AnchorInstanceId, PrimaryBiomeId, SecondaryBiomeId, WeatherId;
        public readonly AgentWorldPoint Point;
        public readonly float SecondaryWeight01, WorldHour, WeatherIntensity01;
        public readonly long Tick;

        public AcousticAmbienceRead(string anchorInstanceId, string primaryBiomeId, string secondaryBiomeId,
            string weatherId, AgentWorldPoint point, float secondaryWeight01, float worldHour,
            float weatherIntensity01, long tick) =>
            (AnchorInstanceId, PrimaryBiomeId, SecondaryBiomeId, WeatherId, Point, SecondaryWeight01, WorldHour,
                WeatherIntensity01, Tick) =
            (anchorInstanceId, primaryBiomeId, secondaryBiomeId, weatherId, point, secondaryWeight01, worldHour,
                weatherIntensity01, tick);
    }
}
