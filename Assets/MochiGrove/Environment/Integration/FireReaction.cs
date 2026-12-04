using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    public readonly struct FireReaction
    {
        public Vector3 Position { get; }
        public float Intensity { get; }
        public bool SnowMelt { get; }

        internal FireReaction(Vector3 position, float intensity, bool snowMelt)
        {
            Position = position;
            Intensity = intensity;
            SnowMelt = snowMelt;
        }
    }
}
