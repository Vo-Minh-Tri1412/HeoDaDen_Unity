using System;
using UnityEngine;

namespace MochiGrove.Environment.Runtime.Burst
{
    public static class BurstThermalExposure
    {
        /// <summary>Use the existing volume kernel once per qualified part of the Environment sample.</summary>
        public static double Joules(in ThermalVolume volume, EnvironmentKey target, bool belongsToCaster, Vector3 origin,
            in ThermalSourceSnapshot profile, double seconds, int refinement, IEnvironmentExposure geometry)
        {
            if (!profile.IsValid || !double.IsFinite(seconds) || seconds <= 0 || seconds > profile.MaximumSeconds)
                throw new ArgumentException("Invalid radial exposure interval.");
            if (belongsToCaster) return 0;
            double exposed = ThermalVolumeIntegrator.WeightedVolume(volume, origin, profile.Radius,
                profile.FalloffExponent, refinement, geometry, target);
            return profile.PowerDensity * seconds * exposed;
        }
    }
}
