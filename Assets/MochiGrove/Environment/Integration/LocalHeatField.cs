using System;
using System.Collections.Generic;
using MochiGrove.Environment.Runtime;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    internal sealed class LocalHeatField
    {
        private const float BucketSize = 4f;
        private readonly EnvironmentWorldHost host;
        private readonly Dictionary<Vector2Int, List<LocalHeatSource>> buckets = new();
        private readonly HashSet<LocalHeatSource> sources = new();
        private readonly List<LocalHeatSource> contacts = new();
        private readonly Dictionary<Component, LocalHeatSource> creatureFires = new();
        private readonly List<EnvironmentBodyBinding> bodies = new();
        private readonly List<Bounds> activationAreas = new();
        private readonly HashSet<EnvironmentKey> surfaceKeys = new();
        private readonly Stack<List<LocalHeatSource>> emptyBuckets = new();
        private readonly List<FireReaction> fireReactions = new();
        private long nextFireId;

        internal LocalHeatField(EnvironmentWorldHost host) => this.host = host;

        internal void Move(LocalHeatSource source, Vector3 from, Vector3 to)
        {
            if (source.Indexed && source.From.Equals(from) && source.To.Equals(to)) return;
            var bounds = new Bounds(from, Vector3.zero);
            bounds.Encapsulate(to);
            bounds.Expand(source.Profile.Radius * 2);
            bool sameBuckets = source.Indexed && Bucket(source.Bounds.min) == Bucket(bounds.min) &&
                Bucket(source.Bounds.max) == Bucket(bounds.max);
            if (!sameBuckets) Remove(source);
            source.From = from;
            source.To = to;
            source.Bounds = bounds;
            if (sameBuckets) return;
            EditBuckets(source, true);
            sources.Add(source);
            source.Indexed = true;
            if (source.FireId == 0 && source.Profile.FireIntensity > 0 && !source.Emitter)
                source.FireId = ++nextFireId;
        }

        internal bool ActiveAt(Vector3 point) =>
            host.Simulation.RegionActive(host.Grid.Region(host.Grid.X(point.x), host.Grid.Z(point.z)));

        internal void CopyFirePresentation(List<FireSourceSnapshot> active, List<FireReaction> reactions)
        {
            CopyActiveFires(active);
            reactions.AddRange(fireReactions);
            fireReactions.Clear();
        }

        internal void CopyActiveFires(List<FireSourceSnapshot> active)
        {
            foreach (var source in sources)
                if (source.FireId != 0 && ActiveAt(source.To))
                    active.Add(new FireSourceSnapshot(source));
        }

        internal void RecordFireReaction(Vector3 point, float intensity, bool snowMelt)
        {
            var reaction = new FireReaction(point, Mathf.Clamp(intensity, .3f, 2.8f), snowMelt);
            for (int i = 0; i < fireReactions.Count; i++)
            {
                var previous = fireReactions[i];
                // A single water contact can extinguish both a prop and its patch of grass.
                if (previous.SnowMelt != snowMelt || (previous.Position - point).sqrMagnitude > .0625f) continue;
                if (reaction.Intensity > previous.Intensity) fireReactions[i] = reaction;
                return;
            }
            if (fireReactions.Count < 64) fireReactions.Add(reaction);
        }

        internal void Remove(LocalHeatSource source)
        {
            if (source == null || !source.Indexed) return;
            EditBuckets(source, false);
            sources.Remove(source);
            source.Indexed = false;
        }

        internal void StampContact(Vector3 position, ThermalSourceSnapshot profile, long expiresAt)
        {
            // Impacts outlive their projectile for a short exposure, with a bounded live history.
            if (contacts.Count == 32)
            {
                Remove(contacts[0]);
                contacts.RemoveAt(0);
            }
            var source = new LocalHeatSource(Guid.Empty, profile) { ExpiresAt = expiresAt };
            Move(source, position, position);
            contacts.Add(source);
        }

        internal void Expire(long tick)
        {
            for (int i = contacts.Count - 1; i >= 0; i--)
            {
                if (contacts[i].ExpiresAt > tick) continue;
                Remove(contacts[i]);
                contacts.RemoveAt(i);
            }
        }

        internal void SetCreatureFire(Component emitter, Vector3 position, ThermalSourceSnapshot? profile)
        {
            if (!profile.HasValue)
            {
                if (creatureFires.Remove(emitter, out var previous)) Remove(previous);
                return;
            }
            if (!creatureFires.TryGetValue(emitter, out var source))
                creatureFires.Add(emitter, source = new LocalHeatSource(Guid.Empty, profile.Value, emitter));
            Move(source, position, position);
        }

        internal double DeltaAt(Vector3 point, Component excludedEmitter = null) =>
            DeltaAt(point, null, default, excludedEmitter);

        internal double IgnitionDelta(EnvironmentBodyBinding body) =>
            DeltaAt(body.Volume.Centre, body.Volume, body.Key, ignitionAdjustment: true);

        private double DeltaAt(Vector3 point, ThermalVolume? volume, EnvironmentKey target,
            Component excludedEmitter = null, bool ignitionAdjustment = false)
        {
            var bounds = volume?.Bounds ?? new Bounds(point, Vector3.zero);
            var start = Bucket(bounds.min);
            var end = Bucket(bounds.max);
            double delta = 0;
            for (int z = start.y; z <= end.y; z++)
            for (int x = start.x; x <= end.x; x++)
            {
                if (!buckets.TryGetValue(new Vector2Int(x, z), out var list)) continue;
                foreach (var source in list)
                {
                    if (ignitionAdjustment && source.Profile.FireIntensity <= 0) continue;
                    // Count overlapping memberships once, at the first shared bucket.
                    var first = Bucket(source.Bounds.min);
                    if (x != Mathf.Max(first.x, start.x) || z != Mathf.Max(first.y, start.y)) continue;
                    if (excludedEmitter && excludedEmitter == source.Emitter ||
                        target.Kind == EnvironmentKind.Body && target.BodyId == source.Owner) continue;
                    Vector3 segment = source.To - source.From;
                    Vector3 origin = source.From;
                    if (segment.sqrMagnitude > 0.00001f)
                        origin += segment * Mathf.Clamp01(Vector3.Dot(point - origin, segment) / segment.sqrMagnitude);
                    if (!host.Simulation.RegionActive(host.Grid.Region(host.Grid.X(origin.x), host.Grid.Z(origin.z)))) continue;

                    Vector3 receiver = volume?.ClosestPoint(origin) ?? point;
                    float distance = Vector3.Distance(origin, receiver);
                    if (distance >= source.Profile.Radius) continue;
                    if (Physics.Linecast(origin, receiver, out var wall, host.OcclusionMask, QueryTriggerInteraction.Ignore) &&
                        (!host.Bodies.TryKey(wall.collider, out var blocker) ||
                         (!blocker.Equals(target) && blocker.BodyId != source.Owner))) continue;
                    double falloff = Math.Pow(1 - distance / source.Profile.Radius, source.Profile.FalloffExponent);
                    if (ignitionAdjustment) falloff *= host.WindSpreadFactor(origin, receiver) - 1;
                    delta += source.Profile.PeakDeltaCelsius * falloff;
                }
            }
            return delta;
        }

        internal void StepBodies(double seconds)
        {
            double response = 1 - Math.Exp(-seconds / .22);
            activationAreas.Clear();
            foreach (var source in sources) activationAreas.Add(source.Bounds);
            foreach (var area in activationAreas) host.ActivateMatter(area);
            host.Bodies.CopyBoundBodies(bodies);
            foreach (var body in bodies)
            {
                if (!host.Simulation.TryRead(body.Key, out var sample) || !sample.Active) continue;
                double baseline = body.AmbientCelsius;
                double delta = DeltaAt(body.Volume.Centre, body.Volume, body.Key);
                double local = Math.Clamp(baseline + delta, ThermalMaterial.AbsoluteZeroC, 600);
                // A frozen crossing keeps its ice long enough to walk across after the spell ends.
                double blend = body.Material.HasTransition && Math.Abs(delta) < .01 && sample.TemperatureCelsius < 0
                    ? 1 - Math.Exp(-seconds / 12) : response;
                double next = sample.TemperatureCelsius + (local - sample.TemperatureCelsius) * blend;
                if (Math.Abs(next - local) < .01) next = local;
                host.Simulation.SetApproximateTemperature(body.Key, next, delta);
            }
        }

        internal void CollectSurfaceKeys(List<EnvironmentKey> result)
        {
            result.Clear();
            surfaceKeys.Clear();
            var grid = host.Grid;
            foreach (var source in sources)
            {
                int x0 = grid.X(source.Bounds.min.x), x1 = grid.X(source.Bounds.max.x);
                int z0 = grid.Z(source.Bounds.min.z), z1 = grid.Z(source.Bounds.max.z);
                for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    var key = EnvironmentKey.Surface(x, z);
                    if (surfaceKeys.Add(key)) result.Add(key);
                }
            }
            result.Sort((first, second) => first.CompareTo(second));
        }

        internal void Clear()
        {
            foreach (var source in sources) source.Indexed = false;
            sources.Clear();
            contacts.Clear();
            creatureFires.Clear();
            buckets.Clear();
            emptyBuckets.Clear();
            fireReactions.Clear();
        }

        private void EditBuckets(LocalHeatSource source, bool add)
        {
            var start = Bucket(source.Bounds.min);
            var end = Bucket(source.Bounds.max);
            for (int z = start.y; z <= end.y; z++)
            for (int x = start.x; x <= end.x; x++)
            {
                var key = new Vector2Int(x, z);
                if (add)
                {
                    if (!buckets.TryGetValue(key, out var list))
                        buckets.Add(key, list = emptyBuckets.Count > 0 ? emptyBuckets.Pop() : new List<LocalHeatSource>());
                    list.Add(source);
                }
                else if (buckets.TryGetValue(key, out var list))
                {
                    list.Remove(source);
                    if (list.Count != 0) continue;
                    buckets.Remove(key);
                    emptyBuckets.Push(list);
                }
            }
        }

        private static Vector2Int Bucket(Vector3 point) =>
            new(Mathf.FloorToInt(point.x / BucketSize), Mathf.FloorToInt(point.z / BucketSize));
    }
}
