using System;
using System.Collections;
using System.IO;
using System.Linq;
using MochiGrove.Environment.Integration;
using MochiGrove.Environment.Runtime;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace MochiGrove.Training.Runtime
{
    // Scene-wired development scenario. Normal players never activate it or create synthetic input.
    public sealed class EnvironmentPlayerVerification : MonoBehaviour
    {
        [SerializeField] private TrainingEntry entry;
        [SerializeField] private EnvironmentBody water;
        [SerializeField] private EnvironmentThermalEmitter coldDevice;
        [SerializeField] private GameObject benchmarkBodyPrefab;
        [SerializeField] private ThermalSourceProfile benchmarkSource;
        private EnvironmentVerificationReport report;
        private readonly IThermalInfluence[] stressSources = new IThermalInfluence[8];
        private readonly Vector3[] stressPositions = new Vector3[8];
        private Keyboard keyboard;
        private Mouse mouse;
        private InputSettings.BackgroundBehavior previousBackground;
        private UnityEngine.InputSystem.Utilities.ReadOnlyArray<InputDevice>? previousDevices;
        private bool previousFocusPause, requested, failed, completed, configured;
        private string output;
        private GameObject spawned;
        private ProfilerRecorder recorder;
        private ProfilerRecorder[] stageRecorders;
        private int previousVSync, previousFrameRate;
        private CastSpikeReport castReport;
        private ProfilerRecorder[] castRecorders;
        private bool measuringCast;
        private void Start()
        {
            requested = Debug.isDebugBuild && System.Environment.GetCommandLineArgs().Contains("-environmentVerify");
            if (!requested) { enabled = false; return; }
            report = new EnvironmentVerificationReport();
            output = System.Environment.GetEnvironmentVariable("MOCHI_EVIDENCE_DIR");
            if (string.IsNullOrEmpty(output) || !Path.IsPathRooted(output) || entry == null || water == null || coldDevice == null || benchmarkBodyPrefab == null || benchmarkSource == null)
            { Debug.LogError("[EnvironmentVerify] Explicit bindings/external output required."); Application.Quit(1); return; }
            Directory.CreateDirectory(output);
            var arguments = System.Environment.GetCommandLineArgs(); int fpsIndex = Array.IndexOf(arguments, "-environmentFps"); int fps = 60;
            if (fpsIndex >= 0 && (fpsIndex + 1 >= arguments.Length || !int.TryParse(arguments[fpsIndex + 1], out fps) || (fps != 30 && fps != 60 && fps != 120)))
            { Debug.LogError("[EnvironmentVerify] -environmentFps must be30,60 or120."); Application.Quit(1); return; }
            previousVSync = QualitySettings.vSyncCount; previousFrameRate = Application.targetFrameRate;
            previousFocusPause = entry.PauseOnFocusLoss; previousBackground = InputSystem.settings.backgroundBehavior;
            previousDevices = entry.Controls.Actions.devices; configured = true; entry.PauseOnFocusLoss = false;
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = fps; report.FrameRate(fps);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>(); mouse = InputSystem.AddDevice<Mouse>(); Application.logMessageReceived += ObserveLog;
            entry.Controls.Actions.devices = new InputDevice[] { keyboard, mouse };
            if (arguments.Contains("-castPerformanceVerify")) { castReport = new CastSpikeReport(); StartCoroutine(RunCastPerformance()); }
            else StartCoroutine(Run());
        }
        private void LateUpdate()
        {
            if (measuringCast && castRecorders != null)
                castReport.Frame(Time.unscaledDeltaTime * 1000, castRecorders[0].LastValue * 1e-6, castRecorders[1].LastValue * 1e-6, castRecorders[2].LastValue * 1e-6);
        }
        private IEnumerator RunCastPerformance()
        {
            yield return Wait(() => !entry.OperationActive && entry.Session?.Phase == TrainingPhase.Active && entry.World.IsSettled, 120, "cast profiling readiness");
            if (failed) yield break;
            string[] names = { "MochiGrove.Gameplay.ProjectilePrepare", "MochiGrove.Gameplay.ProjectileFlight", "MochiGrove.Environment.Step" };
            castRecorders = new ProfilerRecorder[names.Length];
            for (int i = 0; i < names.Length; ++i)
            {
                castRecorders[i] = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, names[i], 1,
                    ProfilerRecorderOptions.StartImmediately | ProfilerRecorderOptions.WrapAroundWhenCapacityReached | ProfilerRecorderOptions.SumAllSamplesInFrame);
                if (!Check(castRecorders[i].Valid, "cast marker unavailable: " + names[i])) yield break;
            }
            var actor = entry.Session.Actor; var dummy = entry.Session.Dummy;
            actor.ResetState(); actor.Motor.Controller.enabled = false;
            actor.transform.SetPositionAndRotation(dummy.transform.position + new Vector3(-1, 0.03f, -8), Quaternion.identity);
            actor.Motor.Controller.enabled = true; UnityEngine.Physics.SyncTransforms(); entry.View.BindTarget(actor.CameraAnchor, true);
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right)); yield return new WaitForSeconds(0.2f);
            InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(-30, 0) }.WithButton(MouseButton.Right)); yield return new WaitForSeconds(0.4f);
            for (int shot = 0; shot < 3; ++shot)
            {
                int hits = entry.Session.SpellHits;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q)); yield return Wait(() => actor.Interaction.IsCapturing, 5, "profile drawing");
                if (failed) yield break;
                Vector3 point = entry.View.Camera.WorldToViewportPoint(dummy.transform.position + Vector3.up * 1.1f);
                var delta = new Vector2((point.x - 0.5f) * 1080 * entry.View.Camera.aspect, (point.y - 0.5f) * 1080);
                InputSystem.QueueStateEvent(mouse, new MouseState { delta = delta }.WithButton(MouseButton.Right)); yield return null;
                // No captures or diagnostic writes inside the measured release/flight/impact window.
                measuringCast = true; InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return Wait(() => entry.Session.SpellHits > hits && actor.ActiveProjectiles == 0 && entry.Environment.Simulation.ActiveSourceCount == 0, 10, "profile real impact");
                if (failed) yield break;
                yield return new WaitForSeconds(1); measuringCast = false;
                if (!Check(mouse.rightButton.isPressed && entry.Environment.Ready, "profile aim/world continuity")) yield break;
                castReport.Shot(); yield return new WaitForSeconds(0.2f);
            }
            castReport.Finish(null); File.WriteAllText(Path.Combine(output, "cast-performance.json"), JsonUtility.ToJson(castReport, true));
            completed = true; Cleanup(); Application.Quit(0);
        }
        private IEnumerator Run()
        {
            Progress("initial readiness");
            yield return Wait(() => !entry.OperationActive && entry.Session?.Phase == TrainingPhase.Active && entry.World.IsSettled, 120, "initial readiness");
            if (failed) yield break;
            Progress("native drawing");
            var actor = entry.Session.Actor; var dummy = entry.Session.Dummy;
            actor.ResetState(); actor.Motor.Controller.enabled = false;
            actor.transform.SetPositionAndRotation(dummy.transform.position + new Vector3(-1, 0.03f, -8), Quaternion.identity);
            actor.Motor.Controller.enabled = true; UnityEngine.Physics.SyncTransforms(); entry.View.BindTarget(actor.CameraAnchor, true);
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right)); yield return new WaitForSeconds(0.2f);
            InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(-30, 0) }.WithButton(MouseButton.Right));
            yield return new WaitForSeconds(0.4f);
            if (!Check(entry.Environment.Ready, "world must remain ready after turning the character")) yield break;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q)); yield return Wait(() => actor.Interaction.IsCapturing, 5, "drawing");
            if (failed) yield break;
            Vector3 aim = entry.View.Camera.WorldToViewportPoint(dummy.transform.position + Vector3.up * 1.1f);
            Vector2 delta = new Vector2((aim.x - 0.5f) * 1080 * entry.View.Camera.aspect, (aim.y - 0.5f) * 1080);
            InputSystem.QueueStateEvent(mouse, new MouseState { delta = delta }.WithButton(MouseButton.Right)); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return Wait(() => actor.ActiveProjectiles > 0, 3, "visible projectile launch");
            if (failed) yield break;
            if (!Check(mouse.rightButton.isPressed, "aim must remain physically held when releasing Q")) yield break;
            yield return new WaitForSeconds(0.12f); // Capture after the core has cleared the character silhouette.
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "FrostFlight.png")); yield return null; yield return null;
            yield return Wait(() => entry.Session.SpellHits > 0 && entry.Environment.Simulation.ActiveSourceCount == 0, 10, "real drawn impact");
            if (failed) yield break;
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "FrostImpact.png")); yield return null; yield return null;
            if (failed) yield break;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            Vector3 middle = Vector3.Lerp(actor.transform.position + Vector3.up * 1.15f, dummy.transform.position + Vector3.up * 1.1f, 0.5f);
            bool fields = entry.Environment.TryReadAir(middle, out var air) && air.TemperatureCelsius < 20 && entry.Environment.TryReadSurface(middle, out var soil) && soil.TemperatureCelsius < 20;
            if (!Check(fields, "terrain/air thermal response")) yield break;
            coldDevice.SetEmitting(true); yield return Wait(() => entry.Environment.TryReadBody(water, out var phase) && phase.Phase == ThermalPhase.Solid, 10, "nonmagic water phase");
            if (failed) yield break;
            coldDevice.SetEmitting(false); report.Functional(true, true, fields);
            Progress("functional checks passed");
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "EnvironmentPlayer.png"));
            yield return null; yield return null; // Let screenshot capture finish while actor/presentation still exists.
            entry.RequestExit(); yield return Wait(() => !entry.OperationActive && entry.Session.Phase == TrainingPhase.Stopped, 10, "first exit");
            if (failed) yield break;
            int baselineBodies = entry.Environment.BodyCount;
            for (int round = 0; round < 20; ++round)
            {
                Progress("training cycle " + round);
                entry.RequestStart(); yield return Wait(() => !entry.OperationActive && entry.Session.Phase == TrainingPhase.Active, 20, "enter");
                if (failed) yield break;
                entry.RequestReset(); yield return Wait(() => !entry.OperationActive && entry.Session.Phase == TrainingPhase.Active, 10, "reset");
                if (failed) yield break;
                entry.RequestExit(); yield return Wait(() => !entry.OperationActive && entry.Session.Phase == TrainingPhase.Stopped, 10, "exit");
                if (failed || !Check(entry.Environment.BodyCount == baselineBodies && entry.Environment.Simulation.ActiveSourceCount == 0, "body/source cleanup")) yield break;
                report.RoundTraining();
            }
            var focus = entry.World.Focus; Vector3 original = focus.position;
            for (int round = 0; round < 20; ++round)
            {
                Progress("streaming cycle " + round);
                bool arrived = false;
                yield return entry.World.Teleport(focus, new Vector3(-5000, 0, 1000), ok => arrived = ok);
                yield return Wait(() => entry.World.IsSettled, 60, "far streaming");
                if (failed || !Check(arrived, "far teleport: phase=" + entry.Session.Phase + ", focusSame=" + (focus == entry.World.Focus) + ", transitioning=" + entry.World.IsTransitioning + ", worldError=" + entry.World.LastError)) yield break;
                yield return entry.World.Teleport(focus, original, ok => arrived = ok);
                yield return Wait(() => entry.World.IsSettled, 60, "return streaming");
                if (failed || !Check(arrived && entry.World.LoadsStarted - entry.World.LoadsReleased == entry.World.ActiveCellCount, "stream handle balance")) yield break;
                report.RoundStreaming();
            }
            entry.RequestStart(); yield return Wait(() => !entry.OperationActive && entry.Session.Phase == TrainingPhase.Active, 20, "benchmark enter");
            if (failed) yield break;
            Progress("preparing benchmark");
            PrepareBenchmark();
            if (failed) yield break;
            entry.Environment.BeforeThermalStep += FeedStress;
            Progress("benchmark warmup");
            for (int frame = 0; frame < 180; ++frame) { if (failed) yield break; yield return null; }
            recorder = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "MochiGrove.Environment.Step", 1,
                ProfilerRecorderOptions.StartImmediately | ProfilerRecorderOptions.WrapAroundWhenCapacityReached | ProfilerRecorderOptions.SumAllSamplesInFrame);
            if (!Check(recorder.Valid, "environment profiler marker availability")) yield break;
            string[] markerNames = { "BodyPoses", "Contacts", "AirOccupancy", "Influence", "Stability", "InputCommit", "HeatTransfer", "Outcomes" };
            stageRecorders = new ProfilerRecorder[markerNames.Length]; var stages = new EnvironmentStageProfile[markerNames.Length];
            for (int i = 0; i < markerNames.Length; ++i)
            {
                string name = "MochiGrove.Environment." + markerNames[i]; stages[i] = new EnvironmentStageProfile(name);
                stageRecorders[i] = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, name, 1,
                    ProfilerRecorderOptions.StartImmediately | ProfilerRecorderOptions.WrapAroundWhenCapacityReached | ProfilerRecorderOptions.SumAllSamplesInFrame);
                if (!Check(stageRecorders[i].Valid, "profiler marker unavailable: " + name)) yield break;
            }
            report.Stages(stages); long allocated = entry.Environment.TotalStepAllocatedBytes;
            report.Load(entry.Environment.BodyCount, entry.Environment.Simulation.ActiveNodeCount);
            Progress("benchmark measurement");
            for (int frame = 0; frame < 1200; ++frame)
            {
                if (failed) yield break; yield return null;
                report.Frame(Time.unscaledDeltaTime * 1000, recorder.LastValue * 1e-6);
                for (int i = 0; i < stageRecorders.Length; ++i) stages[i].Frame(stageRecorders[i].LastValue * 1e-6);
                long nextAllocation = entry.Environment.TotalStepAllocatedBytes; report.Allocation(nextAllocation - allocated); allocated = nextAllocation;
            }
            CleanupStress();
            if (failed) yield break;
            report.Finish(null, true); Write(); completed = true; Debug.Log("[EnvironmentVerify] Functional/lifecycle scenario completed. Performance result is in report, not inferred.");
            Cleanup(); Application.Quit(0);
        }
        private void PrepareBenchmark()
        {
            var host = entry.Environment;
            // Diagnostic runtime instantiation of an authored prefab, never runtime UI/layout generation.
            spawned = new GameObject("OwnedEnvironmentBenchmarkSpawns"); spawned.transform.SetParent(transform, false);
            Vector3 centre = water.transform.position + Vector3.right * 12;
            int required = 512 - host.BodyCount;
            Progress("spawning benchmark bodies");
            for (int i = 0; i < required; ++i)
            {
                var point = centre + new Vector3((i % 22) * 0.4f, 2, (i / 22) * 0.4f);
                var body = Instantiate(benchmarkBodyPrefab, point, Quaternion.identity, spawned.transform);
                foreach (var visual in body.GetComponentsInChildren<Renderer>()) visual.enabled = false;
                host.BindHierarchy(body.transform, new Guid(i + 1, 0x0777, 0x0114, new byte[8]));
            }
            Progress("preparing benchmark air/surface pages");
            host.PrepareArea(new Bounds(centre + new Vector3(3, 30, 3), new Vector3(44, 60, 44)));
            Progress("opening benchmark sources");
            for (int i = 0; i < stressSources.Length; ++i)
            {
                var point = centre + new Vector3((i % 4) * 2, 2.5f, (i / 4) * 4); stressPositions[i] = point;
                var profile = benchmarkSource.Snapshot();
                var result = host.Influences.TryOpen(new SourceIdentity(new Guid(i + 1, 0x0778, 0x0114, new byte[8]), 1), profile, new Bounds(point, Vector3.one * profile.Radius * 2), out stressSources[i]);
                if (!Check(result == ThermalFailure.None, "benchmark source admission: " + result)) return;
            }
        }
        private void FeedStress(long tick)
        {
            for (int i = 0; i < stressSources.Length; ++i)
            {
                var result = stressSources[i].Apply(new SweptInfluenceInterval(stressPositions[i], stressPositions[i], 1.0 / 60));
                if (result != ThermalFailure.None) { Fail("benchmark source execution: " + result); return; }
            }
        }
        private void CleanupStress()
        {
            if (recorder.Valid) recorder.Dispose();
            if (stageRecorders != null) { foreach (var stage in stageRecorders) if (stage.Valid) stage.Dispose(); stageRecorders = null; }
            if (entry != null && entry.Environment != null)
            {
                entry.Environment.BeforeThermalStep -= FeedStress;
                foreach (var source in stressSources) source?.Dispose();
                if (entry.Environment.Ready) entry.Environment.Simulation.Flush();
            }
            if (spawned != null) Destroy(spawned); spawned = null;
        }
        private IEnumerator Wait(Func<bool> condition, float seconds, string phase)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + seconds;
            while (!condition())
            {
                if (failed) yield break;
                if (entry.Environment.LastError != null || Time.realtimeSinceStartupAsDouble > deadline) { Fail(phase + ": " + (entry.Environment.LastError ?? "timeout")); yield break; }
                yield return null;
            }
        }
        private bool Check(bool condition, string message) { if (!condition) Fail(message); return condition; }
        private void ObserveLog(string message, string trace, LogType type) { if (!completed && !failed && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)) Fail(message); }
        private void Fail(string message)
        {
            if (failed || completed) return; failed = true; report.Finish(message, false); Write();
            if (castReport != null) { castReport.Finish(message); File.WriteAllText(Path.Combine(output, "cast-performance.json"), JsonUtility.ToJson(castReport, true)); }
            Cleanup(); Application.Quit(1);
        }
        private void Write() => File.WriteAllText(Path.Combine(output, "environment-player-verification.json"), JsonUtility.ToJson(report, true));
        private void Progress(string stage) { report.Stage(stage); Write(); Debug.Log("[EnvironmentVerify] " + stage); }
        private void Cleanup()
        {
            if (!configured) return; Application.logMessageReceived -= ObserveLog; CleanupStress();
            measuringCast = false;
            if (castRecorders != null) { foreach (var counter in castRecorders) if (counter.Valid) counter.Dispose(); castRecorders = null; }
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard); if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
            InputSystem.settings.backgroundBehavior = previousBackground; if (entry != null) entry.PauseOnFocusLoss = previousFocusPause;
            if (entry != null && entry.Controls != null && entry.Controls.Actions != null) entry.Controls.Actions.devices = previousDevices;
            QualitySettings.vSyncCount = previousVSync; Application.targetFrameRate = previousFrameRate; configured = false;
        }
        private void OnDestroy() => Cleanup();
    }
}
