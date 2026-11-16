namespace MochiGrove.Gameplay.Runtime.Abilities
{
    internal sealed class ProjectileReservation : IProjectileReservation
    {
        private ProjectileLauncher owner;
        private readonly int index;
        private readonly long generation;
        internal ProjectileReservation(ProjectileLauncher source, int slot, long version)
        { owner = source; index = slot; generation = version; }
        public bool Activate()
        {
            if (owner == null || !owner.Activate(index, generation)) return false;
            owner = null; // The launcher now owns the active projectile, not this reservation.
            return true;
        }
        public void Dispose() { var previous = owner; owner = null; previous?.ReleaseReservation(index, generation); }
    }
}
