using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using MochiGrove.Gameplay.Runtime.View;
using MochiGrove.World.Runtime;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime
{
    internal sealed class FoundationMeadowVerification
    {
        private readonly WorldStreamer world;
        private readonly Behaviour surface;
        private readonly ThirdPersonView view;
        private readonly string output;
        private readonly Func<bool, string, bool> check;
        private readonly List<WorldCellNotification> ready = new List<WorldCellNotification>();
        private static readonly Vector2Int Meadow = new Vector2Int(4, 3);

        internal FoundationMeadowVerification(WorldStreamer world, Behaviour surface, ThirdPersonView view,
            string output, Func<bool, string, bool> check)
        {
            this.world = world;
            this.surface = surface;
            this.view = view;
            this.output = output;
            this.check = check;
        }

        internal IEnumerator Run(Vector3 probe)
        {
            yield return WaitFor(() => world.IsSettled, 35);
            var firstCell = ReadyMeadow();
            if (!check(surface && surface.enabled && world.IsSettled && IsPreview(firstCell),
                    "local Meadow terrain material applied to a ready cell")) yield break;
            var firstPreview = firstCell.Terrain.terrainData;
            float previewDistance = firstCell.Terrain.basemapDistance;
            if (!check(world.TryGetGround(probe, out var texturedGround), "terrain collider ready after material override"))
                yield break;

            surface.enabled = false;
            var original = firstCell.Terrain.terrainData;
            if (!check(firstCell.CollisionReady && original != firstPreview && previewDistance < firstCell.Terrain.basemapDistance &&
                    world.TryGetGround(probe, out var baseGround) && Vector3.Distance(baseGround.point, texturedGround.point) < .005f,
                    "Meadow restores original render, basemap transition and collider data"))
                yield break;
            yield return Capture("Meadow-A-original.png");
            view.Rotate(new Vector2(0, -300));
            yield return Capture("Meadow-A-close.png");
            surface.enabled = true;
            if (!check(IsPreview(firstCell) && firstCell.Terrain.terrainData != firstPreview &&
                    firstCell.Terrain.terrainData != original &&
                    Mathf.Approximately(firstCell.Terrain.basemapDistance, previewDistance),
                    "reenabling Meadow owns a fresh copy")) yield break;
            yield return Capture("Meadow-B-close.png");
            view.Rotate(new Vector2(0, 300));
            yield return Capture("Meadow-B-textured.png");

            var ownerFocus = world.Focus;
            var visitor = new GameObject("Meadow streaming proof focus");
            var destination = new Vector2Int(Meadow.x - world.Definition.RetainRadius - 1, Meadow.y);
            visitor.transform.position = world.Definition.CellBounds(destination).center;
            try
            {
                world.SetFocus(visitor.transform);
                yield return WaitFor(() => world.IsSettled && !ReadyMeadow(), 40);
                if (!check(world.IsSettled && !ReadyMeadow(), "Meadow releases its cell when travelling beyond retention"))
                    yield break;
                world.SetFocus(ownerFocus);
                yield return WaitFor(() => world.IsSettled && IsPreview(ReadyMeadow()), 40);
                var restored = ReadyMeadow();
                if (!check(world.IsSettled && IsPreview(restored) && world.TryGetGround(probe, out var reloadedGround) &&
                        Vector3.Distance(reloadedGround.point, texturedGround.point) < .005f,
                        "Meadow reapplies texture after streaming reload with matching collision")) yield break;
                File.WriteAllText(Path.Combine(output, "Meadow-pass.txt"),
                    "Original/override raycast difference under 5 mm; unload, reload and rebound passed.");
            }
            finally
            {
                if (world.Focus != ownerFocus) world.SetFocus(ownerFocus);
                UnityEngine.Object.Destroy(visitor);
            }
        }

        private WorldCell ReadyMeadow()
        {
            world.CopyReadyCells(ready);
            foreach (var cell in ready)
                if (cell.Coordinate == Meadow) return cell.Cell;
            return null;
        }

        private IEnumerator Capture(string name)
        {
            yield return new WaitForSecondsRealtime(.45f);
            ScreenCapture.CaptureScreenshot(Path.Combine(output, name));
            yield return null;
            yield return null;
        }

        private static bool IsPreview(WorldCell cell) => cell && cell.CollisionReady &&
            cell.Terrain.terrainData.name.EndsWith(" (Meadow surface)", StringComparison.Ordinal);

        private static IEnumerator WaitFor(Func<bool> ready, double seconds)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + seconds;
            while (!ready() && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
        }
    }
}
