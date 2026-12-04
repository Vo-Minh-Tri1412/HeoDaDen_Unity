using System;
using System.Collections.Generic;
using MochiGrove.Environment.Runtime;
using Unity.Profiling;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    internal sealed class EnvironmentInfluenceRouter : IThermalInfluenceSink, IDisposable
    {
        private readonly EnvironmentWorldHost host;
        private readonly UnityEnvironmentExposure geometry;
        private readonly HashSet<SourceIdentity> localLeases = new();
        private readonly List<ThermalInfluence> owned = new List<ThermalInfluence>();
        private readonly List<EnvironmentSample> samples = new List<EnvironmentSample>();
        private readonly List<EnvironmentBodyBinding> bodyCandidates = new List<EnvironmentBodyBinding>();
        private bool disposed, applying;
        internal long IntegratedSamples { get; private set; }
        private static readonly ProfilerMarker Marker = new ProfilerMarker("MochiGrove.Environment.Influence");
        internal EnvironmentInfluenceRouter(EnvironmentWorldHost owner) { host = owner; geometry = new UnityEnvironmentExposure(owner); }
        public ThermalFailure TryOpen(SourceIdentity identity, ThermalSourceSnapshot profile, Bounds preparedFootprint, out IThermalInfluence influence) =>
            TryOpen(identity, profile, preparedFootprint, null, out influence);

        internal ThermalFailure TryOpen(SourceIdentity identity, ThermalSourceSnapshot profile, Bounds preparedFootprint,
            IReadOnlyList<Vector3> path, out IThermalInfluence influence)
        {
            influence = null; if (disposed || !host.Ready) return ThermalFailure.StaleLease;
            if (applying) return ThermalFailure.Reentrant;
            if (!identity.IsValid || !profile.IsValid || !ThermalVolume.Finite(preparedFootprint.center) || !ThermalVolume.Finite(preparedFootprint.size) ||
                preparedFootprint.size.x <= 0 || preparedFootprint.size.y <= 0 || preparedFootprint.size.z <= 0) return ThermalFailure.InvalidInput;
            ThermalSourceLease lease = null;
            if (host.UsesLocalHeat)
            {
                if (!localLeases.Add(identity)) return ThermalFailure.DuplicateCommand;
            }
            else
            {
                var result = host.Simulation.TryOpenSource(identity, out lease);
                if (result != ThermalFailure.None) return result;
            }
            try
            {
                // Reads/warming may allocate baseline storage but never deposits heat or triggers phase outcomes.
                float pad = (float)host.Grid.Spacing * .5f;
                if (path != null && path.Count >= 2)
                {
                    float segR = profile.Radius + pad;
                    host.ActivateMatter(new Bounds(path[0], Vector3.one * segR * 2f));
                    if (!host.UsesLocalHeat) host.PrepareSweptPath(path, segR);
                }
                else
                {
                    var warm = preparedFootprint; warm.Expand(pad);
                    host.ActivateMatter(warm);
                    if (!host.UsesLocalHeat) host.PrepareArea(warm);
                }
                // Fixed placements and Burst use a half-metre directional segment.
                bool local = path == null || path.Count == 2 && (path[1] - path[0]).sqrMagnitude <= .26f;
                var source = new ThermalInfluence(this, identity, lease, profile, preparedFootprint, local); owned.Add(source); influence = source; host.LastPreparationError = null; return ThermalFailure.None;
            }
            catch (ThermalPreparationException error) { Release(identity, lease); host.LastPreparationError = error.Message; return error.Failure; }
            catch (ArgumentException error) { Release(identity, lease); host.LastPreparationError = error.Message; return ThermalFailure.InvalidInput; }
            catch (InvalidOperationException error) { Release(identity, lease); host.LastPreparationError = error.Message; return ThermalFailure.InvalidInput; }
            catch { Release(identity, lease); throw; }
        }
        internal ThermalFailure Apply(ThermalInfluence source, SweptInfluenceInterval interval)
        {
            if (disposed || !source.IsActive || !host.Ready) return ThermalFailure.StaleLease;
            if (applying) return ThermalFailure.Reentrant;
            if (!source.Footprint.Contains(interval.From) || !source.Footprint.Contains(interval.To)) return ThermalFailure.InvalidInput;
            double seconds = Math.Min(interval.Seconds, source.Profile.MaximumSeconds - source.Elapsed);
            if (seconds <= 0) { source.Dispose(); return ThermalFailure.StaleLease; }
            if (source.LocalSource != null)
            {
                Vector3 end = Vector3.LerpUnclamped(interval.From, interval.To, (float)(seconds / interval.Seconds));
                host.LocalHeat.Move(source.LocalSource, interval.From, end);
                source.Elapsed += seconds;
                if (source.Elapsed >= source.Profile.MaximumSeconds) source.Dispose();
                return ThermalFailure.None;
            }
            using (Marker.Auto())
            {
                applying = true;
                try
                {
                    host.SynchronizeGeometry();
                    Vector3 end = Vector3.LerpUnclamped(interval.From, interval.To, (float)(seconds / interval.Seconds));
                    float distance = Vector3.Distance(interval.From, end);
                    double spacing = Math.Min(source.Profile.Radius / 3, host.Grid.Spacing / 2);
                    int count = Math.Max(1, (int)Math.Ceiling(distance / spacing));
                    // Camps and placed spells reuse an identical exposure interval until their
                    // aim, nearby bodies or terrain changes. Moving projectiles skip the cache.
                    bool cacheable = source.CacheLocalExposure;
                    Bounds localArea = new Bounds(interval.From, Vector3.zero);
                    localArea.Encapsulate(end);
                    localArea.Expand(source.Profile.Radius * 2);
                    long localBodyRevision = cacheable ? host.Bodies.MaxBucketRevision(localArea) : -1;
                    bool cached = cacheable && source.CachedFrom.Equals(interval.From) && source.CachedTo.Equals(end) &&
                        source.CachedBodyRevision == localBodyRevision &&
                        source.CachedTopologyRevision == host.Bodies.TopologyRevision &&
                        source.CachedTerrainRevision == host.Terrain.GeometryRevision;
                    if (cached)
                    {
                        foreach (var pair in source.LocalWeights)
                        {
                            var deposited = host.Simulation.Deposit(source.Lease, pair.Key, source.Profile.PowerDensity * pair.Weight * seconds, ++source.Command);
                            if (deposited != ThermalFailure.None && deposited != ThermalFailure.Suspended) return deposited;
                        }
                    }
                    else
                    {
                        source.LocalWeights.Clear();
                        var failure = IntegrateInterval(source, interval.From, end, seconds, count);
                        if (failure != ThermalFailure.None) return failure;
                        if (cacheable)
                        {
                            source.CachedFrom = interval.From;
                            source.CachedTo = end;
                            source.CachedBodyRevision = localBodyRevision;
                            source.CachedTopologyRevision = host.Bodies.TopologyRevision;
                            source.CachedTerrainRevision = host.Terrain.GeometryRevision;
                        }
                    }
                    source.Elapsed += seconds;
                    if (source.Elapsed >= source.Profile.MaximumSeconds) source.Dispose();
                    return ThermalFailure.None;
                }
                finally { geometry.EndInterval(); applying = false; }
            }
        }

        private ThermalFailure IntegrateInterval(ThermalInfluence source, Vector3 from, Vector3 to, double seconds, int count)
        {
            for (int i = 0; i < count; ++i)
            {
                Vector3 point = Vector3.LerpUnclamped(from, to, (i + 0.5f) / count);
                geometry.BeginSample(point, source.Profile.Radius);
                Gather(point, source.Profile.Radius);
                IntegratedSamples += samples.Count;
                foreach (var sample in samples)
                {
                    if (!host.Simulation.TryRead(sample.Key, out var state) || !state.Active) continue;
                    double weight = ThermalVolumeIntegrator.WeightedVolume(sample.Volume, point, source.Profile.Radius,
                        source.Profile.FalloffExponent, host.Profile.VolumeRefinement, geometry, sample.Key) / count;
                    if (weight <= 0) continue;
                    if (source.CacheLocalExposure) source.LocalWeights.Add((sample.Key, weight));
                    double joules = source.Profile.PowerDensity * weight * seconds;
                    var deposited = host.Simulation.Deposit(source.Lease, sample.Key, joules, ++source.Command);
                    if (deposited != ThermalFailure.None && deposited != ThermalFailure.Suspended) return deposited;
                }
            }
            return ThermalFailure.None;
        }
        private void Gather(Vector3 centre, float radius)
        {
            samples.Clear(); var area = new Bounds(centre, Vector3.one * radius * 2); var grid = host.Grid;
            int x0 = grid.X(area.min.x), x1 = grid.X(area.max.x), z0 = grid.Z(area.min.z), z1 = grid.Z(area.max.z);
            int y0 = grid.Y(area.min.y), y1 = grid.Y(area.max.y);
            for (int z = z0; z <= z1; ++z) for (int x = x0; x <= x1; ++x)
            {
                if (host.Terrain.Surface(x, z, out var surface) && surface.Volume.Bounds.Intersects(area)) samples.Add(surface);
                for (int y = y0; y <= y1; ++y) if (host.Terrain.Air(x, y, z, out var air)) samples.Add(air);
            }
            host.Bodies.Query(area, bodyCandidates);
            foreach (var body in bodyCandidates) samples.Add(new EnvironmentSample(body.Key, body.Volume, body.Material));
            samples.Sort((a, b) => a.Key.CompareTo(b.Key));
        }
        internal void Close(ThermalInfluence source)
        {
            host.LocalHeat?.Remove(source.LocalSource);
            Release(source.Identity, source.Lease);
            owned.Remove(source);
        }
        private void Release(SourceIdentity identity, ThermalSourceLease lease)
        {
            if (lease != null) lease.Dispose();
            else localLeases.Remove(identity);
        }

        internal void CloseAll()
        {
            while (owned.Count > 0) owned[owned.Count - 1].Dispose();
        }

        public void Dispose()
        {
            if (disposed) return; disposed = true;
            CloseAll();
            host.Simulation.Flush(); samples.Clear(); bodyCandidates.Clear();
        }
    }
}
