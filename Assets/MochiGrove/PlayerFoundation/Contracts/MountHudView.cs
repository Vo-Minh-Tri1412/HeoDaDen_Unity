namespace MochiGrove.PlayerFoundation.Contracts
{
    public readonly struct MountHudView
    {
        public bool Mounted { get; }
        public float Stamina { get; }
        public bool Spooked { get; }
        public bool AutoRiding { get; }
        public bool NearHorse { get; }
        public string AutoRideKey { get; }
        public string DismountKey { get; }
        public string CargoHint { get; }

        public MountHudView(bool mounted, float stamina, bool spooked, bool autoRiding, bool nearHorse, string autoRideKey, string dismountKey, string cargoHint)
        {
            Mounted = mounted;
            Stamina = stamina;
            Spooked = spooked;
            AutoRiding = autoRiding;
            NearHorse = nearHorse;
            AutoRideKey = autoRideKey;
            DismountKey = dismountKey;
            CargoHint = cargoHint;
        }
    }
}
