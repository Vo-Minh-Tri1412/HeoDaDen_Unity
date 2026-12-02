namespace MochiGrove.PlayerFoundation.Contracts
{
    public readonly struct ScoutOrbHudView
    {
        public bool Active { get; }
        public float RemainingSeconds { get; }
        public float MaxSeconds { get; }
        public float Distance { get; }
        public float MaxRange { get; }
        public string Controls { get; }

        public ScoutOrbHudView(bool active, float remainingSeconds, float maxSeconds, float distance, float maxRange, string controls)
        {
            Active = active;
            RemainingSeconds = remainingSeconds;
            MaxSeconds = maxSeconds;
            Distance = distance;
            MaxRange = maxRange;
            Controls = controls;
        }
    }
}
