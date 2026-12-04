using System;
using System.Collections.Generic;
using MochiGrove.Environment.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MochiGrove.Environment.Integration
{
    /// <summary>Maintains a world-aligned surface state texture (_MochiSurfaceState: R=melt, G=frost, B=scorch, A=wet).</summary>
    public sealed class SurfaceStateField : IDisposable
    {
        private const int Resolution = 128;
        private const float TexelSize = 1f;
        private const float WorldSpan = Resolution * TexelSize;
        private const float SnapStep = 8f;
        private const int MaxBurningCells = 48;
        private const int MaxFireVfx = 14;
        private const int MaxHeatInfluences = 4;
        private const float FireLifetimeSeconds = 6.5f;
        private const float SpreadIntervalSeconds = 0.55f;

        private struct ActiveFireHeat
        {
            public Vector3 WorldPos;
            public IThermalInfluence Lease;
        }

        private static readonly int StateTexId = Shader.PropertyToID("_MochiSurfaceState");
        private static readonly int StateRectId = Shader.PropertyToID("_MochiSurfaceStateRect");
        private static readonly (int dx, int dz)[] SpreadDirections =
        {
            (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1)
        };

        private readonly EnvironmentWorldHost host;
        private readonly ReactiveVfxPool vfxPool;
        private readonly Texture2D texture;
        private readonly Color32[] pixels = new Color32[Resolution * Resolution];
        private readonly Color32[] scratch = new Color32[Resolution * Resolution];
        private readonly float[] burnTimer = new float[Resolution * Resolution];
        private readonly float[] burnScratch = new float[Resolution * Resolution];
        private readonly float[] spreadCooldown = new float[Resolution * Resolution];
        private readonly float[] spreadScratch = new float[Resolution * Resolution];
        private readonly List<EnvironmentKey> activeKeys = new();
        private readonly Dictionary<EnvironmentKey, float> steamCooldown = new();
        private readonly List<int> activeBurningIndices = new();
        private readonly List<(int nx, int nz)> spreadTargets = new();
        private readonly List<Vector3> activeVfxCenters = new();
        private readonly List<Vector3> chosenVfxCenters = new();
        private readonly Dictionary<(int wx, int wz), float> fireVfxCooldown = new();
        private readonly List<ActiveFireHeat> activeHeatSources = new();
        private readonly Dictionary<Vector2Int, LocalHeatSource> grassHeat = new();
        private readonly HashSet<Vector2Int> liveGrass = new();
        private readonly List<Vector2Int> expiredGrass = new();
        private GameObject steamPrefab;
        private GameObject burningPrefab;
        private ThermalSourceProfile fireHeatProfile;
        private long heatSequence;
        private Transform focusTarget;
        private float originX, originZ;
        private bool initializedOrigin;
        private bool dirty = true;
        private bool disposed;

        internal SurfaceStateField(
            EnvironmentWorldHost owner,
            ReactiveVfxPool pool,
            GameObject steamEffect = null,
            GameObject burningEffect = null,
            ThermalSourceProfile fireHeat = null)
        {
            host = owner;
            vfxPool = pool;
            steamPrefab = steamEffect;
            burningPrefab = burningEffect;
            fireHeatProfile = fireHeat;
            texture = new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, false, true)
            {
                name = "MochiSurfaceStateField",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            ClearPixels();
            PushGlobals();
        }

        internal void SetSteamPrefab(GameObject prefab) => steamPrefab = prefab;
        internal void SetBurningPrefab(GameObject prefab) => burningPrefab = prefab;
        internal void SetFireHeatProfile(ThermalSourceProfile profile) => fireHeatProfile = profile;
        internal void SetFocus(Transform target) => focusTarget = target;

        internal void Step(double dt)
        {
            if (disposed || !host || !host.Ready) return;
            UpdateOrigin();

            bool anyChanged = false;
            // Slow decay so painted ice frost, thawed snow, and scorched tracks linger cleanly while fading naturally.
            float wetDecay = (float)(dt * 0.045);
            float stateDecay = (float)(dt * 0.015);
            if (wetDecay > 0.002f || stateDecay > 0.002f)
            {
                byte wd = (byte)Mathf.Min(255, Mathf.FloorToInt(wetDecay * 255f));
                byte sd = (byte)Mathf.Min(255, Mathf.FloorToInt(stateDecay * 255f));
                if (wd > 0 || sd > 0)
                {
                    for (int i = 0; i < pixels.Length; i++)
                    {
                        var p = pixels[i];
                        if ((p.r | p.g | p.b | p.a) == 0) continue;
                        if (sd > 0)
                        {
                            if (p.r > 0) p.r = (byte)Math.Max(0, p.r - sd);
                            if (p.g > 0) p.g = (byte)Math.Max(0, p.g - sd);
                            if (p.b > 0) p.b = (byte)Math.Max(0, p.b - sd);
                        }
                        if (wd > 0 && p.a > 0) p.a = (byte)Math.Max(0, p.a - wd);
                        pixels[i] = p;
                        anyChanged = true;
                    }
                }
            }

            if (host.UsesLocalHeat) host.LocalHeat.CollectSurfaceKeys(activeKeys);
            else host.Simulation.CopyActiveKeys(activeKeys);
            float now = Time.time;
            for (int i = 0; i < activeKeys.Count; i++)
            {
                var key = activeKeys[i];
                if (key.Kind != EnvironmentKind.Surface) continue;
                Vector3 centre = host.Grid.SurfaceCentre(key.X, 0, key.Z);
                ReactiveMaterialProfile profile = null;
                bool read = host.UsesLocalHeat
                    ? host.TryReadLocalSurface(key, centre, out var snap, out profile)
                    : host.Simulation.TryRead(key, out snap) &&
                      host.Terrain.TryDominantProfile(key.X, key.Z, out profile);
                if (!read || !snap.Active || !profile) continue;

                if (TryApplyThermalCell(centre, profile, snap.TemperatureCelsius, key, now))
                    anyChanged = true;
            }

            if (StepWildfire((float)dt, now))
                anyChanged = true;

            if (anyChanged || dirty)
            {
                dirty = false;
                PushGlobals();
            }
        }

        internal void StepWildfireForTest(float dt)
        {
            if (disposed) return;
            UpdateOrigin();
            if (StepWildfire(dt, Time.realtimeSinceStartup) || dirty)
            {
                dirty = false;
                PushGlobals();
            }
        }

        internal void SyncOrigin() => UpdateOrigin();

        internal bool ApplyThermalSample(Vector3 worldPos, ReactiveMaterialProfile profile, double temperatureCelsius)
        {
            if (disposed || !profile) return false;
            UpdateOrigin();
            bool changed = TryApplyThermalCell(worldPos, profile, temperatureCelsius, default, Time.time);
            if (changed || dirty)
            {
                dirty = false;
                PushGlobals();
            }
            return changed;
        }

        private bool TryApplyThermalCell(Vector3 worldPos, ReactiveMaterialProfile profile, double temperatureCelsius,
            EnvironmentKey key, float now)
        {
            if (!TryWorldToTexel(worldPos.x, worldPos.z, out int tx, out int tz)) return false;
            int idx = tz * Resolution + tx;
            var cell = pixels[idx];
            bool mod = false;

            if (profile.CanMelt && temperatureCelsius >= profile.MeltAboveCelsius)
            {
                byte nextMelt = (byte)Mathf.Clamp(cell.r + Mathf.CeilToInt((float)((temperatureCelsius - profile.MeltAboveCelsius) * 18.0)), 0, 255);
                if (nextMelt > cell.r) { cell.r = nextMelt; mod = true; }
                if (cell.g > 0) { cell.g = (byte)Math.Max(0, cell.g - 40); mod = true; }
                if (cell.a < 180) { cell.a = 180; mod = true; }
                if ((steamPrefab || host && host.UsesFirePresentation && mod) && host && host.Terrain != null &&
                    (!steamCooldown.TryGetValue(key, out float readyAt) || now >= readyAt))
                {
                    steamCooldown[key] = now + 0.75f;
                    Vector3 spawnPos = worldPos;
                    if (host.Terrain.Height(worldPos.x, worldPos.z, out float gy))
                        spawnPos.y = gy + 0.08f;
                    if (host.UsesFirePresentation)
                        host.RecordFireReaction(spawnPos, .6f, snowMelt: true);
                    else
                        vfxPool?.Rent(steamPrefab, null, spawnPos, Quaternion.identity, Vector3.one, 1.8f);
                }
            }
            else if (profile.CanFreeze && temperatureCelsius <= profile.FreezeBelowCelsius)
            {
                byte nextFrost = (byte)Mathf.Clamp(cell.g + Mathf.CeilToInt((float)((profile.FreezeBelowCelsius - temperatureCelsius) * 20.0)), 0, 255);
                if (nextFrost > cell.g) { cell.g = nextFrost; mod = true; }
                if (cell.r > 0) { cell.r = (byte)Math.Max(0, cell.r - 45); mod = true; }
            }

            if (profile.CanBurn && temperatureCelsius >= profile.IgnitionCelsius)
            {
                byte nextScorch = (byte)Mathf.Clamp(cell.b + 48, 0, 255);
                if (nextScorch > cell.b) { cell.b = nextScorch; cell.g = 0; mod = true; }
                if (cell.a < 100 && cell.b < 210 && burnTimer[idx] <= 0f && IsFlammableGrassTexel(worldPos))
                {
                    int activeCount = CountBurningCells();
                    if (activeCount < MaxBurningCells)
                    {
                        burnTimer[idx] = FireLifetimeSeconds;
                        spreadCooldown[idx] = SpreadIntervalSeconds;
                    }
                }
            }

            if (mod) pixels[idx] = cell;
            return mod;
        }

        private bool IsFlammableGrassTexel(Vector3 worldPos)
        {
            if (!host) return true;
            if (!host.Ready) return false;
            return host.TrySampleBiomeGrassWeights(worldPos, out float grassW, out float snowW) &&
                   grassW >= 0.28f && snowW < 0.14f;
        }

        private int CountBurningCells()
        {
            int count = 0;
            for (int i = 0; i < burnTimer.Length; i++)
                if (burnTimer[i] > 0f) count++;
            return count;
        }

        private Vector3 TexelCenterToWorld(int tx, int tz, float fallbackY = 0f)
        {
            float wx = originX + (tx + 0.5f) * TexelSize;
            float wz = originZ + (tz + 0.5f) * TexelSize;
            float wy = fallbackY;
            if (host && host.Terrain != null && host.Terrain.Height(wx, wz, out float gy))
                wy = gy;
            return new Vector3(wx, wy, wz);
        }

        private bool StepWildfire(float dt, float now)
        {
            if (dt <= 0f) return false;
            bool changed = false;
            activeBurningIndices.Clear();
            spreadTargets.Clear();
            for (int i = 0; i < burnTimer.Length; i++)
            {
                if (burnTimer[i] > 0f) activeBurningIndices.Add(i);
            }

            int burningCount = activeBurningIndices.Count;
            byte scorchStep = (byte)Mathf.Clamp(Mathf.RoundToInt(dt * 65f), 1, 255);
            var windSpread = host ? host.WindSpreadFactor : null;
            float earliest = windSpread == null ? SpreadIntervalSeconds : SpreadIntervalSeconds / 1.9f;

            for (int i = 0; i < activeBurningIndices.Count; i++)
            {
                int idx = activeBurningIndices[i];
                var cell = pixels[idx];
                if (cell.a >= 100)
                {
                    burnTimer[idx] = 0f;
                    burningCount = Mathf.Max(0, burningCount - 1);
                    if (host && host.Ready && (host.UsesFirePresentation || steamPrefab && vfxPool != null))
                    {
                        int tx = idx % Resolution;
                        int tz = idx / Resolution;
                        Vector3 pos = TexelCenterToWorld(tx, tz) + Vector3.up * 0.08f;
                        if (host.UsesFirePresentation)
                            host.RecordFireReaction(pos, .5f);
                        else
                            vfxPool.Rent(steamPrefab, null, pos, Quaternion.identity, Vector3.one * 0.85f, 1.4f);
                    }
                    continue;
                }

                burnTimer[idx] = Mathf.Max(0f, burnTimer[idx] - dt);
                byte nextScorch = (byte)Mathf.Min(255, cell.b + scorchStep);
                if (nextScorch > cell.b || cell.g > 0)
                {
                    cell.b = nextScorch;
                    cell.g = 0;
                    pixels[idx] = cell;
                    changed = true;
                }

                if (burnTimer[idx] <= 0f) continue;

                spreadCooldown[idx] -= dt;
                float elapsed = SpreadIntervalSeconds - spreadCooldown[idx];
                if (elapsed >= earliest && burningCount + spreadTargets.Count < MaxBurningCells)
                {
                    int tx = idx % Resolution;
                    int tz = idx / Resolution;
                    Vector3 source = TexelCenterToWorld(tx, tz);
                    bool readyToReset = elapsed >= SpreadIntervalSeconds;
                    for (int d = 0; d < SpreadDirections.Length && burningCount + spreadTargets.Count < MaxBurningCells; d++)
                    {
                        int nx = tx + SpreadDirections[d].dx;
                        int nz = tz + SpreadDirections[d].dz;
                        if (nx < 0 || nx >= Resolution || nz < 0 || nz >= Resolution) continue;
                        int nIdx = nz * Resolution + nx;
                        if (burnTimer[nIdx] > 0f) continue;
                        var nc = pixels[nIdx];
                        if (nc.a >= 100 || nc.b >= 190) continue;
                        Vector3 nPos = TexelCenterToWorld(nx, nz);
                        if (windSpread != null && elapsed < SpreadIntervalSeconds / windSpread(source, nPos))
                        {
                            readyToReset = false;
                            continue;
                        }
                        if (!IsFlammableGrassTexel(nPos)) continue;
                        if (!spreadTargets.Contains((nx, nz)))
                            spreadTargets.Add((nx, nz));
                    }
                    if (readyToReset) spreadCooldown[idx] = SpreadIntervalSeconds;
                }
            }

            for (int i = 0; i < spreadTargets.Count && burningCount < MaxBurningCells; i++)
            {
                var (nx, nz) = spreadTargets[i];
                int nIdx = nz * Resolution + nx;
                if (burnTimer[nIdx] > 0f) continue;
                burnTimer[nIdx] = FireLifetimeSeconds;
                spreadCooldown[nIdx] = SpreadIntervalSeconds;
                var cell = pixels[nIdx];
                if (cell.b < 24)
                {
                    cell.b = 24;
                    cell.g = 0;
                    pixels[nIdx] = cell;
                    changed = true;
                }
                burningCount++;
            }

            if (host && host.Ready)
                UpdateWildfireVfxAndHeat(dt, now);
            return changed;
        }

        private void UpdateWildfireVfxAndHeat(float dt, float now)
        {
            activeVfxCenters.Clear();
            for (int i = 0; i < burnTimer.Length; i++)
            {
                if (burnTimer[i] <= 0f) continue;
                int tx = i % Resolution;
                int tz = i / Resolution;
                Vector3 wp = TexelCenterToWorld(tx, tz);
                activeVfxCenters.Add(wp);
            }

            if (!host.UsesFirePresentation && burningPrefab && vfxPool != null)
            {
                chosenVfxCenters.Clear();
                for (int i = 0; i < activeVfxCenters.Count && chosenVfxCenters.Count < MaxFireVfx; i++)
                {
                    Vector3 wp = activeVfxCenters[i];
                    bool tooClose = false;
                    for (int j = 0; j < chosenVfxCenters.Count; j++)
                    {
                        if ((wp - chosenVfxCenters[j]).sqrMagnitude < 2.56f)
                        {
                            tooClose = true;
                            break;
                        }
                    }
                    if (tooClose) continue;
                    chosenVfxCenters.Add(wp);
                    var wKey = (Mathf.FloorToInt(wp.x), Mathf.FloorToInt(wp.z));
                    if (!fireVfxCooldown.TryGetValue(wKey, out float readyAt) || now >= readyAt)
                    {
                        fireVfxCooldown[wKey] = now + 1.15f;
                        vfxPool.Rent(burningPrefab, null, wp + Vector3.up * 0.05f, Quaternion.identity, Vector3.one * 1.05f, 1.65f);
                    }
                }
            }

            if (!fireHeatProfile) return;
            if (host.UsesLocalHeat)
            {
                UpdateGrassHeat();
                return;
            }

            for (int i = activeHeatSources.Count - 1; i >= 0; i--)
            {
                Vector3 hPos = activeHeatSources[i].WorldPos;
                bool nearFire = false;
                for (int j = 0; j < activeVfxCenters.Count; j++)
                {
                    if ((activeVfxCenters[j] - hPos).sqrMagnitude <= 6.25f)
                    {
                        nearFire = true;
                        break;
                    }
                }
                if (!nearFire || activeHeatSources[i].Lease == null || !activeHeatSources[i].Lease.IsActive)
                {
                    activeHeatSources[i].Lease?.Dispose();
                    activeHeatSources.RemoveAt(i);
                    continue;
                }
                host.ActivateMatter(new Bounds(hPos, Vector3.one * 3.5f));
                if (activeHeatSources[i].Lease.Apply(new SweptInfluenceInterval(hPos, hPos, dt)) != ThermalFailure.None)
                {
                    activeHeatSources[i].Lease.Dispose();
                    activeHeatSources.RemoveAt(i);
                }
            }

            var snapshot = fireHeatProfile.Snapshot();
            for (int i = 0; i < activeVfxCenters.Count && activeHeatSources.Count < MaxHeatInfluences; i++)
            {
                Vector3 wp = activeVfxCenters[i];
                bool covered = false;
                for (int j = 0; j < activeHeatSources.Count; j++)
                {
                    if ((activeHeatSources[j].WorldPos - wp).sqrMagnitude < 10.24f)
                    {
                        covered = true;
                        break;
                    }
                }
                if (covered) continue;

                host.ActivateMatter(new Bounds(wp, Vector3.one * 3.5f));
                var footprint = new Bounds(wp, Vector3.one * (snapshot.Radius * 2f));
                var identity = new SourceIdentity(new Guid(0x5711D001, 0x0F12, 0x4E00, 0x80, 0, 0, 0, 0, 0, 0, 1), ++heatSequence);
                if (host.Influences.TryOpen(identity, snapshot, footprint, out var lease) == ThermalFailure.None && lease != null)
                {
                    lease.Apply(new SweptInfluenceInterval(wp, wp, dt));
                    activeHeatSources.Add(new ActiveFireHeat { WorldPos = wp, Lease = lease });
                }
                else
                {
                    lease?.Dispose();
                    break;
                }
            }
        }

        private void UpdateGrassHeat()
        {
            liveGrass.Clear();
            expiredGrass.Clear();
            var profile = fireHeatProfile.Snapshot().ForFireSize(TexelSize * .3f).WithFire(.34f, scorchesSurface: true);
            foreach (var position in activeVfxCenters)
            {
                var key = new Vector2Int(Mathf.FloorToInt(position.x), Mathf.FloorToInt(position.z));
                liveGrass.Add(key);
                if (!grassHeat.TryGetValue(key, out var source))
                    grassHeat.Add(key, source = new LocalHeatSource(Guid.Empty, profile));
                if (TryWorldToTexel(position.x, position.z, out int tx, out int tz))
                    source.FireFuel = Mathf.Clamp01(burnTimer[tz * Resolution + tx] / FireLifetimeSeconds);
                Vector3 flame = position + Vector3.up * .2f;
                host.LocalHeat.Move(source, flame, flame);
            }
            foreach (var pair in grassHeat)
            {
                if (liveGrass.Contains(pair.Key)) continue;
                host.LocalHeat.Remove(pair.Value);
                expiredGrass.Add(pair.Key);
            }
            foreach (var key in expiredGrass) grassHeat.Remove(key);
        }

        public void StampWet(Vector3 worldPos, float radius)
        {
            if (disposed) return;
            UpdateOrigin();
            int r = radius <= TexelSize * 0.5f ? 0 : Mathf.Clamp(Mathf.CeilToInt(radius / TexelSize), 1, 6);
            if (!TryWorldToTexel(worldPos.x, worldPos.z, out int cx, out int cz)) return;
            bool quenched = false;
            for (int dz = -r; dz <= r; dz++)
            for (int dx = -r; dx <= r; dx++)
            {
                if (r > 0 && dx * dx + dz * dz > r * r) continue;
                int tx = cx + dx, tz = cz + dz;
                if (tx < 0 || tx >= Resolution || tz < 0 || tz >= Resolution) continue;
                int idx = tz * Resolution + tx;
                var cell = pixels[idx];
                cell.a = 220;
                cell.b = (byte)Math.Max(0, cell.b - 60);
                pixels[idx] = cell;
                quenched |= burnTimer[idx] > 0f;
                burnTimer[idx] = 0f;
                spreadCooldown[idx] = 0f;
            }
            dirty = true;
            if (quenched && host) host.RecordFireReaction(worldPos, .65f);
        }

        public bool IgniteGrassImpact(Vector3 worldPos, float radius)
        {
            if (disposed) return false;
            UpdateOrigin();
            float clampedR = Mathf.Clamp(radius, 1.0f, 2.6f);
            int r = Mathf.CeilToInt(clampedR / TexelSize);
            if (!TryWorldToTexel(worldPos.x, worldPos.z, out int cx, out int cz)) return false;

            int activeCount = CountBurningCells();
            bool anyIgnited = false;
            for (int dz = -r; dz <= r && activeCount < MaxBurningCells; dz++)
            for (int dx = -r; dx <= r && activeCount < MaxBurningCells; dx++)
            {
                if (dx * dx + dz * dz > clampedR * clampedR) continue;
                int tx = cx + dx, tz = cz + dz;
                if (tx < 0 || tx >= Resolution || tz < 0 || tz >= Resolution) continue;
                int idx = tz * Resolution + tx;
                var cell = pixels[idx];
                if (cell.a >= 100 || cell.b >= 220) continue;
                Vector3 texelWorld = TexelCenterToWorld(tx, tz, worldPos.y);
                if (!IsFlammableGrassTexel(texelWorld)) continue;

                if (burnTimer[idx] <= 0f) activeCount++;
                burnTimer[idx] = FireLifetimeSeconds;
                spreadCooldown[idx] = SpreadIntervalSeconds * 0.55f;
                if (cell.b < 38) cell.b = 38;
                cell.g = 0;
                pixels[idx] = cell;
                anyIgnited = true;
            }

            if (!anyIgnited) return false;
            dirty = false;
            PushGlobals();
            if (host && host.Ready && !host.UsesFirePresentation && burningPrefab && vfxPool != null)
            {
                Vector3 flamePos = worldPos;
                if (host.Terrain != null && host.Terrain.Height(worldPos.x, worldPos.z, out float gy))
                    flamePos.y = gy + 0.05f;
                vfxPool.Rent(burningPrefab, null, flamePos, Quaternion.identity, Vector3.one * 1.15f, 1.8f);
            }
            return true;
        }

        public void StampFrost(Vector3 worldPos, float radius)
        {
            if (disposed) return;
            UpdateOrigin();
            int r = radius <= TexelSize * 0.5f ? 0 : Mathf.Clamp(Mathf.CeilToInt(radius / TexelSize), 1, 6);
            if (!TryWorldToTexel(worldPos.x, worldPos.z, out int cx, out int cz)) return;
            bool changed = false;
            for (int dz = -r; dz <= r; dz++)
            for (int dx = -r; dx <= r; dx++)
            {
                if (r > 0 && dx * dx + dz * dz > r * r) continue;
                int tx = cx + dx, tz = cz + dz;
                if (tx < 0 || tx >= Resolution || tz < 0 || tz >= Resolution) continue;
                int idx = tz * Resolution + tx;
                var cell = pixels[idx];
                if (cell.g < 200) cell.g = 200;
                cell.r = 0;
                pixels[idx] = cell;
                burnTimer[idx] = 0f;
                spreadCooldown[idx] = 0f;
                changed = true;
            }
            if (changed)
            {
                dirty = false;
                PushGlobals();
            }
        }

        public Color32 SampleStateAt(Vector3 worldPos)
        {
            if (!TryWorldToTexel(worldPos.x, worldPos.z, out int tx, out int tz)) return default;
            return pixels[tz * Resolution + tx];
        }

        private void UpdateOrigin()
        {
            Vector3 anchor = focusTarget ? focusTarget.position :
                Camera.main ? Camera.main.transform.position : Vector3.zero;
            float targetOriginX = Mathf.Floor((anchor.x - WorldSpan * 0.5f) / SnapStep) * SnapStep;
            float targetOriginZ = Mathf.Floor((anchor.z - WorldSpan * 0.5f) / SnapStep) * SnapStep;
            if (!initializedOrigin)
            {
                originX = targetOriginX;
                originZ = targetOriginZ;
                initializedOrigin = true;
                dirty = true;
                return;
            }
            int shiftX = Mathf.RoundToInt((targetOriginX - originX) / TexelSize);
            int shiftZ = Mathf.RoundToInt((targetOriginZ - originZ) / TexelSize);
            if (shiftX == 0 && shiftZ == 0) return;

            Array.Clear(scratch, 0, scratch.Length);
            Array.Clear(burnScratch, 0, burnScratch.Length);
            Array.Clear(spreadScratch, 0, spreadScratch.Length);
            for (int z = 0; z < Resolution; z++)
            {
                int srcZ = z + shiftZ;
                if (srcZ < 0 || srcZ >= Resolution) continue;
                for (int x = 0; x < Resolution; x++)
                {
                    int srcX = x + shiftX;
                    if (srcX < 0 || srcX >= Resolution) continue;
                    int dstIdx = z * Resolution + x;
                    int srcIdx = srcZ * Resolution + srcX;
                    scratch[dstIdx] = pixels[srcIdx];
                    burnScratch[dstIdx] = burnTimer[srcIdx];
                    spreadScratch[dstIdx] = spreadCooldown[srcIdx];
                }
            }
            Array.Copy(scratch, pixels, pixels.Length);
            Array.Copy(burnScratch, burnTimer, burnTimer.Length);
            Array.Copy(spreadScratch, spreadCooldown, spreadCooldown.Length);
            originX = targetOriginX;
            originZ = targetOriginZ;
            dirty = true;
        }

        private bool TryWorldToTexel(float wx, float wz, out int tx, out int tz)
        {
            tx = Mathf.FloorToInt((wx - originX) / TexelSize);
            tz = Mathf.FloorToInt((wz - originZ) / TexelSize);
            return tx >= 0 && tx < Resolution && tz >= 0 && tz < Resolution;
        }

        private void PushGlobals()
        {
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            Shader.SetGlobalTexture(StateTexId, texture);
            Shader.SetGlobalVector(StateRectId, new Vector4(originX, originZ, 1f / WorldSpan, 1f / WorldSpan));
        }

        private void ClearPixels()
        {
            Array.Clear(pixels, 0, pixels.Length);
            Array.Clear(burnTimer, 0, burnTimer.Length);
            Array.Clear(spreadCooldown, 0, spreadCooldown.Length);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            for (int i = 0; i < activeHeatSources.Count; i++)
                activeHeatSources[i].Lease?.Dispose();
            activeHeatSources.Clear();
            foreach (var source in grassHeat.Values) host.LocalHeat?.Remove(source);
            grassHeat.Clear();
            ClearPixels();
            Shader.SetGlobalVector(StateRectId, Vector4.zero);
            if (texture)
            {
                if (Application.isPlaying) Object.Destroy(texture);
                else Object.DestroyImmediate(texture);
            }
            steamCooldown.Clear();
            fireVfxCooldown.Clear();
            activeBurningIndices.Clear();
            spreadTargets.Clear();
            activeVfxCenters.Clear();
            chosenVfxCenters.Clear();
            activeKeys.Clear();
        }
    }
}
