using System;
using MochiGrove.Environment.Runtime.Burst;
using MochiGrove.Gameplay.Runtime.Abilities;
using UnityEngine;

namespace MochiGrove.Environment.Integration.Burst
{
    /// <summary>Reserve an entire supported ring against one checked revision of world geometry.</summary>
    public sealed class BurstRingPreparation
    {
        private readonly BurstRingStore store;
        private readonly Func<long> geometryRevision;

        public BurstRingPreparation(BurstRingStore store, Func<long> geometryRevision)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            this.geometryRevision = geometryRevision ?? throw new ArgumentNullException(nameof(geometryRevision));
        }

        public AbilityFailure TryPrepare(in BurstRingSpec spec, float footprintRadius, double materialBudget,
            Func<Vector3, (bool Supported, Vector3 Point, Vector3 Normal)> sampleGround,
            Func<BurstRingArc, bool> canPlace, out BurstRingLease lease, out Func<AbilityFailure> revalidate)
        {
            lease = null;
            revalidate = null;
            long revision = geometryRevision();
            if (!BurstRingGeometry.TryBuild(spec, footprintRadius, materialBudget, sampleGround, canPlace, out var arcs) ||
                geometryRevision() != revision) return AbilityFailure.InvalidTrajectory;
            if (!store.TryReserve(spec, arcs, out var reserved)) return AbilityFailure.CapacityReached;
            lease = reserved;
            revalidate = () => reserved.CanCommit && geometryRevision() == revision
                ? AbilityFailure.None : AbilityFailure.InvalidTrajectory;
            return AbilityFailure.None;
        }
    }
}
