using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;

namespace MochiGrove.World.Runtime
{
    [DisallowMultipleComponent]
    public sealed class WorldStreamer : MonoBehaviour
    {
        [SerializeField] private WorldCellCatalog catalog;
        [SerializeField] private IslandDefinition residentDefinition;
        [SerializeField] private WorldCell residentCell;
        [SerializeField] private Transform focus;
        [SerializeField] private WorldDistantView distantView;
        private readonly Dictionary<Vector2Int, WorldCellLease> leases = new Dictionary<Vector2Int, WorldCellLease>();
        private int generation;
        private int operations;
        private bool running;
        private bool teleporting;
        private Vector2Int teleportCell;
        private Vector2Int pinnedCell;

        public bool UsesResidentCell => residentDefinition != null;
        public IslandDefinition Definition => residentDefinition ? residentDefinition : catalog.Definition;
        public int ActiveCellCount => residentDefinition ? (running ? 1 : 0) : leases.Count;
        public int OutstandingOperations => operations;
        public int LoadsStarted { get; private set; }
        public int LoadsReleased { get; private set; }
        public string LastError { get; private set; }
        public bool IsTransitioning => teleporting;
        public bool IsSettled => running && operations == 0 && AllRequiredReady();
        public Transform Focus => focus;
        public event Action<WorldCellNotification> CellReady;
        public event Action<WorldCellNotification> CellUnloading;

        public int CopyReadyCells(List<WorldCellNotification> destination)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            destination.Clear();
            if (running && residentCell && residentCell.CollisionReady)
            {
                destination.Add(new WorldCellNotification(residentCell, generation));
                return 1;
            }
            foreach (var lease in leases.Values)
                if (lease.State == WorldCellLoadState.Ready && lease.Cell != null)
                    destination.Add(new WorldCellNotification(lease.Cell, lease.ReadyGeneration));
            destination.Sort((a, b) => { int x = a.Coordinate.x.CompareTo(b.Coordinate.x); return x != 0 ? x : a.Coordinate.y.CompareTo(b.Coordinate.y); });
            return destination.Count;
        }

        private void NotifyCell(Action<WorldCellNotification> observers, WorldCell cell, int bindingGeneration)
        {
            if (cell == null || observers == null) return;
            var notice = new WorldCellNotification(cell, bindingGeneration);
            // Rare lifecycle notification allocations are outside the simulation hot path.
            foreach (Action<WorldCellNotification> observer in observers.GetInvocationList())
                try { observer(notice); }
                catch (Exception error) { Debug.LogException(error, this); }
        }

        public void Configure(WorldCellCatalog cells, Transform target, WorldDistantView proxies)
        {
            catalog = cells; focus = target; distantView = proxies;
            residentDefinition = null; residentCell = null;
        }

