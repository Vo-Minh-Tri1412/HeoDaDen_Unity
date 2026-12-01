using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace MochiGrove.World.Runtime.EnvironmentCorridor
{
    // Content follows the existing streamed terrain lease. It has no independent focus or load radius.
    [DisallowMultipleComponent]
    public sealed class CorridorPresentation : MonoBehaviour
    {
        [SerializeField] private WorldStreamer world;
        [SerializeField] private CorridorCellArt[] cells;
        [SerializeField] private Transform presentationRoot;
        private readonly Dictionary<Vector2Int, CorridorArtLease> active = new();
        private readonly Dictionary<Vector2Int, AssetReferenceGameObject> prefabs = new();

        public int BoundCellCount { get; private set; }
        public int PendingCellCount => active.Count - BoundCellCount;
        public string LastError { get; private set; }
        public event Action<Vector2Int, Transform> Attached;
        public event Action<Vector2Int, Transform> Releasing;

        public void VisitAttached(Action<Vector2Int, Transform> visit)
        {
            foreach (var (cell, lease) in active)
                if (lease.Instance) visit(cell, lease.Instance.transform);
        }

        public void Configure(WorldStreamer streamer, CorridorCellArt[] art, Transform root = null)
        {
            world = streamer;
            cells = art;
            presentationRoot = root;
        }

        public bool ReadyAt(Vector3 point) =>
            world.Definition.TryGetCell(point, out var cell) &&
            (!prefabs.ContainsKey(cell) || active.TryGetValue(cell, out var lease) && lease.Instance);

        public bool TryGroundAbove(Vector3 ground, out RaycastHit surface)
        {
            surface = default;
            if (!world.Definition.TryGetCell(ground, out var cell) || !active.TryGetValue(cell, out var lease))
                return false;

            const float maximumRise = 8;
            var ray = new Ray(ground + Vector3.up * maximumRise, Vector3.down);
            float closest = maximumRise;
            foreach (var entry in lease.Surfaces)
            {
                var collider = entry.Collider;
                if (!collider || !collider.enabled || collider.isTrigger || !collider.gameObject.activeInHierarchy)
                    continue;
                var bounds = entry.Bounds;
                if (ground.x < bounds.min.x || ground.x > bounds.max.x || ground.z < bounds.min.z || ground.z > bounds.max.z)
                    continue;
                if (collider.Raycast(ray, out var candidate, closest) && candidate.normal.y > .45f)
                {
                    surface = candidate;
                    closest = candidate.distance;
                }
            }
            return surface.collider;
        }

        public bool IsOverExcludedSurface(Vector3 ground)
        {
            if (!world.Definition.TryGetCell(ground, out var cell) || !active.TryGetValue(cell, out var lease))
                return false;

            const float margin = 0.70f;
            const float marginSq = margin * margin;
            foreach (var entry in lease.NoGrassSurfaces)
            {
                var b = entry.Bounds;
                if (ground.x < b.min.x - margin || ground.x > b.max.x + margin ||
                    ground.z < b.min.z - margin || ground.z > b.max.z + margin)
                    continue;
                var tris = entry.Triangles;
                if (tris == null || tris.Length == 0) return true;
                for (int i = 0; i < tris.Length; i++)
                {
                    if (tris[i].ContainsOrNear(ground.x, ground.z, margin, marginSq))
                        return true;
                }
            }
            return false;
        }

        private void OnEnable()
        {
            LastError = null;
            if (!world || cells == null)
            {
                Fail("The corridor requires the world streamer and its baked cell content.");
                enabled = false;
                return;
            }

            foreach (var entry in cells)
                if (entry?.Prefab == null || !entry.Prefab.RuntimeKeyIsValid() || !prefabs.TryAdd(entry.Coordinate, entry.Prefab))
                {
                    Fail("Corridor cell art is missing or duplicated.");
                    enabled = false;
                    return;
                }

            world.CellReady += Attach;
            world.CellUnloading += Detach;
            var ready = new List<WorldCellNotification>();
            world.CopyReadyCells(ready);
            foreach (var cell in ready) Attach(cell);
        }

        private void OnDisable()
        {
            if (world)
            {
                world.CellReady -= Attach;
                world.CellUnloading -= Detach;
            }
            foreach (var (cell, lease) in active) Release(cell, lease);
            active.Clear();
            prefabs.Clear();
            BoundCellCount = 0;
        }

        private void Attach(WorldCellNotification notice)
        {
            var coordinate = notice.Coordinate;
            if (!prefabs.TryGetValue(coordinate, out var prefab) || active.ContainsKey(coordinate))
                return;

            try
            {
                var lease = new CorridorArtLease(Addressables.LoadAssetAsync<GameObject>(prefab.RuntimeKey));
                active.Add(coordinate, lease);
                lease.Handle.Completed += handle =>
                {
                    if (!active.TryGetValue(coordinate, out var current) || current != lease)
                        return;
                    if (handle.Status != AsyncOperationStatus.Succeeded || !handle.Result || !notice.Cell)
                    {
                        active.Remove(coordinate);
                        Release(coordinate, lease);
                        Fail($"Corridor content failed to load at {coordinate}.");
                        return;
                    }
                    var parent = presentationRoot ? presentationRoot : notice.Cell.transform;
                    lease.Instance = Instantiate(handle.Result, Vector3.zero, Quaternion.identity, parent);
                    Physics.SyncTransforms();
                    var rawColliders = lease.Instance.GetComponentsInChildren<MeshCollider>();
                    var filtered = new List<CorridorArtLease.SurfaceEntry>(rawColliders.Length);
                    foreach (var mc in rawColliders)
                    {
                        if (!mc || !mc.enabled || mc.isTrigger || !mc.sharedMesh) continue;
                        var b = mc.bounds;
                        if (b.size.x < .5f && b.size.z < .5f) continue;
                        filtered.Add(new CorridorArtLease.SurfaceEntry(mc, b));
                    }
                    lease.Surfaces = filtered.ToArray();

                    var renderers = lease.Instance.GetComponentsInChildren<MeshRenderer>();
                    var noGrass = new List<CorridorArtLease.ExcludedSurface>();
                    foreach (var mr in renderers)
                    {
                        if (!mr || !mr.enabled) continue;
                        var mat = mr.sharedMaterial;
                        if (!mat) continue;
                        if (mat.name.IndexOf("Trail", StringComparison.OrdinalIgnoreCase) < 0 &&
                            mat.name.IndexOf("Shoulder wash", StringComparison.OrdinalIgnoreCase) < 0)
                            continue;
                        CorridorArtLease.TriXZ[] triArray = null;
                        if (mr.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh && mf.sharedMesh.isReadable)
                        {
                            var verts = mf.sharedMesh.vertices;
                            var tris = mf.sharedMesh.triangles;
                            if (verts != null && tris != null && tris.Length >= 3)
                            {
                                var tr = mr.transform;
                                triArray = new CorridorArtLease.TriXZ[tris.Length / 3];
                                for (int t = 0; t < triArray.Length; t++)
                                {
                                    triArray[t] = new CorridorArtLease.TriXZ(
                                        tr.TransformPoint(verts[tris[t * 3]]),
                                        tr.TransformPoint(verts[tris[t * 3 + 1]]),
                                        tr.TransformPoint(verts[tris[t * 3 + 2]]));
                                }
                            }
                        }
                        noGrass.Add(new CorridorArtLease.ExcludedSurface(mr.bounds, triArray));
                    }
                    lease.NoGrassSurfaces = noGrass.ToArray();
                    BoundCellCount++;
                    try { Attached?.Invoke(coordinate, lease.Instance.transform); }
                    catch (Exception error) { Fail($"Could not bind corridor content at {coordinate}: {error.Message}"); }
                };
            }
            catch (System.Exception error)
            {
                if (active.Remove(coordinate, out var lease)) Release(coordinate, lease);
                Fail($"Corridor content failed to start loading at {coordinate}: {error.Message}");
            }
        }

        private void Detach(WorldCellNotification notice)
        {
            if (!active.Remove(notice.Coordinate, out var lease)) return;
            if (lease.Instance) BoundCellCount--;
            Release(notice.Coordinate, lease);
        }

        private void Release(Vector2Int coordinate, CorridorArtLease lease)
        {
            if (lease.Instance)
            {
                try { Releasing?.Invoke(coordinate, lease.Instance.transform); }
                catch (Exception error) { Debug.LogException(error, this); }
                lease.Instance.SetActive(false);
                Destroy(lease.Instance);
            }
            if (lease.Handle.IsValid()) Addressables.Release(lease.Handle);
        }

        private void Fail(string reason)
        {
            LastError = reason;
            Debug.LogError(reason, this);
        }
    }
}
