using System;
using System.Collections.Generic;
using MochiGrove.Environment.Runtime;
using MochiGrove.World.Runtime;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    internal sealed class EnvironmentTerrainProvider : IDisposable
    {
        private readonly ThermalWorld world;
        private readonly EnvironmentGrid grid;
        private readonly Dictionary<string, ThermalMaterial> materials;
        private readonly Dictionary<string, ReactiveMaterialProfile> surfaceProfiles;
        private readonly ThermalMixture air;
        private readonly TerrainMaterialRegion[] overrides;
        private readonly EnvironmentBodyRegistry bodies;
        private readonly Action<string> invalidated;
        private bool geometryInvalid;
        private readonly float baseline, thickness;
        private readonly Dictionary<EnvironmentRegion, WorldCell> ready = new Dictionary<EnvironmentRegion, WorldCell>();
        private readonly Dictionary<EnvironmentPageKey, SurfacePage> surfaces = new Dictionary<EnvironmentPageKey, SurfacePage>();
        private readonly Dictionary<EnvironmentPageKey, AirPage> atmosphere = new Dictionary<EnvironmentPageKey, AirPage>();
        private readonly HashSet<EnvironmentKey> dirtyAir = new HashSet<EnvironmentKey>();
        private readonly HashSet<TerrainCollider> terrainColliders = new HashSet<TerrainCollider>();
        private readonly Dictionary<EnvironmentPageKey, float> heightVertices = new Dictionary<EnvironmentPageKey, float>();
        internal EnvironmentGrid Grid => grid;
        internal int SurfacePageCount => surfaces.Count;
        internal int AirPageCount => atmosphere.Count;
        internal long GeometryRevision { get; private set; }
        internal EnvironmentTerrainProvider(ThermalWorld owner, EnvironmentGrid coordinates, TerrainMaterialBinding mapping,
            EnvironmentalSimulationProfile profile, EnvironmentBodyRegistry bodyOwner, Action<string> onInvalidated)
        {
            world = owner; grid = coordinates; materials = mapping.Snapshot(); surfaceProfiles = mapping.SurfaceProfileSnapshot(); air = mapping.AirSnapshot();
            overrides = mapping.OverrideSnapshot();
            invalidated = onInvalidated;
            baseline = profile.AmbientCelsius; thickness = profile.SurfaceThickness; bodies = bodyOwner;
            if (!profile.UseLocalHeat) bodies.OccupancyChanged += MarkAirDirty;
            TerrainCallbacks.heightmapChanged += HeightChanged; TerrainCallbacks.textureChanged += TextureChanged;
        }
        private void HeightChanged(Terrain terrain, RectInt region, bool synched) => Invalidate(terrain, "heightmap");
        private void TextureChanged(Terrain terrain, string texture, RectInt region, bool synched)
        { if (texture == TerrainData.AlphamapTextureName || texture == TerrainData.HolesTextureName) Invalidate(terrain, texture); }
        private void Invalidate(Terrain terrain, string change)
        {
            if (geometryInvalid) return;
            foreach (var pair in ready) if (pair.Value != null && pair.Value.Terrain == terrain)
            {
                geometryInvalid = true;
                invalidated?.Invoke("Bound terrain " + change + " changed. Simulation stopped; cached thermal state retained. Recreate the world from validated authored geometry; Reset World only resets heat.");
                return;
            }
        }
        internal void Attach(WorldCell cell)
        {
            var region = new EnvironmentRegion(cell.Coordinate.x, cell.Coordinate.y);
            if (ready.TryGetValue(region, out var current) && current == cell) return;
            if (!cell.CollisionReady || cell.SurfaceIds == null || cell.SurfaceIds.Length != cell.Terrain.terrainData.alphamapLayers)
                throw new InvalidOperationException("Physical terrain requires a ready cell with an explicit SurfaceId for every paint layer.");
            foreach (string id in cell.SurfaceIds) if (!materials.ContainsKey(id)) throw new InvalidOperationException("Missing physical terrain mapping: " + id);
            world.AttachRegion(region); ready[region] = cell;
            terrainColliders.Add(cell.Collider); heightVertices.Clear();
            ++GeometryRevision;
        }
        internal void Detach(WorldCell cell)
        {
            var region = new EnvironmentRegion(cell.Coordinate.x, cell.Coordinate.y);
            if (!ready.TryGetValue(region, out var current) || current != cell) return;
            world.DetachRegion(region); ready.Remove(region);
            terrainColliders.Remove(cell.Collider); heightVertices.Clear();
            ++GeometryRevision;
        }
        internal bool Height(float x, float z, out float height)
        {
            var region = grid.Region(grid.X(x), grid.Z(z)); height = 0;
            if (!ready.TryGetValue(region, out var cell) || cell == null) return false;
            var terrain = cell.Terrain;
            height = terrain.SampleHeight(new Vector3(x, 0, z)) + terrain.transform.position.y; return true;
        }
        internal bool IsAir(Vector3 point) => Height(point.x, point.z, out float ground) && point.y > ground + 0.001f && !bodies.Occupies(point);
        internal bool OwnsTerrain(Collider collider) => collider is TerrainCollider terrain && terrainColliders.Contains(terrain);
        // Heightfields interpolate within their vertex extrema. Covering vertices, plus two
        // 16-bit height steps, give a conservative ceiling for ruling OUT terrain intersections.
        internal bool TryGroundCeiling(Bounds area, out float maximum)
        {
            maximum = float.NegativeInfinity;
            var first = grid.Region(grid.X(area.min.x), grid.Z(area.min.z));
            var last = grid.Region(grid.X(area.max.x), grid.Z(area.max.z));
            for (int z = first.Z; z <= last.Z; ++z) for (int x = first.X; x <= last.X; ++x)
            {
                if (!ready.TryGetValue(new EnvironmentRegion(x, z), out var cell) || cell == null) return false;
                var data = cell.Terrain.terrainData; var origin = cell.Terrain.transform.position; int intervals = data.heightmapResolution - 1;
                int x0 = Mathf.Clamp(Mathf.FloorToInt((area.min.x - origin.x) / data.size.x * intervals), 0, intervals);
                int x1 = Mathf.Clamp(Mathf.CeilToInt((area.max.x - origin.x) / data.size.x * intervals), 0, intervals);
                int z0 = Mathf.Clamp(Mathf.FloorToInt((area.min.z - origin.z) / data.size.z * intervals), 0, intervals);
                int z1 = Mathf.Clamp(Mathf.CeilToInt((area.max.z - origin.z) / data.size.z * intervals), 0, intervals);
                for (int iz = z0; iz <= z1; ++iz) for (int ix = x0; ix <= x1; ++ix)
                {
                    var key = new EnvironmentPageKey(x * intervals + ix, 0, z * intervals + iz);
                    if (!heightVertices.TryGetValue(key, out float height))
                    {
                        // Only derived geometry is evicted; authoritative heat state is never removed.
                        if (heightVertices.Count >= 8192) heightVertices.Clear();
                        height = origin.y + data.GetHeight(ix, iz); heightVertices.Add(key, height);
                    }
                    maximum = Mathf.Max(maximum, height + data.size.y * (2f / 65535));
                }
            }
            return float.IsFinite(maximum);
        }
        internal bool Surface(int x, int z, out EnvironmentSample sample)
        {
            sample = default; var region = grid.Region(x, z);
            if (!ready.TryGetValue(region, out var cell)) return false;
            var key = new EnvironmentPageKey(EnvironmentGrid.FloorDivide(x, SurfacePage.Width), 0, EnvironmentGrid.FloorDivide(z, SurfacePage.Width));
            if (!surfaces.TryGetValue(key, out var page)) { page = BuildSurfacePage(key, cell); surfaces.Add(key, page); }
            int index = (z - key.Z * SurfacePage.Width) * SurfacePage.Width + x - key.X * SurfacePage.Width;
            var id = EnvironmentKey.Surface(x, z);
            if (!page.Registered[index])
            {
                Require(world.Register(id, region, page.Materials[index], page.Volumes[index].CubicMetres, baseline)); page.Registered[index] = true;
            }
            sample = new EnvironmentSample(id, page.Volumes[index], page.Materials[index]); return true;
        }
        private SurfacePage BuildSurfacePage(EnvironmentPageKey pageKey, WorldCell cell)
        {
            var page = new SurfacePage(); var terrain = cell.Terrain; var data = terrain.terrainData;
            Vector3 origin = terrain.transform.position, size = data.size;
            int x0 = pageKey.X * SurfacePage.Width, z0 = pageKey.Z * SurfacePage.Width;
            Vector3 first = grid.SurfaceCentre(x0, 0, z0), last = grid.SurfaceCentre(x0 + SurfacePage.Width - 1, 0, z0 + SurfacePage.Width - 1);
            int ax = Mathf.Clamp(Mathf.FloorToInt((first.x - origin.x) / size.x * (data.alphamapWidth - 1)), 0, data.alphamapWidth - 1);
            int az = Mathf.Clamp(Mathf.FloorToInt((first.z - origin.z) / size.z * (data.alphamapHeight - 1)), 0, data.alphamapHeight - 1);
            int bx = Mathf.Clamp(Mathf.CeilToInt((last.x - origin.x) / size.x * (data.alphamapWidth - 1)), ax, data.alphamapWidth - 1);
            int bz = Mathf.Clamp(Mathf.CeilToInt((last.z - origin.z) / size.z * (data.alphamapHeight - 1)), az, data.alphamapHeight - 1);
            float[,,] weights = data.GetAlphamaps(ax, az, bx - ax + 1, bz - az + 1);
            var definitions = new ThermalMaterial[cell.SurfaceIds.Length];
            for (int i = 0; i < definitions.Length; ++i) definitions[i] = materials[cell.SurfaceIds[i]];
            for (int z = 0; z < SurfacePage.Width; ++z) for (int x = 0; x < SurfacePage.Width; ++x)
            {
                int index = z * SurfacePage.Width + x; Vector3 point = grid.SurfaceCentre(x0 + x, 0, z0 + z);
                float sx = Mathf.Clamp((point.x - origin.x) / size.x * (data.alphamapWidth - 1) - ax, 0, bx - ax);
                float sz = Mathf.Clamp((point.z - origin.z) / size.z * (data.alphamapHeight - 1) - az, 0, bz - az);
                int ix = Mathf.FloorToInt(sx), iz = Mathf.FloorToInt(sz), nx = Math.Min(ix + 1, bx - ax), nz = Math.Min(iz + 1, bz - az);
                var fractions = new double[definitions.Length];
                double bestFraction = -1;
                ReactiveMaterialProfile dominantProfile = null;
                for (int i = 0; i < fractions.Length; ++i)
                {
                    double f = Mathf.Lerp(Mathf.Lerp(weights[iz, ix, i], weights[iz, nx, i], sx - ix), Mathf.Lerp(weights[nz, ix, i], weights[nz, nx, i], sx - ix), sz - iz);
                    fractions[i] = f;
                    if (f > bestFraction && surfaceProfiles.TryGetValue(cell.SurfaceIds[i], out var prof) && prof != null)
                    {
                        bestFraction = f;
                        dominantProfile = prof;
                    }
                }
                page.Materials[index] = new ThermalMixture(definitions, fractions);
                page.Profiles[index] = dominantProfile;
                foreach (var region in overrides) if (region.Contains(point)) { page.Materials[index] = region.Material; break; }
                point.y = terrain.SampleHeight(point) + origin.y; page.Heights[index] = point.y;
                page.Volumes[index] = ThermalVolume.Box(point - Vector3.up * (thickness * 0.5f), new Vector3((float)grid.Spacing * 0.5f, thickness * 0.5f, (float)grid.Spacing * 0.5f), Quaternion.identity);
            }
            return page;
        }
        internal bool Air(int x, int y, int z, out EnvironmentSample sample)
        {
            sample = default; var region = grid.Region(x, z); if (!ready.ContainsKey(region)) return false;
            var pageKey = new EnvironmentPageKey(EnvironmentGrid.FloorDivide(x, AirPage.Width), EnvironmentGrid.FloorDivide(y, AirPage.Width), EnvironmentGrid.FloorDivide(z, AirPage.Width));
            if (!atmosphere.TryGetValue(pageKey, out var page)) atmosphere.Add(pageKey, page = new AirPage());
            int index = ((y - pageKey.Y * AirPage.Width) * AirPage.Width + z - pageKey.Z * AirPage.Width) * AirPage.Width + x - pageKey.X * AirPage.Width;
            var key = EnvironmentKey.Air(x, y, z);
            if (!page.Registered[index])
            {
                var shape = ThermalVolume.Box(grid.AirCentre(x, y, z), Vector3.one * (float)(grid.Spacing * 0.5), Quaternion.identity);
                page.Volumes[index] = shape;
                double volume = FreeVolume(shape);
                if (volume <= 0) return false;
                Require(world.Register(key, region, air, volume, baseline)); page.Registered[index] = true;
            }
            if (!world.TryRead(key, out var state) || !state.Active || state.Volume <= 0) return false;
            sample = new EnvironmentSample(key, page.Volumes[index], air); return true;
        }
        private double FreeVolume(ThermalVolume shape)
        {
            float minimum = float.PositiveInfinity, maximum = float.NegativeInfinity;
            float inset = (float)grid.Spacing * 0.00001f;
            for (int corner = 0; corner < 4; ++corner)
            {
                float x = (corner & 1) == 0 ? shape.Bounds.min.x + inset : shape.Bounds.max.x - inset;
                float z = (corner & 2) == 0 ? shape.Bounds.min.z + inset : shape.Bounds.max.z - inset;
                if (!Height(x, z, out float height)) return 0;
                minimum = Mathf.Min(minimum, height); maximum = Mathf.Max(maximum, height);
            }
            // Grid cells align to half-heightmap intervals; extrema of the local heightfield patch
            // occur on its corners. Uniform empty/solid cells need no64point occupancy quadrature.
            if (shape.Bounds.max.y <= minimum) return 0;
            if (shape.Bounds.min.y > maximum + 0.001f && !bodies.MightOccupy(shape.Bounds)) return shape.CubicMetres;
            int free = 0; var min = shape.Bounds.min; var step = shape.Bounds.size / 4;
            for (int y = 0; y < 4; ++y) for (int z = 0; z < 4; ++z) for (int x = 0; x < 4; ++x)
                if (IsAir(min + Vector3.Scale(step, new Vector3(x + 0.5f, y + 0.5f, z + 0.5f)))) ++free;
            return shape.CubicMetres * free / 64;
        }
        private void MarkAirDirty(Bounds bounds)
        {
            int x0 = grid.X(bounds.min.x), x1 = grid.X(bounds.max.x), y0 = grid.Y(bounds.min.y), y1 = grid.Y(bounds.max.y), z0 = grid.Z(bounds.min.z), z1 = grid.Z(bounds.max.z);
            for (int y = y0; y <= y1; ++y) for (int z = z0; z <= z1; ++z) for (int x = x0; x <= x1; ++x)
            { var key = EnvironmentKey.Air(x, y, z); if (world.TryRead(key, out _)) dirtyAir.Add(key); }
        }
        internal void RefreshAirOccupancy()
        {
            foreach (var key in dirtyAir)
            {
                if (!world.RegionActive(grid.Region(key.X, key.Z))) continue;
                var shape = ThermalVolume.Box(grid.AirCentre(key.X, key.Y, key.Z), Vector3.one * (float)(grid.Spacing * 0.5), Quaternion.identity);
                world.ResizeAir(key, FreeVolume(shape), baseline);
            }
            dirtyAir.Clear();
        }
        internal bool TrySample(EnvironmentKey key, out EnvironmentSample sample)
        {
            if (key.Kind == EnvironmentKind.Surface) return Surface(key.X, key.Z, out sample);
            if (key.Kind == EnvironmentKind.Air) return Air(key.X, key.Y, key.Z, out sample);
            sample = default; return false;
        }
        internal bool TryDominantProfile(int x, int z, out ReactiveMaterialProfile profile)
        {
            profile = null;
            var key = new EnvironmentPageKey(EnvironmentGrid.FloorDivide(x, SurfacePage.Width), 0, EnvironmentGrid.FloorDivide(z, SurfacePage.Width));
            if (!surfaces.TryGetValue(key, out var page)) return false;
            int index = (z - key.Z * SurfacePage.Width) * SurfacePage.Width + x - key.X * SurfacePage.Width;
            profile = page.Profiles[index];
            return profile != null;
        }

        internal bool TryPeekSurfaceProfile(Vector3 worldPos, out ReactiveMaterialProfile profile)
        {
            profile = null;
            int gx = grid.X(worldPos.x);
            int gz = grid.Z(worldPos.z);
            if (TryDominantProfile(gx, gz, out profile)) return true;

            var region = grid.Region(gx, gz);
            if (!ready.TryGetValue(region, out var cell) || !cell || !cell.Terrain || !cell.Terrain.terrainData)
                return false;

            var terrain = cell.Terrain;
            var data = terrain.terrainData;
            Vector3 origin = terrain.transform.position;
            Vector3 size = data.size;
            if (size.x <= 0 || size.z <= 0 || data.alphamapWidth < 1 || data.alphamapHeight < 1) return false;

            int ax = Mathf.Clamp(Mathf.FloorToInt((worldPos.x - origin.x) / size.x * (data.alphamapWidth - 1)), 0, data.alphamapWidth - 1);
            int az = Mathf.Clamp(Mathf.FloorToInt((worldPos.z - origin.z) / size.z * (data.alphamapHeight - 1)), 0, data.alphamapHeight - 1);
            float[,,] weights = data.GetAlphamaps(ax, az, 1, 1);
            float best = -1f;
            int count = Mathf.Min(cell.SurfaceIds.Length, weights.GetLength(2));
            for (int i = 0; i < count; i++)
            {
                float w = weights[0, 0, i];
                if (w > best && surfaceProfiles.TryGetValue(cell.SurfaceIds[i], out var prof) && prof != null)
                {
                    best = w;
                    profile = prof;
                }
            }
            return profile != null;
        }

        internal bool TryPeekBiomeGrassAndSnow(Vector3 worldPos, out float grassWeight, out float snowWeight)
            => TryPeekBiome(worldPos, out grassWeight, out snowWeight, out _);

        internal bool TryPeekBiome(Vector3 worldPos, out float grassWeight, out float snowWeight, out float forestWeight)
        {
            grassWeight = 0f;
            snowWeight = 0f;
            forestWeight = 0f;
            int gx = grid.X(worldPos.x);
            int gz = grid.Z(worldPos.z);
            var region = grid.Region(gx, gz);
            if (!ready.TryGetValue(region, out var cell) || !cell || !cell.Terrain || !cell.Terrain.terrainData)
                return false;

            var terrain = cell.Terrain;
            var data = terrain.terrainData;
            Vector3 origin = terrain.transform.position;
            Vector3 size = data.size;
            if (size.x <= 0f || size.z <= 0f || data.alphamapWidth < 1 || data.alphamapHeight < 1) return false;

            int ax = Mathf.Clamp(Mathf.FloorToInt((worldPos.x - origin.x) / size.x * (data.alphamapWidth - 1)), 0, data.alphamapWidth - 1);
            int az = Mathf.Clamp(Mathf.FloorToInt((worldPos.z - origin.z) / size.z * (data.alphamapHeight - 1)), 0, data.alphamapHeight - 1);
            float[,,] weights = data.GetAlphamaps(ax, az, 1, 1);
            int count = Mathf.Min(cell.SurfaceIds.Length, weights.GetLength(2));
            for (int i = 0; i < count; i++)
            {
                float w = weights[0, 0, i];
                string sid = cell.SurfaceIds[i];
                if (string.Equals(sid, "Forest", StringComparison.Ordinal))
                {
                    forestWeight += w;
                    grassWeight += w;
                }
                else if (string.Equals(sid, "Meadow", StringComparison.Ordinal))
                    grassWeight += w;
                else if (string.Equals(sid, "Tundra", StringComparison.Ordinal))
                    grassWeight += w * 0.72f;
                else if (string.Equals(sid, "Snow", StringComparison.Ordinal))
                    snowWeight += w;
            }
            return true;
        }
        private static void Require(ThermalFailure result)
        { if (result != ThermalFailure.None) throw new ThermalPreparationException(result); }
        public void Dispose()
        {
            TerrainCallbacks.heightmapChanged -= HeightChanged; TerrainCallbacks.textureChanged -= TextureChanged;
            bodies.OccupancyChanged -= MarkAirDirty; ready.Clear(); surfaces.Clear(); atmosphere.Clear(); dirtyAir.Clear(); terrainColliders.Clear(); heightVertices.Clear();
        }
    }
}
