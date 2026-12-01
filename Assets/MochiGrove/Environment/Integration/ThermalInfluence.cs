using MochiGrove.Environment.Runtime;
using UnityEngine;
using System.Collections.Generic;

namespace MochiGrove.Environment.Integration
{
    internal sealed class ThermalInfluence : IThermalInfluence
    {
        private EnvironmentInfluenceRouter owner;
        internal readonly ThermalSourceLease Lease;
        internal readonly ThermalSourceSnapshot Profile;
        internal readonly Bounds Footprint;
        internal double Elapsed;
        internal long Command;
        internal readonly Dictionary<EnvironmentKey, double> StationaryWeights = new Dictionary<EnvironmentKey, double>();
        internal Vector3 CachedPosition;
        internal long CachedBodyRevision = -1, CachedTopologyRevision = -1, CachedTerrainRevision = -1;
        public bool IsActive => owner != null && Lease.IsAlive;
        internal ThermalInfluence(EnvironmentInfluenceRouter router, ThermalSourceLease lease, ThermalSourceSnapshot profile, Bounds footprint)
        { owner = router; Lease = lease; Profile = profile; Footprint = footprint; }
        public ThermalFailure Apply(SweptInfluenceInterval interval) => IsActive ? owner.Apply(this, interval) : ThermalFailure.StaleLease;
        public void Dispose() { var previous = owner; owner = null; if (previous != null) previous.Close(this); }
    }
}
