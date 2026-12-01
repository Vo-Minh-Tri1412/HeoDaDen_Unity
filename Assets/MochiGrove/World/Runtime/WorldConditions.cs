using System;
using UnityEngine;

namespace MochiGrove.World.Runtime
{
    // Sample the world's calendar using the owning session's simulation time.
    [Serializable]
    public sealed class WorldConditions
    {
        [SerializeField, Min(60)] private float daySeconds = 960;
        [SerializeField, Range(0, 23)] private float startHour = 8;
        [SerializeField, Min(1)] private float clearSeconds = 240;
        [SerializeField, Min(1)] private float fogSeconds = 110;
        [SerializeField, Range(.1f, 1)] private float fogVisibility = .58f;
        [SerializeField, Range(.1f, 1)] private float nightVisibility = .7f;

        public float Hour { get; private set; }
        public float Fog { get; private set; }
        public float Daylight { get; private set; }
        public float Visibility => Mathf.Lerp(nightVisibility, 1, Daylight) * Mathf.Lerp(1, fogVisibility, Fog);

        public void Sample(double simulationSeconds)
        {
            if (!double.IsFinite(simulationSeconds) || simulationSeconds < 0 || !(daySeconds >= 60) ||
                !(clearSeconds >= 1) || !(fogSeconds >= 1))
                throw new ArgumentException("World conditions require a valid calendar and simulation time.");
            Hour = (float)((startHour + simulationSeconds / daySeconds * 24) % 24);
            Daylight = Mathf.Clamp01(Mathf.Min((Hour - 5) * .5f, (20 - Hour) * .5f));
            double sinceFog = simulationSeconds % (clearSeconds + fogSeconds) - clearSeconds;
            Fog = Mathf.Clamp01((float)Math.Min(sinceFog, fogSeconds - sinceFog) / Math.Min(8, fogSeconds * .5f));
        }
    }
}
