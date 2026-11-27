using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.World.Runtime;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace MochiGrove.TitanMission.Integration
{
    public sealed class ForestPilotContent : MonoBehaviour
    {
        [SerializeField] private WorldStreamer world;
        [SerializeField] private WorldCellCatalog landscapeCatalog;
        [SerializeField] private WorldDistantView distantView;
        [SerializeField] private TitanRouteTerrainLook canonicalLook;
        [SerializeField] private Renderer sourceWater, sourceBridgeMarker;
        [SerializeField] private AssetReferenceGameObject west, east;
        private readonly Dictionary<Vector2Int, ForestPilotCellLease> tiles = new();
        private readonly Dictionary<string, ForestPilotFall> fallen = new(StringComparer.Ordinal);
        private readonly List<WorldCellNotification> ready = new();
        private bool started, measuringBaseline;
        internal const string Slot = "TitanMission-ForestPilot-v2";
        internal string Error { get; private set; }
        internal bool Bound => measuringBaseline ||
            (tiles.Count == 2 && tiles.Values.All(value => value.Root));
        internal bool Active => started && !measuringBaseline && Error == null;
        internal int ActiveRoots => tiles.Values.Count(value => value.Root);
        internal int FallenCount => fallen.Count;
        internal int Releases { get; private set; }
        internal int Loads { get; private set; }

        internal static string ProofPath()
        {
            if (!Debug.isDebugBuild || !System.Environment.GetCommandLineArgs().Contains("-forestPilotProof")) return null;
            string directory = System.Environment.GetEnvironmentVariable("MOCHI_FOREST_PILOT_PROOF_DIR");
            if (string.IsNullOrWhiteSpace(directory) || !Path.IsPathRooted(directory))
                throw new InvalidOperationException("Set an absolute forest pilot proof directory.");
            return directory;
        }

        internal void Begin(ForestPilotFall[] savedFalls)
        {
            if (started || !world || world.enabled || !landscapeCatalog || !distantView || !canonicalLook || !sourceWater ||
                west == null || east == null ||
                !west.RuntimeKeyIsValid() || !east.RuntimeKeyIsValid() || west.AssetGUID == east.AssetGUID)
                throw new InvalidOperationException("Invalid forest cell content setup.");
            fallen.Clear();
            foreach (var fall in savedFalls) fallen.Add(fall.id, fall);
            measuringBaseline = Debug.isDebugBuild && ProofPath() != null &&
                System.Environment.GetCommandLineArgs().Contains("-forestPilotBaseline");
            started = true;
            if (measuringBaseline) return;
            canonicalLook.enabled = false;
            sourceWater.enabled = false;
            if (sourceBridgeMarker) sourceBridgeMarker.enabled = false;
            world.Configure(landscapeCatalog, world.Focus, distantView);
            world.CellReady += LoadTile;
            world.CellUnloading += UnloadTile;
            world.CopyReadyCells(ready);
            foreach (var notice in ready) LoadTile(notice);
            ready.Clear();
        }

        private void LoadTile(WorldCellNotification notice)
        {
            if (notice.Coordinate.y != 6 || notice.Coordinate.x is not (4 or 5) ||
                tiles.ContainsKey(notice.Coordinate)) return;
            var reference = notice.Coordinate.x == 4 ? west : east;
            var entry = new ForestPilotCellLease
            {
                Cell = notice.Cell,
                Handle = Addressables.LoadAssetAsync<GameObject>(reference.RuntimeKey)
            };
            tiles.Add(notice.Coordinate, entry);
            Loads++;
            entry.Handle.Completed += operation => FinishTile(notice.Coordinate, entry, operation);
        }

        private void FinishTile(Vector2Int coordinate, ForestPilotCellLease entry, AsyncOperationHandle<GameObject> operation)
        {
            if (!started || !tiles.TryGetValue(coordinate, out var current) || current != entry) return;
            if (operation.Status != AsyncOperationStatus.Succeeded || !entry.Cell || !operation.Result)
            {
                Error = "Forest content could not load at " + coordinate;
                Debug.LogError(Error, this);
                return;
            }
            entry.Root = Instantiate(operation.Result, Vector3.zero, Quaternion.identity, entry.Cell.transform);
            entry.Root.name = operation.Result.name;
            foreach (var tree in entry.Root.GetComponentsInChildren<ForestPilotTree>(true))
            {
                tree.Bind(this);
                if (fallen.TryGetValue(tree.Id, out var value)) tree.ApplyFall(value.yaw, value.tilt);
            }
            Physics.SyncTransforms();
        }

        private void UnloadTile(WorldCellNotification notice) => Release(notice.Coordinate);

        private void Release(Vector2Int coordinate)
        {
            if (!tiles.Remove(coordinate, out var entry)) return;
            if (entry.Root) { entry.Root.SetActive(false); Destroy(entry.Root); }
            if (entry.Handle.IsValid()) { Addressables.Release(entry.Handle); Releases++; }
        }

        internal bool RememberFall(string id, float yaw, float tilt) =>
            Active && fallen.TryAdd(id, new ForestPilotFall { id = id, yaw = yaw, tilt = tilt });

        internal ForestPilotFall[] CaptureFalls() => fallen.Values.OrderBy(entry => entry.id, StringComparer.Ordinal).ToArray();

        private void OnDisable()
        {
            if (!started) return;
            world.CellReady -= LoadTile;
            world.CellUnloading -= UnloadTile;
            started = false;
            if (!measuringBaseline)
            {
                if (sourceWater) sourceWater.enabled = true;
                if (sourceBridgeMarker) sourceBridgeMarker.enabled = true;
            }
            foreach (var coordinate in tiles.Keys.ToArray()) Release(coordinate);
        }
    }
}
