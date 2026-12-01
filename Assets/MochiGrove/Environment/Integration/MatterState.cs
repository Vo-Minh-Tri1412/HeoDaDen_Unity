namespace MochiGrove.Environment.Integration
{
    /// <summary>Physical state driven solely by simulation temperature, wetness, and material thresholds.</summary>
    public enum MatterState
    {
        Normal = 0,
        Wet = 1,
        Frozen = 2,
        Burning = 3,
        Charred = 4,
        Melted = 5
    }
}
