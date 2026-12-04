using System.Collections.Generic;
using MochiGrove.Environment.Runtime;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    internal sealed class EnvironmentBodyBinding
    {
        internal EnvironmentBody Body;
        internal EnvironmentKey Key;
        internal ThermalMixture Material;
        internal ThermalVolume Volume;
        internal double AmbientCelsius;
        internal Collider[] Colliders;
        internal bool Bound, SceneOwned;
        internal ulong SceneHandle;
        internal int QueryStamp;
        internal readonly List<EnvironmentPageKey> Buckets = new List<EnvironmentPageKey>();
    }
}
