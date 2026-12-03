namespace MochiGrove.Agents.Runtime.Footing
{
    public readonly struct FootingSample
    {
        public readonly float WaterDepth, SlopeDegrees, LoadFraction, CapacityKg;

        public FootingSample(float waterDepth, float slopeDegrees, float loadFraction, float capacityKg) =>
            (WaterDepth, SlopeDegrees, LoadFraction, CapacityKg) = (waterDepth, slopeDegrees, loadFraction, capacityKg);
    }
}