        /// <summary>Use an authored scene-owned cell for a map that fits in one loaded terrain.</summary>
        public void ConfigureResident(IslandDefinition definition, WorldCell cell, Transform target)
        {
            residentDefinition = definition;
            residentCell = cell;
            focus = target;
            catalog = null;
            distantView = null;
        }

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            try
            {
                if (!focus) throw new InvalidOperationException("WorldStreamer requires a focus.");
                if (residentDefinition)
                {
                    residentDefinition.Validate();
                    if (residentDefinition.CellsPerAxis != 1 || !residentCell || !residentCell.CollisionReady ||
                        residentCell.Coordinate != Vector2Int.zero ||
                        (residentCell.Terrain.transform.position - residentDefinition.CellOrigin(Vector2Int.zero)).sqrMagnitude > 0.01f)
                        throw new InvalidOperationException("WorldStreamer requires a collider for its resident terrain.");
                }
                else
                {
                    if (!catalog || !distantView)
                        throw new InvalidOperationException("WorldStreamer requires its catalog and distant view.");
                    catalog.Validate();
                }
                generation++;
                running = true;
                LastError = null;
                if (residentDefinition) NotifyCell(CellReady, residentCell, generation);
            }
            catch (Exception error) { Fail(error.Message); enabled = false; }
        }

        public void SetFocus(Transform target)
        {
            if (target == null || !Definition.TryGetCell(target.position, out _))
                throw new ArgumentException("Focus must be inside the island grid.", nameof(target));
            if (teleporting) throw new InvalidOperationException("Cannot replace focus during a teleport.");
            focus = target;
        }

        private bool TargetCell(out Vector2Int target)
        {
            target = teleportCell;
            return teleporting || (focus != null && Definition.TryGetCell(focus.position, out target));
        }

        private bool Required(Vector2Int cell, Vector2Int target) => IslandDefinition.CellDistance(cell, target) <= Definition.LoadRadius;

        private bool Retained(Vector2Int cell, Vector2Int target) => teleporting
            ? Required(cell, target) || Required(cell, pinnedCell)
            : IslandDefinition.CellDistance(cell, target) <= Definition.RetainRadius;

        private void Update()
        {
            if (!running || residentDefinition || !TargetCell(out var target) || operations >= Definition.MaximumConcurrentOperations) return;
            WorldCellLease unneeded = null;
            foreach (var lease in leases.Values)
                if (!Retained(lease.Entry.Coordinate, target) &&
                    (lease.State == WorldCellLoadState.Ready || lease.State == WorldCellLoadState.Failed))
                { unneeded = lease; break; }
            if (unneeded != null)
            {
                if (unneeded.State == WorldCellLoadState.Failed) leases.Remove(unneeded.Entry.Coordinate);
                else BeginUnload(unneeded, false);
                return;
            }
            if (leases.Count >= Definition.MaximumResidentCells) return;
            WorldCellEntry next = null;
            int nearest = int.MaxValue;
            for (int index = 0; index < catalog.Cells.Count; index++)
            {
                var entry = catalog.Cells[index];
                int distance = IslandDefinition.CellDistance(entry.Coordinate, target);
                if (distance <= Definition.LoadRadius && !leases.ContainsKey(entry.Coordinate) && distance < nearest)
                { next = entry; nearest = distance; }
            }
            if (next != null) BeginLoad(next);
        }

        private void BeginLoad(WorldCellEntry entry)
        {
            var lease = new WorldCellLease(entry);
            leases.Add(entry.Coordinate, lease);
            int ownerGeneration = generation;
            operations++;
            LoadsStarted++;
            try
            {
                lease.Handle = Addressables.LoadSceneAsync(entry.Scene, LoadSceneMode.Additive, true);
                lease.Handle.Completed += operation => Loaded(lease, operation, ownerGeneration);
            }
            catch (Exception error)
            {
                operations--; LoadsReleased++;
                lease.State = WorldCellLoadState.Failed;
                lease.ReleaseRequested = true;
                Fail("Failed to start loading " + entry.Id + ": " + error.Message);
            }
        }

        private void Loaded(WorldCellLease lease, AsyncOperationHandle<SceneInstance> operation, int ownerGeneration)
        {
            operations--;
            if (operation.Status != AsyncOperationStatus.Succeeded)
            {
                string error = operation.OperationException?.Message;
                if (operation.IsValid()) Addressables.Release(operation);
                LoadsReleased++;
                lease.ReleaseRequested = true;
                lease.State = WorldCellLoadState.Failed;
                if (running && generation == ownerGeneration)
                    Fail("Failed to load " + lease.Entry.Id + ": " + error);
                return;
            }
            if (!running || generation != ownerGeneration)
            { BeginUnload(lease, false); return; }
            try
            {
                foreach (var root in operation.Result.Scene.GetRootGameObjects())
                {
                    var cell = root.GetComponent<WorldCell>();
                    if (cell == null) continue;
                    if (lease.Cell != null) throw new InvalidOperationException("Multiple cell owners.");
                    lease.Cell = cell;
                }
                if (lease.Cell == null || lease.Cell.Coordinate != lease.Entry.Coordinate || !lease.Cell.CollisionReady)
                    throw new InvalidOperationException("Scene has no matching ready terrain/collider.");
                if ((lease.Cell.Terrain.transform.position - Definition.CellOrigin(lease.Entry.Coordinate)).sqrMagnitude > 0.000004f ||
                    lease.Cell.Terrain.transform.rotation != Quaternion.identity ||
                    lease.Cell.Terrain.transform.lossyScale != Vector3.one ||
                    lease.Cell.Terrain.terrainData.heightmapResolution != Definition.CellResolution)
                    throw new InvalidOperationException("Terrain transform/resolution no longer matches the world grid.");
                Physics.SyncTransforms();
                lease.State = WorldCellLoadState.Ready;
                lease.ReadyGeneration = ownerGeneration;
                ConnectTerrains();
                distantView.SetDetailed(lease.Entry.Coordinate, true);
                NotifyCell(CellReady, lease.Cell, lease.ReadyGeneration);
            }
            catch (Exception error) { Fail(lease.Entry.Id + ": " + error.Message); BeginUnload(lease, true); }
        }

        private void BeginUnload(WorldCellLease lease, bool keepFailure)
        {
            if (lease.ReleaseRequested) return;
            bool wasReady = lease.State == WorldCellLoadState.Ready && lease.Cell != null;
            lease.ReleaseRequested = true;
            lease.State = WorldCellLoadState.Unloading;
            if (wasReady) NotifyCell(CellUnloading, lease.Cell, lease.ReadyGeneration);
            bool ownsSlot = leases.TryGetValue(lease.Entry.Coordinate, out var current) && ReferenceEquals(current, lease);
            if (ownsSlot && distantView != null) distantView.SetDetailed(lease.Entry.Coordinate, false);
            lease.Cell = null;
            if (running && ownsSlot) ConnectTerrains();
            if (!lease.Handle.IsValid())
            {
                LoadsReleased++;
                if (ownsSlot)
                {
                    if (keepFailure) lease.State = WorldCellLoadState.Failed;
                    else leases.Remove(lease.Entry.Coordinate);
                }
                return;
            }
            operations++;
            int ownerGeneration = generation;
            var unload = Addressables.UnloadSceneAsync(lease.Handle, false);
            unload.Completed += operation =>
            {
                bool succeeded = operation.Status == AsyncOperationStatus.Succeeded;
                Addressables.Release(operation);
                operations--;
                if (!succeeded && lease.Handle.IsValid())
                {
                    lease.ReleaseRequested = false;
                    lease.State = WorldCellLoadState.Failed;
                    if (running && ownerGeneration == generation)
                        Fail("Scene unload failed; its load handle remains owned for retry: " + lease.Entry.Id);
                    else
                    {
                        Addressables.Release(lease.Handle);
                        lease.ReleaseRequested = true;
                        LoadsReleased++;
                        Debug.LogError("[WorldIsland] Failed unload during shutdown; released the retained scene handle: " + lease.Entry.Id);
                    }
                    return;
                }
                LoadsReleased++;
                if (!running || ownerGeneration != generation ||
                    !leases.TryGetValue(lease.Entry.Coordinate, out var owned) || !ReferenceEquals(owned, lease)) return;
                if (!succeeded) Fail("Scene unload failed: " + lease.Entry.Id);
                if (keepFailure) lease.State = WorldCellLoadState.Failed;
                else leases.Remove(lease.Entry.Coordinate);
            };
        }

        private Terrain ReadyTerrain(Vector2Int coordinate)
        {
            var cell = ReadyCell(coordinate);
            return cell ? cell.Terrain : null;
        }

        private WorldCell ReadyCell(Vector2Int coordinate)
        {
            if (residentDefinition)
                return running && residentCell && residentCell.Coordinate == coordinate && residentCell.CollisionReady
                    ? residentCell : null;
            return leases.TryGetValue(coordinate, out var lease) && lease.State == WorldCellLoadState.Ready ? lease.Cell : null;
        }

        private void ConnectTerrains()
        {
            foreach (var pair in leases)
            {
                var terrain = ReadyTerrain(pair.Key);
                if (terrain != null) terrain.SetNeighbors(ReadyTerrain(pair.Key + Vector2Int.left), ReadyTerrain(pair.Key + Vector2Int.up),
                    ReadyTerrain(pair.Key + Vector2Int.right), ReadyTerrain(pair.Key + Vector2Int.down));
            }
        }

        public bool IsReadyAt(Vector3 position) => Definition.TryGetCell(position, out var cell) && ReadyTerrain(cell) != null;

        public bool TryGetGround(Vector3 position, out RaycastHit hit)
        {
            hit = default;
            if (!Definition.TryGetCell(position, out var coordinate)) return false;
            var cell = ReadyCell(coordinate);
            if (!cell || !cell.CollisionReady) return false;
            var origin = new Vector3(position.x, Definition.HeightBase + Definition.HeightRange + 20, position.z);
            return cell.Collider.Raycast(new Ray(origin, Vector3.down), out hit, Definition.HeightRange + 40);
        }

        public IEnumerator Teleport(Transform subject, Vector3 destination, Action<bool> completed = null)
        {
            if (!running || subject != focus || teleporting || !Definition.TryGetCell(destination, out teleportCell))
            { completed?.Invoke(false); yield break; }
            Definition.TryGetCell(subject.position, out pinnedCell);
            teleporting = true;
            float deadline = Time.realtimeSinceStartup + 120;
            try
            {
                RaycastHit ground;
                while (!TryGetGround(destination, out ground))
                {
                    if (!running || LastError != null || Time.realtimeSinceStartup > deadline)
                    { completed?.Invoke(false); yield break; }
                    yield return null;
                }
                var controller = subject.GetComponent<CharacterController>();
                bool wasEnabled = controller != null && controller.enabled;
                if (wasEnabled) controller.enabled = false;
                subject.position = new Vector3(destination.x, ground.point.y + 1.1f, destination.z);
                Physics.SyncTransforms();
                if (wasEnabled) controller.enabled = true;
                completed?.Invoke(true);
            }
            finally { teleporting = false; }
        }

        private bool AllRequiredReady()
        {
            if (!TargetCell(out var target)) return false;
            if (residentDefinition) return ReadyCell(target) != null;
            for (int index = 0; index < catalog.Cells.Count; index++)
                if (Required(catalog.Cells[index].Coordinate, target) && ReadyTerrain(catalog.Cells[index].Coordinate) == null) return false;
            return true;
        }

        private void Fail(string message) { LastError = message; Debug.LogError("[WorldIsland] " + message, this); }

        [ContextMenu("Retry failed cells")]
        public void RetryFailedCells()
        {
            var failed = new List<Vector2Int>();
            foreach (var lease in leases.Values) if (lease.State == WorldCellLoadState.Failed) failed.Add(lease.Entry.Coordinate);
            foreach (var cell in failed)
            {
                var lease = leases[cell];
                if (lease.Handle.IsValid() && !lease.ReleaseRequested) BeginUnload(lease, false);
                else leases.Remove(cell);
            }
            LastError = null;
        }

        private void OnDisable()
        {
            if (running && residentDefinition)
                NotifyCell(CellUnloading, residentCell, generation);
            running = false;
            generation++;
            teleporting = false;
            foreach (var lease in new List<WorldCellLease>(leases.Values))
                if (lease.State == WorldCellLoadState.Ready ||
                    (lease.State == WorldCellLoadState.Failed && lease.Handle.IsValid() && !lease.ReleaseRequested)) BeginUnload(lease, false);
            leases.Clear();
            if (distantView != null) distantView.ShowAll();
        }
    }
}
