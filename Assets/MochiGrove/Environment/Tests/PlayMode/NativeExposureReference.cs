using System;
using System.Collections.Generic;
using System.Reflection;
using MochiGrove.Environment.Integration;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.Physics;
using UnityEngine;

namespace MochiGrove.Environment.Tests.PlayMode
{
    // Deliberately slow, independent global-PhysX oracle retained for optimized LOS regression.
    public sealed class NativeExposureReference : IEnvironmentExposure
    {
        private readonly ActorPhysicsQuery physics = new ActorPhysicsQuery(null, ~0);
        private readonly Dictionary<Collider, EnvironmentKey> bodies = new Dictionary<Collider, EnvironmentKey>();
        private readonly Func<Vector3, bool> isAir;
        private readonly EnvironmentGrid grid;
        public NativeExposureReference(EnvironmentWorldHost host, Transform hierarchy)
        {
            grid = host.Grid;
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var provider = typeof(EnvironmentWorldHost).GetField("terrain", flags).GetValue(host);
            isAir = (Func<Vector3, bool>)provider.GetType().GetMethod("IsAir", flags).CreateDelegate(typeof(Func<Vector3, bool>), provider);
            foreach (var body in hierarchy.GetComponentsInChildren<EnvironmentBody>())
                if (host.TryReadBody(body, out var snapshot)) foreach (var collider in body.GetComponentsInChildren<Collider>()) bodies[collider] = snapshot.Key;
        }
        public bool Exposed(Vector3 source, Vector3 sample, EnvironmentKey target)
        {
            if (target.Kind == EnvironmentKind.Air && !isAir(sample)) return false;
            if (physics.TryOverlap(source, 0.001f, out var containing) && (!bodies.TryGetValue(containing, out var inside) || !inside.Equals(target))) return false;
            var delta = sample - source; float length = delta.magnitude;
            if (length <= 0.0001f) return true;
            if (!physics.Raycast(new Ray(source, delta / length), Mathf.Max(0, length - 0.001f), out var hit)) return true;
            if (bodies.TryGetValue(hit.collider, out var body)) return body.Equals(target);
            return target.Kind == EnvironmentKind.Surface && hit.collider is TerrainCollider && grid.X(hit.point.x) == target.X && grid.Z(hit.point.z) == target.Z;
        }
    }
}
