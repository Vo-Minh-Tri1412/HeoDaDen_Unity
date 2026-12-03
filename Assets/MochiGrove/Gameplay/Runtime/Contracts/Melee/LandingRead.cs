namespace MochiGrove.Gameplay.Runtime.Contracts.Melee
{
    /// <summary>The motor supplies a committed landing candidate for Melee to resolve.</summary>
    public readonly struct LandingRead
    {
        public readonly ImpactKey Key;
        public readonly long Tick;
        public readonly string LandingProfileId;
        public readonly float NormalSpeedMps;
        public readonly ContactRead Contact;
        public LandingRead(ImpactKey key, long tick, string landingProfileId,
            float normalSpeedMps, ContactRead contact) =>
            (Key, Tick, LandingProfileId, NormalSpeedMps, Contact) =
            (key, tick, landingProfileId, normalSpeedMps, contact);
    }
}
