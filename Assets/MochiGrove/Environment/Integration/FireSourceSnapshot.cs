using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    public readonly struct FireSourceSnapshot
    {
        public long Id { get; }
        public Vector3 Position { get; }
        public float Intensity { get; }
        public float Fuel { get; }
        public bool ScorchesSurface { get; }

        internal FireSourceSnapshot(LocalHeatSource source)
        {
            Id = source.FireId;
            Position = source.To;
            Intensity = source.Profile.FireIntensity;
            Fuel = source.FireFuel;
            ScorchesSurface = source.Profile.ScorchesSurface;
        }
    }
}
