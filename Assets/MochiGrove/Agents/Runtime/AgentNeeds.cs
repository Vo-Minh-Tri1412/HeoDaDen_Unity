using System;
using Unity.Profiling;

namespace MochiGrove.Agents.Runtime
{
    [Serializable]
    public struct AgentNeeds
    {
        private static readonly ProfilerMarker NeedsMarker = new("MochiGrove.Agents.Needs");

        public float hunger, thirst, fatigue, fear;

        internal bool IsFinite => float.IsFinite(hunger) && float.IsFinite(thirst) &&
            float.IsFinite(fatigue) && float.IsFinite(fear);

        // Needs are normalized demands. Signed rates accommodate relief, such as fatigue recovery while resting.
        public void Integrate(AgentNeeds ratesPerSecond, double seconds)
        {
            using var _ = NeedsMarker.Auto();
            if (!double.IsFinite(seconds) || seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            if (!ratesPerSecond.IsFinite || !IsFinite) throw new InvalidOperationException("Needs and rates must be finite.");

            hunger = (float)Math.Clamp(hunger + ratesPerSecond.hunger * seconds, 0, 1);
            thirst = (float)Math.Clamp(thirst + ratesPerSecond.thirst * seconds, 0, 1);
            fatigue = (float)Math.Clamp(fatigue + ratesPerSecond.fatigue * seconds, 0, 1);
            fear = (float)Math.Clamp(fear + ratesPerSecond.fear * seconds, 0, 1);
        }

        public void Integrate(AgentArchetype archetype, bool resting, double seconds)
        {
            if (!archetype) throw new ArgumentNullException(nameof(archetype));
            var rates = archetype.NeedsPerSecond;
            if (resting) rates.fatigue = -archetype.RestRecoveryPerSecond;
            Integrate(rates, seconds);
        }
    }
}
