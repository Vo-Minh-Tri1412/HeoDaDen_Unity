using System;

namespace MochiGrove.Audio.Runtime
{
    public sealed class AmbienceDefinition
    {
        public string BiomeId { get; }
        public string WeatherId { get; }
        public float StartHour { get; }
        public float EndHour { get; }
        public int Priority { get; }
        public string ProfileId { get; }
        public AcousticCurve WeatherGain { get; }

        /// <summary>Null biome/weather are wildcards. Equal start and end cover the full day.</summary>
        public AmbienceDefinition(string biomeId, string weatherId, float startHour, float endHour,
            int priority, string profileId, AcousticCurve weatherGain)
        {
            if (!AcousticValue.OptionalId(biomeId) || !AcousticValue.OptionalId(weatherId) ||
                !AcousticValue.NonNegative(startHour) || startHour >= 24 ||
                !AcousticValue.NonNegative(endHour) || endHour >= 24 || !AcousticValue.Id(profileId) ||
                weatherGain == null || weatherGain.MaxGain > 1)
                throw new ArgumentException("Invalid ambience definition.");

            (BiomeId, WeatherId, StartHour, EndHour, Priority, ProfileId, WeatherGain) =
                (biomeId, weatherId, startHour, endHour, priority, profileId, weatherGain);
        }

        internal int Specificity =>
            (BiomeId != null ? 1 : 0) + (WeatherId != null ? 1 : 0) + (StartHour != EndHour ? 1 : 0);

        private bool Contains(float hour)
        {
            if (StartHour == EndHour) return true;
            if (StartHour < EndHour) return hour >= StartHour && hour < EndHour;
            return hour >= StartHour || hour < EndHour;
        }

        internal bool Matches(string biome, string weather, float hour) =>
            AcousticValue.Match(BiomeId, biome) && AcousticValue.Match(WeatherId, weather) && Contains(hour);

        internal bool Overlaps(AmbienceDefinition other) =>
            AcousticValue.Overlap(BiomeId, other.BiomeId) && AcousticValue.Overlap(WeatherId, other.WeatherId) &&
            (Contains(other.StartHour) || other.Contains(StartHour));
    }
}
