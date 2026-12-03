namespace MochiGrove.Agents.Runtime
{
    /// <summary>The geometry sampler supplies a body sample in the observer's eye frame for Perception.</summary>
    public readonly struct SightPoint
    {
        public readonly float Weight, RangeM, YawDeg, PitchDeg, Transmission01, Light01;
        public readonly bool Ready;
        public SightPoint(float weight, float rangeM, float yawDeg, float pitchDeg,
            float transmission01, float light01, bool ready)
        {
            (Weight, RangeM, YawDeg, PitchDeg) = (weight, rangeM, yawDeg, pitchDeg);
            (Transmission01, Light01, Ready) = (transmission01, light01, ready);
        }
    }
}
