using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using MochiGrove.Environment.Runtime;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    internal sealed class EnvironmentBodyRegistry : IDisposable
    {
        private const float BucketSize = 16;
        private readonly ThermalWorld world;
        private readonly EnvironmentGrid grid;
        private readonly Dictionary<EnvironmentBody, EnvironmentBodyBinding> bodies = new Dictionary<EnvironmentBody, EnvironmentBodyBinding>();
        private readonly Dictionary<EnvironmentKey, EnvironmentBodyBinding> keys = new Dictionary<EnvironmentKey, EnvironmentBodyBinding>();
        private readonly Dictionary<Collider, EnvironmentKey> colliders = new Dictionary<Collider, EnvironmentKey>();
        private readonly Dictionary<EnvironmentPageKey, List<EnvironmentBodyBinding>> buckets = new Dictionary<EnvironmentPageKey, List<EnvironmentBodyBinding>>();
        private readonly Dictionary<EnvironmentPageKey, long> bucketRevisions = new Dictionary<EnvironmentPageKey, long>();
        private readonly HashSet<EnvironmentKey> dirtyBodies = new HashSet<EnvironmentKey>();
        private readonly HashSet<ulong> closingScenes = new HashSet<ulong>();
        private readonly int maximumBodies;
        private long nextBucketRevision;
        private int query;
        private bool disposed;
        internal long GeometryRevision { get; private set; }
        internal long TopologyRevision { get; private set; }
        internal event Action<Bounds> OccupancyChanged;
        internal int Count => bodies.Count;
        internal EnvironmentBodyRegistry(ThermalWorld owner, EnvironmentGrid coordinates, int maximum = 512)
        { world = owner; grid = coordinates; maximumBodies = maximum; }
        internal void BindHierarchy(Transform root, Guid spawnScope, bool sceneOwned)
        {
            if (disposed || root == null) throw new InvalidOperationException("Live environment body owner/root required.");
            closingScenes.Remove(root.gameObject.scene.handle.GetRawData());
            foreach (var body in root.GetComponentsInChildren<EnvironmentBody>(true)) Bind(body, spawnScope, sceneOwned);
        }
        internal void BindRestoredBody(EnvironmentBody body, Guid scope, double celsius, double fraction, double? ambientCelsius)
        {
            if (bodies.ContainsKey(body) || body.GetComponentsInChildren<EnvironmentBody>(true).Length != 1)
                throw new InvalidOperationException("Restore one unbound body per saved instance.");
            Bind(body, scope, false, celsius, fraction, ambientCelsius);
        }
        internal void BindLazyBody(EnvironmentBody body, Guid scope, double celsius, double fraction)
        {
            if (bodies.ContainsKey(body)) return;
            closingScenes.Remove(body.gameObject.scene.handle.GetRawData());
            Bind(body, scope, false, celsius, fraction);
        }
        internal void ReleaseLazyBody(EnvironmentBody body)
        {
            if (body == null) return;
            Destroyed(body);
        }

        private void Bind(EnvironmentBody body, Guid scope, bool sceneOwned,
            double? restoredCelsius = null, double? restoredFraction = null, double? ambientCelsius = null)
        {
            if (bodies.ContainsKey(body)) return;
            if (bodies.Count >= maximumBodies) throw new InvalidOperationException("Environment body capacity reached; no matter was silently excluded.");
            var key = EnvironmentKey.Body(body.Persistent ? body.LocalId : Combine(scope, body.LocalId));
            if (keys.ContainsKey(key)) throw new InvalidOperationException("Duplicate physical body identity in this world: " + key);
            var binding = new EnvironmentBodyBinding { Body = body, Key = key, Material = body.MaterialSnapshot(), Volume = body.CaptureVolume(),
                AmbientCelsius = ambientCelsius ?? body.InitialCelsius, SceneOwned = sceneOwned, SceneHandle = body.gameObject.scene.handle.GetRawData(), Colliders = body.GetComponentsInChildren<Collider>(true) };
            ValidateSize(binding.Volume);
            var region = grid.Region(grid.X(binding.Volume.Centre.x), grid.Z(binding.Volume.Centre.z));
            var result = world.Register(key, region, binding.Material, binding.Volume.CubicMetres,
                restoredCelsius ?? body.InitialCelsius, restoredFraction ?? body.InitialLiquidFraction);
            if (result == ThermalFailure.Destroyed && sceneOwned && body.Persistent) { body.gameObject.SetActive(false); UnityEngine.Object.Destroy(body.gameObject); return; }
            if (result != ThermalFailure.None) throw new InvalidOperationException("Cannot bind physical body: " + result);
            bodies.Add(body, binding); keys.Add(key, binding);
            body.Activated += Activate; body.Deactivated += Deactivate; body.Destroyed += Destroyed;
            if (body.isActiveAndEnabled) Activate(body); else world.SetBound(key, false);
        }
        private void Activate(EnvironmentBody body)
        {
            if (disposed || !bodies.TryGetValue(body, out var binding) || binding.Bound) return;
            var next = body.CaptureVolume(); ValidateSize(next);
            var region = grid.Region(grid.X(next.Centre.x), grid.Z(next.Centre.z));
            var result = world.Register(binding.Key, region, body.MaterialSnapshot(), next.CubicMetres, body.InitialCelsius, body.InitialLiquidFraction);
            if (result != ThermalFailure.None) throw new InvalidOperationException("Cannot activate physical body: " + result);
            binding.Volume = next; binding.Bound = true; AddBuckets(binding);
            dirtyBodies.Add(binding.Key);
            ++TopologyRevision;
            ++GeometryRevision;
            foreach (var collider in binding.Colliders)
                if (collider != null && collider.GetComponentInParent<EnvironmentBody>() == body) colliders[collider] = binding.Key;
            OccupancyChanged?.Invoke(next.Bounds);
        }
        private void Deactivate(EnvironmentBody body)
        {
            if (disposed || !bodies.TryGetValue(body, out var binding) || !binding.Bound) return;
            binding.Bound = false; RemoveBuckets(binding);
            dirtyBodies.Add(binding.Key);
            ++TopologyRevision;
            ++GeometryRevision;
            foreach (var collider in binding.Colliders) if (collider != null) colliders.Remove(collider);
            world.SetBound(binding.Key, false); OccupancyChanged?.Invoke(binding.Volume.Bounds);
        }
        private void Destroyed(EnvironmentBody body)
        {
            if (disposed || !bodies.TryGetValue(body, out var binding)) return;
            Deactivate(body); Unsubscribe(body); bodies.Remove(body); keys.Remove(binding.Key);
            if (body.Persistent)
            { if (!binding.SceneOwned || !closingScenes.Contains(binding.SceneHandle)) world.DestroyBody(binding.Key); }
            else world.RemoveTransient(binding.Key);
        }
        internal void SceneUnloading(ulong handle) { closingScenes.Add(handle); ++TopologyRevision; }
        internal void CopyBoundBodies(List<EnvironmentBodyBinding> destination)
        {
            destination.Clear();
            foreach (var binding in bodies.Values)
                if (binding.Bound && binding.Body) destination.Add(binding);
        }
        internal bool TryKey(Collider collider, out EnvironmentKey key) => colliders.TryGetValue(collider, out key);
        internal bool TryBinding(EnvironmentKey key, out EnvironmentBodyBinding binding) => keys.TryGetValue(key, out binding);
        internal bool TryKey(EnvironmentBody body, out EnvironmentKey key)
        { if (bodies.TryGetValue(body, out var binding)) { key = binding.Key; return true; } key = default; return false; }
        internal bool TrySample(EnvironmentKey key, out EnvironmentSample sample)
        {
            if (keys.TryGetValue(key, out var b) && b.Bound) { sample = new EnvironmentSample(key, b.Volume, b.Material); return true; }
            sample = default; return false;
        }
        internal void UpdatePoses()
        {
            foreach (var pair in bodies)
            {
                var b = pair.Value; if (!b.Bound || b.Body == null) continue;
                var next = b.Body.CaptureVolume();
                if (next.Kind != b.Volume.Kind || next.HalfSize != b.Volume.HalfSize || next.Radius != b.Volume.Radius || next.HalfSegment != b.Volume.HalfSegment)
                    throw new InvalidOperationException("Reshaping bound matter requires explicit reauthoring/migration.");
                if (next.Centre == b.Volume.Centre && next.Rotation == b.Volume.Rotation) continue;
                if ((next.Centre - b.Volume.Centre).sqrMagnitude < 0.0004f && Quaternion.Angle(next.Rotation, b.Volume.Rotation) < 0.25f) continue;
                if (Math.Abs(next.CubicMetres - b.Volume.CubicMetres) > b.Volume.CubicMetres * 1e-6)
                    throw new InvalidOperationException("Resizing bound matter requires explicit reauthoring/migration.");
                RemoveBuckets(b); var old = b.Volume.Bounds; b.Volume = next; AddBuckets(b);
                dirtyBodies.Add(b.Key);
                ++GeometryRevision;
                var region = grid.Region(grid.X(next.Centre.x), grid.Z(next.Centre.z));
                var result = world.Register(b.Key, region, b.Material, next.CubicMetres, b.Body.InitialCelsius, b.Body.InitialLiquidFraction);
                if (result != ThermalFailure.None) throw new InvalidOperationException("Dynamic matter region transition failed: " + result);
                old.Encapsulate(next.Bounds); OccupancyChanged?.Invoke(old);
            }
        }
        internal void ConsumeDirtyBodies(HashSet<EnvironmentKey> destination)
        {
            if (dirtyBodies.Count == 0) return;
            foreach (var key in dirtyBodies) destination.Add(key);
            dirtyBodies.Clear();
        }
        internal long MaxBucketRevision(Bounds bounds)
        {
            long max = 0;
            int x0 = Bucket(bounds.min.x), x1 = Bucket(bounds.max.x), z0 = Bucket(bounds.min.z), z1 = Bucket(bounds.max.z);
            for (int z = z0; z <= z1; ++z) for (int x = x0; x <= x1; ++x)
                if (bucketRevisions.TryGetValue(new EnvironmentPageKey(x, 0, z), out long rev) && rev > max) max = rev;
            return max;
        }
        internal void Query(Bounds bounds, List<EnvironmentBodyBinding> results)
        {
            results.Clear(); if (++query == int.MaxValue) { foreach (var pair in bodies) pair.Value.QueryStamp = 0; query = 1; }
            int x0 = Bucket(bounds.min.x), x1 = Bucket(bounds.max.x), z0 = Bucket(bounds.min.z), z1 = Bucket(bounds.max.z);
            for (int z = z0; z <= z1; ++z) for (int x = x0; x <= x1; ++x)
            {
                if (!buckets.TryGetValue(new EnvironmentPageKey(x, 0, z), out var list)) continue;
                foreach (var b in list)
                    if (b.QueryStamp != query && b.Bound && b.Volume.Bounds.Intersects(bounds)) { b.QueryStamp = query; results.Add(b); }
            }
            results.Sort((a, b) => a.Key.CompareTo(b.Key));
        }
        internal bool Occupies(Vector3 point)
        {
            // Occupancy lookup does not share the caller's source candidate list/query stamp.
            if (!buckets.TryGetValue(new EnvironmentPageKey(Bucket(point.x), 0, Bucket(point.z)), out var list)) return false;
            foreach (var b in list) if (b.Bound && b.Volume.Bounds.Contains(point) && b.Volume.Contains(point)) return true;
            return false;
        }
        internal bool MightOccupy(Bounds bounds)
        {
            int x0 = Bucket(bounds.min.x), x1 = Bucket(bounds.max.x), z0 = Bucket(bounds.min.z), z1 = Bucket(bounds.max.z);
            for (int z = z0; z <= z1; ++z) for (int x = x0; x <= x1; ++x)
                if (buckets.TryGetValue(new EnvironmentPageKey(x, 0, z), out var list))
                    foreach (var b in list) if (b.Bound && b.Volume.Bounds.Intersects(bounds)) return true;
            return false;
        }
        internal void CopySamples(List<EnvironmentSample> destination)
        {
            foreach (var pair in bodies) if (pair.Value.Bound) destination.Add(new EnvironmentSample(pair.Value.Key, pair.Value.Volume, pair.Value.Material));
        }
        private void AddBuckets(EnvironmentBodyBinding b)
        {
            ++nextBucketRevision;
            int x0 = Bucket(b.Volume.Bounds.min.x), x1 = Bucket(b.Volume.Bounds.max.x), z0 = Bucket(b.Volume.Bounds.min.z), z1 = Bucket(b.Volume.Bounds.max.z);
            for (int z = z0; z <= z1; ++z) for (int x = x0; x <= x1; ++x)
            {
                var key = new EnvironmentPageKey(x, 0, z);
                if (!buckets.TryGetValue(key, out var list)) buckets.Add(key, list = new List<EnvironmentBodyBinding>());
                list.Add(b); b.Buckets.Add(key);
                bucketRevisions[key] = nextBucketRevision;
            }
        }
        private void RemoveBuckets(EnvironmentBodyBinding b)
        {
            ++nextBucketRevision;
            foreach (var key in b.Buckets)
            {
                if (buckets.TryGetValue(key, out var list)) list.Remove(b);
                bucketRevisions[key] = nextBucketRevision;
            }
            b.Buckets.Clear();
        }
        private static int Bucket(float v) => Mathf.FloorToInt(v / BucketSize);
        private static void ValidateSize(ThermalVolume shape)
        { if (shape.Bounds.size.x > 64 || shape.Bounds.size.y > 64 || shape.Bounds.size.z > 64) throw new InvalidOperationException("Split large matter into bounded thermal bodies (maximum proxy span64m)."); }
        internal static Guid Combine(Guid scope, Guid local)
        {
            if (scope == Guid.Empty) throw new ArgumentException("Spawn scope must be stable and non-empty.");
            var bytes = new byte[32]; Buffer.BlockCopy(scope.ToByteArray(), 0, bytes, 0, 16); Buffer.BlockCopy(local.ToByteArray(), 0, bytes, 16, 16);
            using (var hash = SHA256.Create()) { var digest = hash.ComputeHash(bytes); var id = new byte[16]; Buffer.BlockCopy(digest, 0, id, 0, 16); return new Guid(id); }
        }
        private void Unsubscribe(EnvironmentBody body) { body.Activated -= Activate; body.Deactivated -= Deactivate; body.Destroyed -= Destroyed; }
        public void Dispose()
        {
            if (disposed) return;
            foreach (var pair in bodies) { Unsubscribe(pair.Key); world.SetBound(pair.Value.Key, false); }
            disposed = true; OccupancyChanged = null; bodies.Clear(); keys.Clear(); colliders.Clear(); buckets.Clear(); bucketRevisions.Clear(); dirtyBodies.Clear(); closingScenes.Clear();
        }
    }
}
