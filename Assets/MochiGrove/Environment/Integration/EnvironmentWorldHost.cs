using System;
using System.Collections.Generic;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.World.Runtime;
using Unity.Profiling;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    public sealed class EnvironmentWorldHost : MonoBehaviour, IDisposable
    {
        [SerializeField] private EnvironmentalSimulationProfile simulationProfile;
        [SerializeField] private TerrainMaterialBinding terrainMapping;
        [SerializeField] private ProjectileThermalBinding[] projectileInfluences = Array.Empty<ProjectileThermalBinding>();
        [SerializeField, Min(1)] private int maximumBodies = 512;
        [SerializeField] private LayerMask occlusionMask = ~0;
        [SerializeField] private Transform sceneContent;
        [SerializeField] private EnvironmentThermalEmitter[] emitters = Array.Empty<EnvironmentThermalEmitter>();
        [SerializeField] private EnvironmentDamagePolicy[] damagePolicies = Array.Empty<EnvironmentDamagePolicy>();
        private WorldStreamer streamer;
        private SimulationClock clock;
        private ThermalWorld domain;
        private EnvironmentBodyRegistry bodies;
        private EnvironmentTerrainProvider terrain;
        private EnvironmentContactGraph contacts;
        private EnvironmentInfluenceRouter influences;
        private EnvironmentProjectileObserverFactory projectileObservers;
        private int solveInterval;
        private EnvironmentGrid grid;
        private bool ownsWorld, initialized, stepping;
        private WorldEnvironmentBinding ownership;
        private readonly List<WorldCellNotification> initialCells = new List<WorldCellNotification>();
        private static readonly ProfilerMarker StepMarker = new ProfilerMarker("MochiGrove.Environment.Step");
        private static readonly ProfilerMarker PoseMarker = new ProfilerMarker("MochiGrove.Environment.BodyPoses");
        private static readonly ProfilerMarker ContactMarker = new ProfilerMarker("MochiGrove.Environment.Contacts");
        private static readonly ProfilerMarker AirMarker = new ProfilerMarker("MochiGrove.Environment.AirOccupancy");
        public long TotalStepAllocatedBytes { get; private set; }
        public ThermalWorld Simulation => domain;
        public EnvironmentGrid Grid => grid;
        public string LastError { get; private set; }
        public string LastPreparationError { get; internal set; }
        public bool Ready => initialized && LastError == null;
        public bool CanResetWorld => Ready && ownsWorld;
        public int BodyCount => bodies?.Count ?? 0;
        public int SurfacePageCount => terrain?.SurfacePageCount ?? 0;
        public int AirPageCount => terrain?.AirPageCount ?? 0;
        public bool CalibrationDataOnly => terrainMapping != null && terrainMapping.CalibrationDataOnly;
        public event Action<long> BeforeThermalStep;
        public IThermalInfluenceSink Influences => influences;
        public IProjectileObserverFactory ProjectileObservers => Ready && projectileObservers != null ? projectileObservers : throw new InvalidOperationException("Explicit projectile/environment mappings are required for this actor host.");
        internal EnvironmentBodyRegistry Bodies => bodies;
        internal EnvironmentTerrainProvider Terrain => terrain;
        internal SimulationClock Clock => clock;
        internal LayerMask OcclusionMask => occlusionMask;
        internal EnvironmentalSimulationProfile Profile => simulationProfile;
        internal void SynchronizeGeometry() { if (!stepping) bodies.UpdatePoses(); }

        public void Initialize(WorldStreamer owner, SimulationClock hostClock, bool ownsWorldState)
        {
            if (initialized) throw new InvalidOperationException("Environment world already initialized.");
            if (owner == null || hostClock == null || simulationProfile == null || terrainMapping == null)
                throw new InvalidOperationException("Explicit world/clock/material/profile bindings required.");
            var configuration = simulationProfile.Snapshot(); terrainMapping.Validate();
            double spacing = owner.Definition.SampleSpacing * 0.5;
            if (Math.Abs(simulationProfile.Spacing - spacing) > 0.0001)
                throw new InvalidOperationException("Environment profile spacing disagrees with the approved half-terrain-sample grid.");
            ownership = owner.GetComponent<WorldEnvironmentBinding>();
            if (ownership == null) ownership = owner.gameObject.AddComponent<WorldEnvironmentBinding>();
            ownership.Claim(this);
            streamer = owner; clock = hostClock; ownsWorld = ownsWorldState;
            grid = new EnvironmentGrid(spacing, -owner.Definition.WorldSize * 0.5, -owner.Definition.WorldSize * 0.5, (owner.Definition.CellResolution - 1) * 2);
            domain = new ThermalWorld(configuration, clock.Tick); bodies = new EnvironmentBodyRegistry(domain, grid, maximumBodies);
            terrain = new EnvironmentTerrainProvider(domain, grid, terrainMapping, simulationProfile, bodies, message => Fail(new InvalidOperationException(message)));
            contacts = new EnvironmentContactGraph(this); solveInterval = configuration.SolveEveryTicks;
            initialized = true; LastError = null;
            influences = new EnvironmentInfluenceRouter(this);
            if (projectileInfluences != null && projectileInfluences.Length > 0) projectileObservers = new EnvironmentProjectileObserverFactory(this, projectileInfluences);
            streamer.CellReady += CellReady; streamer.CellUnloading += CellUnloading;
            streamer.CopyReadyCells(initialCells);
            foreach (var notice in initialCells) CellReady(notice);
            initialCells.Clear();
            if (sceneContent != null)
            { EnvironmentCoverage.ValidateMatterHierarchy(sceneContent); bodies.BindHierarchy(sceneContent, new Guid("11401140-1140-1140-1140-114011401140"), false); }
        }
        private void CellReady(WorldCellNotification notice)
        {
            if (!initialized) return;
            try
            {
                EnvironmentCoverage.ValidateMatterHierarchy(notice.Cell.transform); terrain.Attach(notice.Cell);
                var scope = new Guid(notice.Coordinate.x + 1, (short)(notice.Coordinate.y + 1), 0x114, new byte[8]);
                bodies.BindHierarchy(notice.Cell.transform, scope, true);
            }
            catch (Exception error) { Fail(error); }
        }
        private void CellUnloading(WorldCellNotification notice)
        {
            if (!initialized) return;
            try { bodies.SceneUnloading(notice.Cell.gameObject.scene.handle.GetRawData()); terrain.Detach(notice.Cell); }
            catch (Exception error) { Fail(error); }
        }
        public void BindHierarchy(Transform root, Guid spawnScope)
        {
            RequireReady();
            try { EnvironmentCoverage.ValidateMatterHierarchy(root); bodies.BindHierarchy(root, spawnScope, false); }
            catch (Exception error) { Fail(error); throw; }
        }
        public void Step(long hostTick)
        {
            if (!Ready) return;
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            using (StepMarker.Auto())
            {
                try
                {
                    using (PoseMarker.Auto()) bodies.UpdatePoses(); stepping = true;
                    while (domain.Tick < hostTick)
                    {
                        long next = domain.Tick + 1;
                        BeforeThermalStep?.Invoke(next);
                        foreach (var emitter in emitters) if (emitter != null) emitter.Step(next);
                        if (next % solveInterval == 0)
                        { using (AirMarker.Auto()) terrain.RefreshAirOccupancy(); using (ContactMarker.Auto()) contacts.Refresh(); }
                        domain.Step(next);
                        foreach (var policy in damagePolicies) if (policy != null) policy.Step(next);
                    }
                }
                catch (Exception error) { Fail(error); }
                finally { stepping = false; TotalStepAllocatedBytes += GC.GetAllocatedBytesForCurrentThread() - allocated; }
            }
        }
        public bool TryReadSurface(Vector3 position, out ThermalSnapshot snapshot)
        {
            snapshot = default; if (!Ready) return false;
            return domain.TryRead(EnvironmentKey.Surface(grid.X(position.x), grid.Z(position.z)), out snapshot);
        }
        public bool TryReadAir(Vector3 position, out ThermalSnapshot snapshot)
        {
            snapshot = default; if (!Ready) return false;
            return domain.TryRead(EnvironmentKey.Air(grid.X(position.x), grid.Y(position.y), grid.Z(position.z)), out snapshot);
        }
        public bool TryReadBody(EnvironmentBody body, out ThermalSnapshot snapshot)
        { snapshot = default; return Ready && bodies.TryKey(body, out var key) && domain.TryRead(key, out snapshot); }
        // Explicit preparation command. Observation methods never allocate authoritative samples.
        public void PrepareArea(Bounds area)
        {
            RequireReady();
            if (!ThermalVolume.Finite(area.center) || !ThermalVolume.Finite(area.size) || area.size.x > 100 || area.size.y > 100 || area.size.z > 100)
                throw new ArgumentException("Environment preparation must be bounded (<=100m span).");
            for (int z = grid.Z(area.min.z); z <= grid.Z(area.max.z); ++z)
                for (int x = grid.X(area.min.x); x <= grid.X(area.max.x); ++x)
                {
                    terrain.Surface(x, z, out _);
                    for (int y = grid.Y(area.min.y); y <= grid.Y(area.max.y); ++y) terrain.Air(x, y, z, out _);
                }
        }
        public void ResetOwnedWorld()
        {
            RequireReady(); if (!ownsWorld) throw new InvalidOperationException("Borrowed environmental worlds cannot be reset by this host.");
            domain.ResetWorld();
        }
        internal bool TrySample(EnvironmentKey key, out EnvironmentSample sample) => key.Kind == EnvironmentKind.Body ? bodies.TrySample(key, out sample) : terrain.TrySample(key, out sample);
        internal void RequireReady() { if (!Ready) throw new InvalidOperationException(LastError ?? "Environment world is not initialized."); }
        private void Fail(Exception error) { LastError = error.Message; Debug.LogError("[Environment] " + error.Message, this); }
        public void Dispose()
        {
            if (!initialized) return; initialized = false;
            BeforeThermalStep = null;
            projectileObservers?.Dispose(); projectileObservers = null;
            influences?.Dispose(); influences = null;
            if (streamer != null) { streamer.CellReady -= CellReady; streamer.CellUnloading -= CellUnloading; }
            contacts?.Dispose(); terrain?.Dispose(); bodies?.Dispose(); domain?.Dispose();
            if (ownership != null) ownership.Release(this); ownership = null;
            terrain = null; bodies = null; domain = null; clock = null; streamer = null; contacts = null; initialCells.Clear();
        }
        private void OnDisable() => Dispose();
    }
}
