using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.Gameplay.Runtime.View;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace MochiGrove.TitanMission.Integration
{
    public sealed class ForestPilotProbe : MonoBehaviour
    {
        [SerializeField] private TitanMissionHost host;
        [SerializeField] private ForestPilotPortraitCamera[] portraitCameras;
        private string output;
        private bool failed;
        private Keyboard keyboard;
        private Mouse mouse;
        private readonly FrameTiming[] GPU = new FrameTiming[1];
        private readonly List<(string Segment,int Frame,float Wall,double Cpu,double Gpu)> timing = new(9000);

        private IEnumerator Start()
        {
            output = ForestPilotContent.ProofPath();
            if (output == null) yield break;
            var options = System.Environment.GetCommandLineArgs();
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            yield return Wait(() => host.Ready && Screen.width == 1920 && Screen.height == 1080, 110,
                "Ready on streamed terrain at 1920 × 1080", false);
            if (failed) yield break;
            bool baseline = options.Contains("-forestPilotBaseline");
            if (!Check(host.ForestPilot.ActiveRoots == (baseline ? 0 : 2), "Expected two separately loaded forest roots")) yield break;
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            host.ScopeDevices(keyboard, mouse);
            if (options.Contains("-forestPilotReload"))
            {
                var loaded = FindAnyObjectByType<ForestPilotTree>();
                if (!Check(loaded && loaded.Fallen && loaded.Id == ForestPilotTree.PilotStableId &&
                    Mathf.Abs(loaded.Trunk.transform.up.y) < .42f && host.ForestPilot.FallenCount == 1,
                    "Fresh process retains the tree ID and fallen trunk collider")) yield break;
                Finish("reload");
                yield break;
            }

            if (options.Contains("-forestPilotDetour"))
            {
                yield return RunHardTreeProof();
                if (!failed) Finish("detour");
                yield break;
            }

            yield return CaptureAndMeasure(!options.Contains("-forestPilotBenchmarkOnly") &&
                !options.Contains("-forestPilotSkipPortraits"));
            if (baseline)
            {
                Finish("baseline");
                yield break;
            }
            if (!options.Contains("-forestPilotBenchmarkOnly"))
            {
                yield return RunCollisionProof();
                if (failed) yield break;
            }
            Finish(options.Contains("-forestPilotBenchmarkOnly") ? "benchmark" : "pilot");
        }

        private IEnumerator CaptureAndMeasure(bool capture)
        {
            var view = host.View.Camera;
            var originalPosition = view.transform.position;
            var originalRotation = view.transform.rotation;
            float originalFov = view.fieldOfView;
            CameraFreezeLease ownership = host.View.Freeze();
            try
            {
                yield return Measure("forest_B", new Vector2(2000,4773), new Vector2(2027,4785), new Vector2(2032,4799), 1.85f);
                yield return Measure("forest_core", new Vector2(1997,4781), new Vector2(2008,4814), new Vector2(2011,4832), 1.85f);
                yield return Measure("snow", new Vector2(2103,4840), new Vector2(2087,4864), new Vector2(2071,4883), 1.85f);
                yield return Measure("seam", new Vector2(2051,4740), new Vector2(2018,4731), new Vector2(2000,4730), 1.85f);
                using (var writer = new StreamWriter(Path.Combine(output, "frame-timing.csv")))
                {
                    writer.WriteLine("segment,frame,frame_ms,main_thread_ms,gpu_ms");
                    foreach (var sample in timing)
                        writer.WriteLine(FormattableString.Invariant(
                            $"{sample.Segment},{sample.Frame},{sample.Wall:F4},{sample.Cpu:F4},{sample.Gpu:F4}"));
                }
                if (!capture) yield break;

                var canvas = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude);
                foreach (var element in canvas) element.enabled = false;
                var hud = host.GetComponent<TitanSandboxHud>();
                if (hud) hud.enabled = false;
                foreach (var portrait in portraitCameras)
                {
                    view.fieldOfView = portrait.fieldOfView;
                    view.transform.SetPositionAndRotation(portrait.position, portrait.rotation);
                    yield return Shot(portrait.file);
                }
                foreach (var element in canvas) if (element) element.enabled = true;
                if (hud) hud.enabled = true;
            }
            finally
            {
                view.fieldOfView = originalFov;
                view.transform.SetPositionAndRotation(originalPosition, originalRotation);
                ownership.Dispose();
            }
        }

        private IEnumerator Measure(string name, Vector2 start, Vector2 end, Vector2 look, float height)
        {
            Pose(start, look, height, 1.3f);
            double begin = Time.realtimeSinceStartupAsDouble;
            while (Time.realtimeSinceStartupAsDouble - begin < 1.5) yield return null;
            begin = Time.realtimeSinceStartupAsDouble;
            int frame = 0;
            while (Time.realtimeSinceStartupAsDouble - begin < 7)
            {
                float progress = (float)(Time.realtimeSinceStartupAsDouble - begin) / 7;
                Pose(Vector2.Lerp(start, end, progress), look, height, 1.3f);
                FrameTimingManager.CaptureFrameTimings();
                bool sampled = FrameTimingManager.GetLatestTimings(1, GPU) == 1;
                timing.Add((name, frame++, Time.unscaledDeltaTime * 1000f,
                    sampled ? GPU[0].cpuMainThreadFrameTime : 0, sampled ? GPU[0].gpuFrameTime : 0));
                yield return null;
            }
        }

        private IEnumerator RunCollisionProof()
        {
            var small = FindAnyObjectByType<ForestPilotTree>();
            if (!Check(small && small.Trunk && !small.Fallen && small.Id == ForestPilotTree.PilotStableId,
                "A named small trunk starts upright")) yield break;
            var hardCollider = FindObjectsByType<CapsuleCollider>(FindObjectsInactive.Exclude)
                .SingleOrDefault(collider => collider.name == "v004/04_06/B-large-01");
            var bigObject = hardCollider ? hardCollider.gameObject : null;
            if (!Check(bigObject && bigObject.TryGetComponent<CapsuleCollider>(out _) &&
                !bigObject.TryGetComponent<ForestPilotTree>(out _), "The large tree has a solid trunk without a fall handler")) yield break;
            Vector3 tree = small.transform.position;
            var across = Ground(new Vector2(2039, 4737));
            host.Place(across + Vector3.up * .11f);
            yield return WalkTo(new Vector2(2022, 4731), 14);
            if (failed) yield break;
            if (!Check(host.Field.World.Definition.TryGetCell(host.Actor.transform.position, out var west) && west.x == 4,
                "Real WASD crosses from 05_06 to 04_06 on the dry trail")) yield break;

            var eggGround = Ground(new Vector2(2022.5f,4780));
            // The test fixes approach positions, then uses the same egg/action and Titan simulation as a player.
            host.Session.SetTitan(Ground(new Vector2(2036,4780)), false);
            host.Place(Ground(new Vector2(2020,4780)) + Vector3.up * .13f);
            yield return Wait(() => host.Field.HasFootSupport(host.Actor.transform.position), 8, "Actor has ground at the forest fixture", false);
            if (failed) yield break;
            yield return AimAndTap(Key.G, eggGround);
            if (!Check(host.Session.Data.sandbox.EggOnGround, "G places an egg off the trail in B" + (host.Session.Data.sandbox.EggOnGround ? "" : " · " + host.Message))) yield break;
            yield return Wait(() => small.Fallen, 15, "Titan movement contacts and fells the small tree", true);
            if (failed) yield break;
            if (!Check(Mathf.Abs(Vector3.Dot(small.Trunk.transform.up, Vector3.up)) < .42f &&
                host.ForestPilot.FallenCount == 1 && Vector3.Dot(bigObject.transform.up, Vector3.up) > .99f,
                "Fallen collider rotates once; the large trunk stays standing")) yield break;

            var camera = host.View.Camera;
            Vector3 position = camera.transform.position;
            Quaternion rotation = camera.transform.rotation;
            using (var hold = host.View.Freeze())
            {
                Pose(new Vector2(tree.x+4.4f,tree.z-6.6f), new Vector2(tree.x-1,tree.z+1), 1.75f, .9f);
                yield return Shot("07-fallen-tree.png");
            }
            camera.transform.SetPositionAndRotation(position, rotation);
            yield return Wait(() => host.Session.Data.sandbox.eggOwner is SandboxEggOwner.TheBlue or SandboxEggOwner.Nest,
                18, "The Blue goes on to recover the egg", true);
            if (failed) yield break;
            if (!Check(host.Save(false), "Pilot slot and tree state save successfully")) yield break;
            yield return RunCellReloadProof();
        }

        private IEnumerator RunCellReloadProof()
        {
            var world = host.Field.World;
            var content = host.ForestPilot;
            int loadedBefore = content.Loads;
            int releasedBefore = content.Releases;
            if (!Check(host.SetPanel(PlayerPanel.WorldMap) == PlayerCommandResult.Ok,
                "Pause mission while a test focus exercises the streamer")) yield break;

            var originalFocus = world.Focus;
            var anchor = new GameObject("Forest pilot proof focus");
            var away = world.Definition.CellBounds(new Vector2Int(1, 6)).center;
            anchor.transform.position = away;
            try
            {
                world.SetFocus(anchor.transform);
                yield return Wait(() => content.ActiveRoots == 0 && world.IsReadyAt(away), 55,
                    "Both pilot content roots release when the streamed focus moves away", false);
                if (failed) yield break;
                if (!Check(content.Releases == releasedBefore + 2 && content.FallenCount == 1,
                    "Two content handles were released while the fallen tree stayed in memory")) yield break;

                world.SetFocus(originalFocus);
                yield return Wait(() => world.IsSettled && content.ActiveRoots == 2, 55,
                    "Both pilot content roots load again with the terrain cells", false);
                if (failed) yield break;
                var tree = FindAnyObjectByType<ForestPilotTree>();
                Check(content.Loads == loadedBefore + 2 && tree && tree.Fallen &&
                    tree.Id == ForestPilotTree.PilotStableId && Mathf.Abs(tree.Trunk.transform.up.y) < .42f,
                    "Streamed return restores the fallen collider with the same tree ID");
            }
            finally
            {
                if (world.Focus == anchor.transform) world.SetFocus(originalFocus);
                Destroy(anchor);
                host.SetPanel(PlayerPanel.None);
            }
        }

        private IEnumerator RunHardTreeProof()
        {
            var collider = FindObjectsByType<CapsuleCollider>(FindObjectsInactive.Exclude)
                .SingleOrDefault(item => item.name == "v004/04_06/B-large-01");
            if (!Check(collider && !collider.TryGetComponent<ForestPilotTree>(out _),
                "Hard tree retains its authored trunk collider")) yield break;
            Vector3 origin = Ground(new Vector2(2023,4784));
            Vector3 egg = Ground(new Vector2(2010.75f,4784));
            Vector3 line = egg - origin;
            line.y = 0;
            if (!Check(Physics.SphereCast(origin + Vector3.up * 2.5f, 1.5f, line.normalized,
                out var straightHit, line.magnitude, 1, QueryTriggerInteraction.Ignore) &&
                straightHit.collider == collider, "The direct approach is blocked by the large trunk"))
                yield break;

            host.Session.SetTitan(origin, false);
            host.Place(Ground(new Vector2(2009,4784)) + Vector3.up * .13f);
            yield return Wait(() => host.Field.HasFootSupport(host.Actor.transform.position), 8, "Actor has ground in the detour fixture", false);
            if (failed) yield break;
            yield return AimAndTap(Key.G, egg);
            if (!Check(host.Session.Data.sandbox.EggOnGround, "G places a lure beyond the large tree")) yield break;

            float maximumDetour = 0;
            var stopAt = Time.realtimeSinceStartupAsDouble + 35;
            while (host.Session.Data.sandbox.eggOwner == SandboxEggOwner.Ground &&
                Time.realtimeSinceStartupAsDouble < stopAt)
            {
                maximumDetour = Mathf.Max(maximumDetour, Mathf.Abs(host.Session.Data.titan.z - origin.z));
                yield return null;
            }
            if (!Check(host.Session.Data.sandbox.eggOwner is SandboxEggOwner.TheBlue or SandboxEggOwner.Nest,
                $"Titan recovers the lure after going around the hard trunk. Lateral deviation {maximumDetour:F2} m"))
                yield break;
            Check(maximumDetour > 1.6f && host.ForestPilot.FallenCount == 0 &&
                Vector3.Dot(collider.transform.up, Vector3.up) > .99f, "Titan detours without felling the large tree");
        }

        private Vector3 Ground(Vector2 location)
        {
            if (!host.Field.World.TryGetGround(new Vector3(location.x, 0, location.y), out var hit))
                throw new InvalidOperationException($"Missing ground at {location}");
            return hit.point;
        }

        private void Pose(Vector2 from, Vector2 target, float height, float targetHeight)
        {
            var at = Ground(from) + Vector3.up * height;
            host.View.Camera.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Ground(target) + Vector3.up * targetHeight - at));
        }

        private IEnumerator WalkTo(Vector2 target, float seconds)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + seconds;
            Vector3 heading = default;
            while (Time.realtimeSinceStartupAsDouble < deadline)
            {
                var remaining = new Vector3(target.x, 0, target.y) - host.Actor.transform.position;
                remaining.y = 0;
                if (remaining.magnitude < 1) break;
                heading = remaining;
                host.View.AlignHeading(heading);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.LeftShift));
                yield return null;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Check(new Vector2(host.Actor.transform.position.x-target.x,host.Actor.transform.position.z-target.y).magnitude < 1.4f,
                "Normal movement reaches the planned crossing point");
        }

        private IEnumerator AimAndTap(Key key, Vector3 point)
        {
            var camera = host.View.Camera.transform;
            var previous = camera.position;
            var facing = camera.rotation;
            using (var hold = host.View.Freeze())
            {
                var eyes = host.Actor.transform.position + Vector3.up * 1.65f;
                camera.SetPositionAndRotation(eyes, Quaternion.LookRotation(point-eyes));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                camera.SetPositionAndRotation(previous, facing);
            }
        }

        private IEnumerator Shot(string name)
        {
            yield return null;
            yield return null;
            ScreenCapture.CaptureScreenshot(Path.Combine(output, name));
            yield return null;
            yield return null;
        }

        private IEnumerator Wait(Func<bool> value, float seconds, string label, bool gameState)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + seconds;
            while (!value() && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            if (gameState && !value()) File.WriteAllText(Path.Combine(output,"state-at-failure.json"), JsonUtility.ToJson(host.Session.Capture(),true));
            Check(value(), label);
        }

        private bool Check(bool okay, string label)
        {
            File.AppendAllText(Path.Combine(output, "checks.txt"), (okay ? "PASS " : "FAIL ") + label + System.Environment.NewLine);
            if (okay) return true;
            failed = true;
            Debug.LogError("[Forest pilot] " + label);
            Application.Quit(3);
            return false;
        }

        private void Finish(string name)
        {
            if (!host.Save(false)) { Check(false, "Unable to save the proof slot"); return; }
            File.WriteAllText(Path.Combine(output, name + "-pass.txt"), $"{host.ForestPilot.ActiveRoots} roots; {host.ForestPilot.FallenCount} fallen");
            Application.Quit();
        }

        private void OnDestroy()
        {
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
        }
    }
}
