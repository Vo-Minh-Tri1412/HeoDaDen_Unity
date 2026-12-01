using System;
using System.Collections;
using System.IO;
using System.Linq;
using MochiGrove.World.Runtime;
using MochiGrove.World.Runtime.EnvironmentCorridor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MochiGrove.World.Editor.BiomeCover
{
    [InitializeOnLoad]
    internal static class BiomeCoverageProof
    {
        private static IEnumerator routine;
        private static double nextStep;

        static BiomeCoverageProof()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode ||
                    string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("MOCHI_BIOME_TAKE"))) return;
                routine = Inspect();
                EditorApplication.update += Advance;
            };
        }

        public static void Run()
        {
            var take = System.Environment.GetEnvironmentVariable("MOCHI_BIOME_TAKE");
            EditorSceneManager.OpenScene(take == "meadow" ? IslandBiomeBaker.MeadowScene :
                "Assets/MochiGrove/World/BiomeCover/IslandBiomeCover.unity");
            EditorApplication.EnterPlaymode();
        }

        private static void Advance()
        {
            if (EditorApplication.timeSinceStartup < nextStep) return;
            try
            {
                if (routine.MoveNext()) { nextStep = EditorApplication.timeSinceStartup + .002; return; }
                EditorApplication.update -= Advance;
                EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                EditorApplication.update -= Advance;
                EditorApplication.Exit(2);
            }
        }

        private static IEnumerator Inspect()
        {
            var output = System.Environment.GetEnvironmentVariable("MOCHI_BIOME_PROOF");
            Directory.CreateDirectory(output);
            bool meadow = System.Environment.GetEnvironmentVariable("MOCHI_BIOME_TAKE") == "meadow";
            var world = Object.FindAnyObjectByType<WorldBootstrap>();
            var art = Object.FindAnyObjectByType<CorridorPresentation>();
            var camera = Camera.main;
            double timeout = EditorApplication.timeSinceStartup + 120;
            while (!world.Ready || !world.Streamer.IsSettled || art && art.PendingCellCount > 0)
            {
                if (EditorApplication.timeSinceStartup > timeout)
                    throw new TimeoutException(world.Streamer.LastError ?? (art ? art.LastError : "World did not load."));
                yield return null;
            }
            world.Explorer.ControlsEnabled = false;
            camera.farClipPlane = 4700;
            var poses = meadow ? new[]
            {
                ("terraces-overlook", 826f,1567f,67f,788f,1628f,2f,49f),
                ("terraces-riverbank", 823f,1610f,1.72f,776f,1643f,3.3f,59f),
                ("terraces-fields", 806f,1641f,1.72f,766f,1658f,4f,57f),
                ("terraces-crossing", 811f,1605f,1.72f,813f,1646f,2f,60f)
            } : new[]
            {
                ("forest-sward", 1764f,2248f,1.72f,1768f,2258f, -.55f,57f),
                ("forest-wide", 1636f,2824f,1.72f,1627f,2864f,2f,62f),
                ("snow-biome", -1260f,4712f,1.72f,-1251f,4747f,3.1f,60f),
                ("forest-other-cell", 3876f,1704f,1.72f,3890f,1715f,1f,62f),
                ("snow-other-cell", -2172f,4776f,1.72f,-2188f,4801f,2f,60f)
            };

            var rt = new RenderTexture(1600,900,24);
            rt.Create();
            camera.targetTexture = rt;
            var attached = new System.Collections.Generic.List<WorldCellNotification>();
            foreach (var (name,x,z,height,tx,tz,subject,fov) in poses)
            {
                IEnumerator move = world.Streamer.Teleport(world.Explorer.transform,new Vector3(x,0,z));
                while (move.MoveNext()) yield return move.Current;
                timeout = EditorApplication.timeSinceStartup + 75;
                while (!world.Streamer.IsSettled || art && art.PendingCellCount > 0)
                {
                    if (EditorApplication.timeSinceStartup > timeout) throw new TimeoutException("Tile failed to settle: " + name);
                    yield return null;
                }
                if (art && art.LastError != null) throw new InvalidOperationException(art.LastError);
                if (!world.Streamer.TryGetGround(new Vector3(x,0,z),out var start) ||
                    !world.Streamer.TryGetGround(new Vector3(tx,0,tz),out var aim))
                    throw new InvalidOperationException("Missing ground at " + name);
                if (meadow && Physics.Raycast(start.point+Vector3.up*25,Vector3.down,out var shell,26))
                    start= shell.collider is MeshCollider && shell.point.y-start.point.y<4 ? shell : start;
                var eye=start.point+Vector3.up*height;
                camera.fieldOfView=fov;
                camera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim.point+Vector3.up*subject-eye));
                for(int warm=0;warm<8;warm++) {camera.Render();yield return null;}
                var prior=RenderTexture.active;
                RenderTexture.active=rt;
                var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();
                File.WriteAllBytes(Path.Combine(output,name+".jpg"),image.EncodeToJPG(95));
                Object.DestroyImmediate(image);RenderTexture.active=prior;
                world.Streamer.CopyReadyCells(attached);
                var active = attached.FirstOrDefault(cell => cell.Cell.Collider == start.collider).Cell;
                Debug.Log($"BIOME CAPTURE {name} at {eye}; active leases {art?.BoundCellCount}, pending {art?.PendingCellCount}, sampled trees {active?.Terrain.terrainData.treeInstanceCount}.");
            }
            camera.targetTexture=null;
            rt.Release();
            Object.DestroyImmediate(rt);
            Debug.Log("BIOME PROOF COMPLETE");
        }
    }
}
