using System;
using MochiGrove.Environment.Runtime;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    [Serializable]
    public sealed class ProjectileThermalBinding
    {
        [SerializeField] private string abilityId;
        [SerializeField] private ThermalSourceProfile source;
        [SerializeField, Min(0)] private float impactExposureSeconds;
        public string AbilityId => abilityId;
        internal float ImpactExposureSeconds => impactExposureSeconds;
        public ThermalSourceSnapshot Snapshot()
        {
            if (string.IsNullOrWhiteSpace(abilityId) || source == null) throw new InvalidOperationException("Projectile influence requires an explicit ability ID and source profile.");
            if (!float.IsFinite(impactExposureSeconds) || impactExposureSeconds < 0)
                throw new InvalidOperationException("Invalid projectile impact heat exposure.");
            return source.Snapshot();
        }
    }
}
