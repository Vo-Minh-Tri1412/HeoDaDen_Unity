using System;
using System.Collections.Generic;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using MochiGrove.World.Runtime;
using Unity.Profiling;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    public sealed class EnvironmentWorldHost : MonoBehaviour, IDisposable, IWorldMatterActivator, IWorldWindSource
    {
        [SerializeField] private EnvironmentalSimulationProfile simulationProfile;
        [SerializeField] private TerrainMaterialBinding terrainMapping;
        [SerializeField] private ProjectileThermalBinding[] projectileInfluences = Array.Empty<ProjectileThermalBinding>();
        [SerializeField] private ThermalSupportTile[] phaseSurfaces = Array.Empty<ThermalSupportTile>();
        [SerializeField] private GameObject steamEffectPrefab;
        [SerializeField] private GameObject burningEffectPrefab;
        [SerializeField] private ThermalSourceProfile grassFireHeat;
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
        internal LocalHeatField LocalHeat { get; private set; }
        private EnvironmentInfluenceRouter influences;
        private EnvironmentProjectileObserverFactory projectileObservers;
        private LocalIllumination illumination;
        private DynamicMatterPool dynamicMatter;
        private ReactiveVfxPool vfxPool;
        private ReactiveMatterActivator matterActivator;
        private SurfaceStateField surfaceField;
        private readonly List<ThermalSupportTile> dynamicPhaseSurfaces = new();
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
        public long TotalIntegratedInfluenceSamples => influences?.IntegratedSamples ?? 0;
        public ThermalWorld Simulation => domain;
        public bool UsesLocalHeat => LocalHeat != null;
        public bool UsesFirePresentation { get; private set; }
        public WorldWind Wind { get; private set; }

        public void BindWind(WorldWind wind, Func<Vector3, Vector3, float> spread)
        {
            Wind = wind;
            WindSpreadFactor = spread;
        }

        internal Func<Vector3, Vector3, float> WindSpreadFactor { get; private set; }

        public void ReadActiveFires(List<FireSourceSnapshot> active)
        {
            active.Clear();
            if (Ready) LocalHeat?.CopyActiveFires(active);
        }

        internal double IgnitionTemperature(EnvironmentKey key, in ThermalSnapshot sample)
        {
            if (WindSpreadFactor == null || !Bodies.TryBinding(key, out var binding))
                return sample.TemperatureCelsius;
            return sample.TemperatureCelsius + LocalHeat.IgnitionDelta(binding);
        }

        public void EnableFirePresentation() => UsesFirePresentation = true;

        public void ReadFirePresentation(List<FireSourceSnapshot> active, List<FireReaction> reactions)
        {
            active.Clear();
            reactions.Clear();
            if (Ready && UsesFirePresentation)
                LocalHeat?.CopyFirePresentation(active, reactions);
        }

        public bool FireRegionActive(Vector3 point) => Ready && LocalHeat?.ActiveAt(point) == true;

        internal void RecordFireReaction(Vector3 position, float intensity, bool snowMelt = false)
        {
            if (UsesFirePresentation) LocalHeat?.RecordFireReaction(position, intensity, snowMelt);
        }

        public static void SetFireFuel(IThermalInfluence influence, float fraction)
        {
            if (influence is ThermalInfluence { LocalSource: { } source })
                source.FireFuel = Mathf.Clamp01(fraction);
        }
        public long LocalHeatSample => domain == null ? -1 : domain.Tick / solveInterval;
        public double HeatDeltaAt(Vector3 point, Component excludedEmitter = null) =>
            Ready && ThermalVolume.Finite(point) ? LocalHeat?.DeltaAt(point, excludedEmitter) ?? 0 : 0;

        public void SetCreatureFire(Component emitter, Vector3 position, float extent, bool burning)
        {
            if (LocalHeat == null || !emitter) return;
            ThermalSourceSnapshot? profile = burning && grassFireHeat
                ? grassFireHeat.Snapshot().ForFireSize(extent) : null;
            LocalHeat.SetCreatureFire(emitter, position, profile);
        }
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
        internal event Action<double> AfterThermalSolve;
        public IThermalInfluenceSink Influences => influences;
        public IProjectileObserverFactory ProjectileObservers => Ready && projectileObservers != null ? projectileObservers : throw new InvalidOperationException("Initialize the environmental world before requesting projectile influence.");
        public bool ProjectileExtractsHeat(string abilityId) => Ready && projectileObservers?.ExtractsHeat(abilityId) == true;
        public float VisibilityMultiplier(Vector3 position) => illumination?.Read(position, occlusionMask) ?? 1;

        internal void StampLight(Vector3 position, float radius, float strength, float seconds) =>
            illumination.Stamp(position, radius, strength, domain.Tick + Mathf.CeilToInt(seconds * SimulationClock.TicksPerSecond));
        internal DynamicMatterPool DynamicMatter => dynamicMatter;
        public ReactiveVfxPool VfxPool => vfxPool;
        public ReactiveMatterActivator MatterActivator => matterActivator;
        public SurfaceStateField SurfaceField => surfaceField;
        public void ActivateMatter(Bounds footprint) => matterActivator?.ActivateMatter(footprint);
        internal void ActivateMatter(ReactiveMatter matter) => matterActivator?.ActivateSingle(matter);
        public void SetFocusTarget(Transform target) => surfaceField?.SetFocus(target);
        public void SetVfxCapacity(int cap) => vfxPool?.SetCapacity(cap);
        public bool TrySampleSurfaceProfile(Vector3 position, out ReactiveMaterialProfile profile)
        {
            profile = null;
            return Ready && terrain != null && terrain.TryPeekSurfaceProfile(position, out profile);
        }
        public bool TrySampleBiomeGrassWeights(Vector3 position, out float grassWeight, out float snowWeight)
        {
            grassWeight = 0f;
            snowWeight = 0f;
            return Ready && terrain != null && terrain.TryPeekBiomeGrassAndSnow(position, out grassWeight, out snowWeight);
        }
        public float ForestCoverage(Vector3 position) =>
            Ready && terrain != null && terrain.TryPeekBiome(position, out _, out _, out var forest) ? forest : 0;
        internal void ConfigureMatterPersistence(Func<Guid, WorldObjectChange> lookup, Action<ReactiveMatter, MatterState> onStateChanged) =>
            matterActivator?.SetPersistenceHooks(lookup, onStateChanged);
        public void RegisterPhaseSurface(ThermalSupportTile surface)
        {
            if (!Ready || !surface) return;
            surface.Bind(this, Guid.NewGuid());
            if (!dynamicPhaseSurfaces.Contains(surface)) dynamicPhaseSurfaces.Add(surface);
        }
        public void UnregisterPhaseSurface(ThermalSupportTile surface)
        {
            if (surface) dynamicPhaseSurfaces.Remove(surface);
        }
        internal EnvironmentBodyRegistry Bodies => bodies;
        internal EnvironmentTerrainProvider Terrain => terrain;
        internal SimulationClock Clock => clock;
        internal LayerMask OcclusionMask => occlusionMask;
        internal EnvironmentalSimulationProfile Profile => simulationProfile;
        internal ThermalSourceProfile DefaultFireHeat => grassFireHeat;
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
            domain = new ThermalWorld(configuration, clock.Tick, simulationProfile.UseLocalHeat); bodies = new EnvironmentBodyRegistry(domain, grid, maximumBodies);
            terrain = new EnvironmentTerrainProvider(domain, grid, terrainMapping, simulationProfile, bodies, message => Fail(new InvalidOperationException(message)));
            if (simulationProfile.UseLocalHeat) LocalHeat = new LocalHeatField(this);
            else contacts = new EnvironmentContactGraph(this);
            solveInterval = configuration.SolveEveryTicks;
            initialized = true; LastError = null;
            influences = new EnvironmentInfluenceRouter(this);
            projectileObservers = new EnvironmentProjectileObserverFactory(this, projectileInfluences);
            illumination = new LocalIllumination(transform);
            dynamicMatter = new DynamicMatterPool(this);
            vfxPool = new ReactiveVfxPool(transform);
            matterActivator = new ReactiveMatterActivator(this, vfxPool, maximumBodies);
            surfaceField = new SurfaceStateField(this, vfxPool, steamEffectPrefab, burningEffectPrefab, grassFireHeat);
            streamer.CellReady += CellReady; streamer.CellUnloading += CellUnloading;
            streamer.CopyReadyCells(initialCells);
            foreach (var notice in initialCells) CellReady(notice);
            initialCells.Clear();
            foreach (var surface in phaseSurfaces)
                if (surface) surface.Bind(this, Guid.NewGuid());
            if (sceneContent != null)
                BindMatter(sceneContent, new Guid("11401140-1140-1140-1140-114011401140"), false);
        }
        private void CellReady(WorldCellNotification notice)
        {
            if (!initialized) return;
            try
            {
                terrain.Attach(notice.Cell);
                var scope = new Guid(notice.Coordinate.x + 1, (short)(notice.Coordinate.y + 1), 0x114, new byte[8]);
                BindMatter(notice.Cell.transform, scope, true);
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
            try { BindMatter(root, spawnScope, false); }
            catch (Exception error) { Fail(error); throw; }
        }
        public void BindRestoredBody(EnvironmentBody body, Guid spawnScope, double celsius, double liquidFraction, double? ambientCelsius = null)
        {
            RequireReady();
            if (!body || body.Persistent || spawnScope == Guid.Empty) throw new ArgumentException("A spawned body instance and its stable scope are required.");
            EnvironmentCoverage.ValidateMatterHierarchy(body.transform);
            bodies.BindRestoredBody(body, spawnScope, celsius, liquidFraction, ambientCelsius);
            if (body.TryGetComponent<CombustibleBody>(out var fuel)) fuel.Bind(this);
        }

        private void BindMatter(Transform root, Guid scope, bool sceneOwned)
        {
            EnvironmentCoverage.ValidateMatterHierarchy(root);
            bodies.BindHierarchy(root, scope, sceneOwned);
            foreach (var fuel in root.GetComponentsInChildren<CombustibleBody>(true))
                fuel.Bind(this);
        }
        public void Step(long hostTick)
        {
            if (!Ready) return;
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            using (StepMarker.Auto())
            {
                try
                {
                    if (!UsesLocalHeat) using (PoseMarker.Auto()) bodies.UpdatePoses();
                    stepping = true;
                    while (domain.Tick < hostTick)
                    {
                        long next = domain.Tick + 1;
                        illumination.Expire(next);
                        BeforeThermalStep?.Invoke(next);
                        foreach (var emitter in emitters) if (emitter != null) emitter.Step(next);
                        bool solve = next % solveInterval == 0;
                        double solvedSeconds = solveInterval / (double)SimulationClock.TicksPerSecond;
                        if (solve && !UsesLocalHeat)
                        {
                            using (AirMarker.Auto()) terrain.RefreshAirOccupancy();
                            using (ContactMarker.Auto()) contacts.Refresh();
                        }
                        domain.Step(next);
                        if (UsesLocalHeat)
                        {
                            LocalHeat.Expire(next);
                            if (solve)
                            {
                                using (PoseMarker.Auto()) bodies.UpdatePoses();
                                LocalHeat.StepBodies(solvedSeconds);
                            }
                        }
                        foreach (var policy in damagePolicies) if (policy != null) policy.Step(next);
                        if (solve)
                        {
                            foreach (var surface in phaseSurfaces) if (surface) surface.ReadPhase(this);
                            for (int i = dynamicPhaseSurfaces.Count - 1; i >= 0; i--)
                            {
                                var surface = dynamicPhaseSurfaces[i];
                                if (surface) surface.ReadPhase(this);
                                else dynamicPhaseSurfaces.RemoveAt(i);
                            }
                            AfterThermalSolve?.Invoke(solvedSeconds);
                            matterActivator?.Step(solvedSeconds);
                            surfaceField?.Step(solvedSeconds);
                        }
                    }
                }
                catch (Exception error) { Fail(error); }
                finally { stepping = false; TotalStepAllocatedBytes += GC.GetAllocatedBytesForCurrentThread() - allocated; }
            }
        }
        public bool TryReadSurface(Vector3 position, out ThermalSnapshot snapshot)
        {
            snapshot = default; if (!Ready) return false;
            var key = EnvironmentKey.Surface(grid.X(position.x), grid.Z(position.z));
            return UsesLocalHeat ? TryReadLocalSurface(key, position, out snapshot, out _) :
                domain.TryRead(key, out snapshot);
        }

        internal bool TryReadLocalSurface(EnvironmentKey key, Vector3 position, out ThermalSnapshot snapshot,
            out ReactiveMaterialProfile material)
        {
            snapshot = default;
            material = null;
            if (!terrain.Height(position.x, position.z, out float height)) return false;
            position.y = height + .02f;
            var region = grid.Region(key.X, key.Z);
            double ambient = simulationProfile.AmbientCelsius;
            if (terrain.TryPeekSurfaceProfile(position, out material) && material.CanMelt)
                ambient = Math.Min(ambient, material.MeltAboveCelsius - 2);
            return ReadLocalPoint(key, region, position, ambient, out snapshot);
        }
        public bool TryReadAir(Vector3 position, out ThermalSnapshot snapshot)
        {
            snapshot = default; if (!Ready) return false;
            var key = EnvironmentKey.Air(grid.X(position.x), grid.Y(position.y), grid.Z(position.z));
            return UsesLocalHeat
                ? ReadLocalPoint(key, grid.Region(key.X, key.Z), position, simulationProfile.AmbientCelsius, out snapshot)
                : domain.TryRead(key, out snapshot);
        }
        private bool ReadLocalPoint(EnvironmentKey key, EnvironmentRegion region, Vector3 point,
            double ambient, out ThermalSnapshot snapshot)
        {
            snapshot = default;
            if (!domain.RegionActive(region)) return false;
            double celsius = Math.Max(ThermalMaterial.AbsoluteZeroC, ambient + LocalHeat.DeltaAt(point));
            snapshot = ThermalSnapshot.LocalPoint(key, region, celsius, domain.Generation);
            return true;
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

        internal void PrepareSweptPath(IReadOnlyList<Vector3> path, float radius)
        {
            RequireReady();
            if (path == null || path.Count == 0) return;
            float r = Mathf.Clamp(radius, 0.5f, 16f);
            float step = Mathf.Max(0.75f, (float)grid.Spacing * 0.9f);
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 segStart = path[i];
                Vector3 segEnd = i + 1 < path.Count ? path[i + 1] : segStart;
                float dist = Vector3.Distance(segStart, segEnd);
                int steps = i + 1 < path.Count ? Mathf.Max(1, Mathf.CeilToInt(dist / step)) : 1;
                for (int s = 0; s < steps; s++)
                {
                    Vector3 p = i + 1 < path.Count ? Vector3.Lerp(segStart, segEnd, (s + 0.5f) / steps) : segStart;
                    if (!ThermalVolume.Finite(p)) continue;
                    int x0 = grid.X(p.x - r), x1 = grid.X(p.x + r);
                    int y0 = grid.Y(p.y - r), y1 = grid.Y(p.y + r);
                    int z0 = grid.Z(p.z - r), z1 = grid.Z(p.z + r);
                    for (int z = z0; z <= z1; ++z)
                        for (int x = x0; x <= x1; ++x)
                        {
                            terrain.Surface(x, z, out _);
                            for (int y = y0; y <= y1; ++y) terrain.Air(x, y, z, out _);
                        }
                }
            }
        }
        public void ResetOwnedWorld()
        {
            RequireReady(); if (!ownsWorld) throw new InvalidOperationException("Borrowed environmental worlds cannot be reset by this host.");
            domain.ResetWorld();
            if (LocalHeat == null) return;
            influences.CloseAll();
            LocalHeat.Clear();
        }
        internal bool TrySample(EnvironmentKey key, out EnvironmentSample sample) => key.Kind == EnvironmentKind.Body ? bodies.TrySample(key, out sample) : terrain.TrySample(key, out sample);
        internal void RequireReady() { if (!Ready) throw new InvalidOperationException(LastError ?? "Environment world is not initialized."); }
        private void Fail(Exception error) { LastError = error.Message; Debug.LogError("[Environment] " + error.Message, this); }
        public void Dispose()
        {
            if (!initialized) return; initialized = false;
            BeforeThermalStep = null;
            AfterThermalSolve = null;
            BindWind(null, null);
            dynamicMatter?.Dispose();
            dynamicMatter = null;
            matterActivator?.Dispose();
            matterActivator = null;
            surfaceField?.Dispose();
            surfaceField = null;
            vfxPool?.Dispose();
            vfxPool = null;
            dynamicPhaseSurfaces.Clear();
            illumination?.Dispose();
            illumination = null;
            projectileObservers?.Dispose(); projectileObservers = null;
            influences?.Dispose(); influences = null;
            if (streamer != null) { streamer.CellReady -= CellReady; streamer.CellUnloading -= CellUnloading; }
            LocalHeat?.Clear();
            LocalHeat = null;
            contacts?.Dispose(); terrain?.Dispose(); bodies?.Dispose(); domain?.Dispose();
            if (ownership != null) ownership.Release(this); ownership = null;
            terrain = null; bodies = null; domain = null; clock = null; streamer = null; contacts = null; initialCells.Clear();
        }
        private void OnDisable() => Dispose();
    }
}
