using MochiGrove.Environment.Runtime;
using UnityEngine;
using System.Collections.Generic;

namespace MochiGrove.Environment.Integration
{
    internal sealed class ThermalInfluence : IThermalInfluence
    {
        private EnvironmentInfluenceRouter owner;
        internal readonly ThermalSourceLease Lease;
        internal readonly SourceIdentity Identity;
        internal readonly LocalHeatSource LocalSource;
        internal readonly ThermalSourceSnapshot Profile;
        internal readonly Bounds Footprint;
        internal double Elapsed;
        internal long Command;
        internal readonly List<(EnvironmentKey Key, double Weight)> LocalWeights = new();
        internal readonly bool CacheLocalExposure;
        internal Vector3 CachedFrom, CachedTo;
        internal long CachedBodyRevision = -1, CachedTopologyRevision = -1, CachedTerrainRevision = -1;
        public bool IsActive => owner != null && (Lease?.IsAlive ?? true);
        internal ThermalInfluence(EnvironmentInfluenceRouter router, SourceIdentity identity, ThermalSourceLease lease,
            ThermalSourceSnapshot profile, Bounds footprint, bool cacheLocalExposure)
        {
            owner = router;
            Identity = identity;
            Lease = lease;
            Profile = profile;
            Footprint = footprint;
            CacheLocalExposure = cacheLocalExposure;
            if (lease == null)
                LocalSource = new LocalHeatSource(identity.Owner, cacheLocalExposure ? profile : profile.WithFire(0));
        }
        public ThermalFailure Apply(SweptInfluenceInterval interval) => IsActive ? owner.Apply(this, interval) : ThermalFailure.StaleLease;
        public void Dispose() { var previous = owner; owner = null; if (previous != null) previous.Close(this); }
    }
}
