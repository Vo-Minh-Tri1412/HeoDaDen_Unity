namespace MochiGrove.Gameplay.Runtime.Abilities
{
    public readonly struct AbilityRequest
    {
        public ProjectileSettings Settings { get; }
        public float InputTimeFactor { get; }
        public AbilityRequest(ProjectileSettings settings, float inputTimeFactor)
        { Settings = settings; InputTimeFactor = inputTimeFactor; }
    }
}
