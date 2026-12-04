using System;
using MochiGrove.Environment.Runtime;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    internal sealed class LocalHeatSource
    {
        internal readonly Guid Owner;
        internal readonly ThermalSourceSnapshot Profile;
        internal readonly Component Emitter;
        internal Vector3 From, To;
        internal Bounds Bounds;
        internal long ExpiresAt = long.MaxValue;
        internal bool Indexed;
        internal long FireId;
        internal float FireFuel = 1;

        internal LocalHeatSource(Guid owner, ThermalSourceSnapshot profile, Component emitter = null)
        {
            Owner = owner;
            Profile = profile;
            Emitter = emitter;
        }
    }
}
