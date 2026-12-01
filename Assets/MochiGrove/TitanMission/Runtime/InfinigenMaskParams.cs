namespace MochiGrove.TitanMission.Runtime
{
    /// <summary>Ported parameters of Infinigen's density.placement_mask (BSD 3-Clause).</summary>
    public readonly struct InfinigenMaskParams
    {
        public float Scale { get; }
        public float SelectThresh { get; }
        public float NormalThresh { get; }
        public float NormalThreshHigh { get; }
        public int SeedOffset { get; }
        public bool TaperScale { get; }
        public bool TaperDensity { get; }

        public InfinigenMaskParams(
            float scale = 0.05f,
            float selectThresh = 0.55f,
            float normalThresh = 0.5f,
            float normalThreshHigh = 2.0f,
            int seedOffset = 0,
            bool taperScale = false,
            bool taperDensity = false)
        {
            Scale = scale;
            SelectThresh = selectThresh;
            NormalThresh = normalThresh;
            NormalThreshHigh = normalThreshHigh;
            SeedOffset = seedOffset;
            TaperScale = taperScale;
            TaperDensity = taperDensity;
        }
    }
}
