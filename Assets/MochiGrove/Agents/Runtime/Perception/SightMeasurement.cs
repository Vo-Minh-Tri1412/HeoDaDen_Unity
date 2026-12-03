namespace MochiGrove.Agents.Runtime
{
    public readonly struct SightMeasurement
    {
        public SightStatus Status { get; }
        public float Quality { get; }
        public float PrimaryQuality { get; }

        internal SightMeasurement(SightStatus status, float quality = 0, float primaryQuality = 0) =>
            (Status, Quality, PrimaryQuality) = (status, quality, primaryQuality);
    }
}
