using System;
using System.Collections.Generic;
using System.IO;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using MochiGrove.World.Runtime;
using MochiGrove.World.Runtime.EnvironmentCorridor;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    [DisallowMultipleComponent]
    public sealed class ReactiveWorldObjects : MonoBehaviour
    {
        [SerializeField] private WorldObjectCell[] cells = Array.Empty<WorldObjectCell>();
        private readonly Dictionary<Vector2Int, Transform> roots = new();
        private readonly Dictionary<Guid, (CombustibleBody fuel, ToppleableObject structure)> objects = new();
        private readonly Dictionary<Guid, ReactiveMatter> reactiveMatters = new();
        private readonly Dictionary<Guid, WorldObjectChange> restore = new();
        private WorldStreamer world;
        private EnvironmentWorldHost thermalWorld;
        private IReadOnlyList<CorridorPresentation> surfaces;
        private Func<Vector3, Vector3?> ground;

        public event Action<CombustibleBody> Ignited;
        public event Action<ReactiveMatter> MatterIgnited;

        public void ValidateCheckpoint(IReadOnlyList<WorldObjectChange> changes)
        {
            if (changes.Count == 0) return;
            var byId = new Dictionary<Guid, WorldObjectChange>(changes.Count);
            foreach (var change in changes) byId.Add(Guid.ParseExact(change.id, "N"), change);
            foreach (var cell in cells)
            {
                if (!cell.Contents) throw new InvalidOperationException("Missing reactive world cell contents.");
                foreach (var anchored in cell.Contents.GetComponentsInChildren<WorldObjectIdentity>(true))
                {
                    Guid id = anchored.Id;
                    if (!byId.TryGetValue(id, out var change)) continue;
                    ValidateCapabilities(id, change, anchored.GetComponent<CombustibleBody>(),
                        anchored.GetComponent<ToppleableObject>(), anchored.GetComponent<ReactiveMatter>());
                }
            }
            // IDs in landscape cells that have yet to stream are resolved when those cells attach.
        }

        public void Bind(WorldStreamer streamer, EnvironmentWorldHost thermal, IReadOnlyList<WorldObjectChange> saved,
            IReadOnlyList<CorridorPresentation> surfaces = null, Func<Vector3, Vector3?> ground = null)
        {
            if (world || !streamer || !thermal || !thermal.Ready)
                throw new InvalidOperationException("Reactive objects require a live world and a thermal host.");
            foreach (var change in saved) restore.Add(Guid.ParseExact(change.id, "N"), change);
            world = streamer;
            thermalWorld = thermal;
            this.surfaces = surfaces;
            this.ground = ground;
            thermal.ConfigureMatterPersistence(ConsumeSavedChange, OnLazyMatterStateChanged);

            foreach (var cell in cells)
            {
                if (!cell.Contents || !roots.TryAdd(cell.Coordinate, cell.Contents))
                    throw new InvalidOperationException("Missing or duplicate reactive world cell.");
                cell.Contents.gameObject.SetActive(false);
                thermal.BindHierarchy(cell.Contents, cell.Scope);
                foreach (var anchored in cell.Contents.GetComponentsInChildren<WorldObjectIdentity>(true))
                    Track(anchored.Id, anchored.gameObject);
            }
            world.CellReady += Activate;
            world.CellUnloading += Suspend;
            var ready = new List<WorldCellNotification>();
            world.CopyReadyCells(ready);
            foreach (var cell in ready) Activate(cell);
            if (surfaces != null)
            {
                foreach (var surface in surfaces)
                {
                    if (!surface) continue;
                    surface.Attached += OnLandscapeAttached;
                    surface.VisitAttached(RestoreLandscapeChanges);
                }
            }
        }

        public void Track(Guid id, GameObject root)
        {
            root.TryGetComponent<CombustibleBody>(out var fuel);
            root.TryGetComponent<ToppleableObject>(out var structure);
            root.TryGetComponent<ReactiveMatter>(out var matter);
            if (!fuel && !structure) return;
            if (id == Guid.Empty || !objects.TryAdd(id, (fuel, structure)))
                throw new InvalidOperationException("Duplicate reactive world object " + id);
            if (fuel) fuel.Ignited += RelayIgnition;
            if (!restore.TryGetValue(id, out var state)) return;
            ValidateCapabilities(id, state, fuel, structure, matter);
            if (state.toppled) structure.RestoreFall(state.fallRotation);
            if (state.spent || state.burnSecondsRemaining > 0)
            {
                if (fuel)
                {
                    fuel.Restore(state.spent, state.burnSecondsRemaining);
                    restore.Remove(id);
                }
            }
            else
            {
                restore.Remove(id);
            }
        }

        private static void ValidateCapabilities(Guid id, WorldObjectChange change,
            CombustibleBody fuel, ToppleableObject structure, ReactiveMatter matter)
        {
            if (change.toppled && !structure)
                throw new InvalidDataException("Missing toppling capability for " + id);
            if ((change.spent || change.burnSecondsRemaining > 0) && !fuel && !matter)
                throw new InvalidDataException("Missing fuel capability for " + id);
        }

        public WorldObjectChange[] Capture()
        {
            var merged = new Dictionary<Guid, WorldObjectChange>();
            foreach (var pair in restore)
                merged[pair.Key] = pair.Value;
            foreach (var pair in objects)
            {
                var (fuel, structure) = pair.Value;
                var change = CaptureObject(pair.Key, fuel, structure);
                if (change != null) merged[pair.Key] = change;
            }
            foreach (var pair in reactiveMatters)
            {
                var m = pair.Value;
                if (!m || (m.CurrentState != MatterState.Charred && m.CurrentState != MatterState.Burning)) continue;
                bool spent = m.CurrentState == MatterState.Charred;
                float burnRem = m.CurrentState == MatterState.Burning ? m.RemainingBurnSeconds : 0f;
                if (merged.TryGetValue(pair.Key, out var existing))
                {
                    existing.spent = spent;
                    existing.burnSecondsRemaining = burnRem;
                }
                else
                {
                    merged[pair.Key] = new WorldObjectChange
                    {
                        id = pair.Key.ToString("N"),
                        spent = spent,
                        burnSecondsRemaining = burnRem
                    };
                }
            }
            var changes = new List<WorldObjectChange>(merged.Values);
            changes.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            return changes.ToArray();
        }

        private WorldObjectChange ConsumeSavedChange(Guid id) =>
            restore.Remove(id, out var state) ? state : null;

        private void OnLazyMatterStateChanged(ReactiveMatter matter, MatterState next)
        {
            if (!matter) return;
            if (next == MatterState.Burning || next == MatterState.Charred)
            {
                Guid id = matter.ResolvedGuid != Guid.Empty ? matter.ResolvedGuid : ReactiveMatterActivator.ResolveStableId(matter);
                reactiveMatters[id] = matter;
            }
            if (next == MatterState.Burning) MatterIgnited?.Invoke(matter);
        }

        private void RestoreLandscapeChanges(Vector2Int cell, Transform root)
        {
            if (restore.Count == 0 || !root || !thermalWorld || !thermalWorld.Ready) return;
            foreach (var matter in root.GetComponentsInChildren<ReactiveMatter>(true))
            {
                if (!matter.Profile) continue;
                Guid id = ReactiveMatterActivator.ResolveStableId(matter);
                if (restore.ContainsKey(id))
                {
                    thermalWorld.ActivateMatter(matter);
                    if (matter.IsBound && (matter.CurrentState == MatterState.Burning || matter.CurrentState == MatterState.Charred))
                        reactiveMatters[id] = matter;
                }
            }
        }

        private void OnLandscapeAttached(Vector2Int cell, Transform root)
        {
            AlignAfterLandscapeLoad(cell, root);
            RestoreLandscapeChanges(cell, root);
        }

        private static WorldObjectChange CaptureObject(Guid id, CombustibleBody fuel, ToppleableObject structure)
        {
            bool toppled = structure && structure.HasToppled;
            if (!toppled && (!fuel || !fuel.IsSpent && !fuel.IsBurning)) return null;
            return new WorldObjectChange
            {
                id = id.ToString("N"),
                toppled = toppled,
                fallRotation = toppled ? structure.transform.rotation : Quaternion.identity,
                spent = fuel && fuel.IsSpent,
                burnSecondsRemaining = fuel ? fuel.SecondsRemaining : 0
            };
        }

        private void RelayIgnition(CombustibleBody fuel) => Ignited?.Invoke(fuel);
        private void Activate(WorldCellNotification cell)
        {
            if (!roots.TryGetValue(cell.Coordinate, out var root)) return;
            AlignPlacements(root);
            root.gameObject.SetActive(true);
            RestoreLandscapeChanges(cell.Coordinate, root);
        }

        private void AlignAfterLandscapeLoad(Vector2Int cell, Transform _)
        {
            if (roots.TryGetValue(cell, out var root)) AlignPlacements(root);
        }

        private void AlignPlacements(Transform root)
        {
            if (ground == null) return;
            foreach (Transform item in root)
            {
                Vector3? supportOpt = ground(item.position);
                if (supportOpt is not Vector3 support) continue;
                float slopeSink = 0f;
                if (world && world.TryGetGround(item.position, out var terrainHit))
                    slopeSink = Mathf.Clamp((1f - terrainHit.normal.y) * 1.4f, 0f, 0.45f);
                item.position = new Vector3(support.x, support.y - slopeSink, support.z);
            }
            Physics.SyncTransforms();
        }

        private void Suspend(WorldCellNotification cell)
        {
            if (roots.TryGetValue(cell.Coordinate, out var root)) root.gameObject.SetActive(false);
        }

        public void Close()
        {
            if (surfaces != null)
                foreach (var surface in surfaces) if (surface) surface.Attached -= OnLandscapeAttached;
            if (world)
            {
                world.CellReady -= Activate;
                world.CellUnloading -= Suspend;
            }
            if (thermalWorld) thermalWorld.ConfigureMatterPersistence(null, null);
            foreach (var root in roots.Values) if (root) root.gameObject.SetActive(false);
            foreach (var pair in objects.Values) if (pair.fuel) pair.fuel.Ignited -= RelayIgnition;
            roots.Clear();
            objects.Clear();
            reactiveMatters.Clear();
            restore.Clear();
            world = null;
            thermalWorld = null;
            surfaces = null;
            ground = null;
        }

        private void OnDisable() => Close();
    }
}
