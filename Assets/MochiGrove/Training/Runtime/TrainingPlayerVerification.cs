#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Actor;
using MochiGrove.Gameplay.Runtime.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
namespace MochiGrove.Training.Runtime
{
    // Explicit diagnostic mode only. Normal players do not create this controller or synthetic devices.
    public sealed class TrainingPlayerVerification : MonoBehaviour
    {
        private TrainingEntry entry;
        private TrainingVerificationReport report;
        private Keyboard keyboard;
        private Mouse mouse;
        private InputSettings settings;
        private InputSettings.BackgroundBehavior previousBackground;
        private RenderTexture target;
        private readonly FrameTiming[] timing = new FrameTiming[1];
        private string output;
        private bool failed, finished;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartRequestedVerification()
        {
            if (!Debug.isDebugBuild || !System.Environment.GetCommandLineArgs().Contains("-trainingVerify")) return;
            var hosts = UnityEngine.Object.FindObjectsByType<TrainingEntry>(FindObjectsSortMode.None);
            if (hosts.Length != 1) { Debug.LogError("[TrainingVerify] Exactly one host required."); Application.Quit(1); return; }
            hosts[0].gameObject.AddComponent<TrainingPlayerVerification>();
        }
        private void Start()
        {
            entry = GetComponent<TrainingEntry>(); report = new TrainingVerificationReport();
            output = System.Environment.GetEnvironmentVariable("MOCHI_EVIDENCE_DIR");
            if (string.IsNullOrEmpty(output) || !Path.IsPathRooted(output)) { Debug.LogError("[TrainingVerify] External evidence path required."); Application.Quit(1); return; }
            Directory.CreateDirectory(output); Application.logMessageReceived += ObserveLog;
            settings = InputSystem.settings; previousBackground = settings.backgroundBehavior;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>(); mouse = InputSystem.AddDevice<Mouse>();
            target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32); target.Create();
            StartCoroutine(Run());
        }
        private IEnumerator Run()
        {
            yield return Wait(() => entry.Session?.Phase == TrainingPhase.Active && !entry.OperationActive && entry.World.IsSettled, 120, "initial readiness");
            if (failed) yield break;
            var actor = entry.Session.Actor; var dummy = entry.Session.Dummy;
            Place(actor, dummy.transform.position + new Vector3(-1, 0, -8));
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right));
            yield return new WaitForSeconds(0.2f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q));
            yield return Wait(() => actor.Interaction.IsCapturing, 3, "Q drawing capture");
            if (failed) yield break;
            Vector3 screen = entry.View.Camera.WorldToViewportPoint(dummy.transform.position + Vector3.up * 1.1f);
            Vector2 delta = new Vector2((screen.x - 0.5f) * 1080 * entry.View.Camera.aspect, (screen.y - 0.5f) * 1080);
            InputSystem.QueueStateEvent(mouse, new MouseState { delta = delta }.WithButton(MouseButton.Right));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return Wait(() => entry.Session.SpellHits > 0, 5, "projectile hit");
            if (failed) yield break;
            Place(actor, dummy.transform.position - Vector3.forward * 1.2f);
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left).WithButton(MouseButton.Right));
            yield return Wait(() => entry.Session.MeleeHits > 0, 3, "melee hit");
            if (failed) yield break;
            report.Hits(entry.Session.MeleeHits, entry.Session.SpellHits);
            InputSystem.QueueStateEvent(mouse, new MouseState()); InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            Render(); Capture("TrainingPlayer.png");
            for (int round = 0; round < 20; ++round)
            {
                if (entry.Session.Phase == TrainingPhase.Stopped)
                { entry.RequestStart(); yield return Wait(() => !entry.OperationActive && entry.Session.Phase == TrainingPhase.Active, 30, "re-enter"); }
                if (failed) yield break;
                entry.RequestReset(); yield return Wait(() => !entry.OperationActive && entry.Session.Phase == TrainingPhase.Active, 10, "reset");
                if (failed) yield break;
                for (int frame = 0; frame < 30; ++frame)
                {
                    Render(); FrameTimingManager.CaptureFrameTimings();
                    yield return null;
                    uint count = FrameTimingManager.GetLatestTimings(1, timing);
                    report.Frame(Time.unscaledDeltaTime * 1000, count > 0 ? timing[0].gpuFrameTime : 0);
                }
                entry.RequestExit(); yield return Wait(() => !entry.OperationActive && entry.Session.Phase == TrainingPhase.Stopped, 10, "exit");
                if (failed) yield break;
                if (!Check(entry.World.enabled && entry.World.LoadsStarted - entry.World.LoadsReleased == entry.World.ActiveCellCount, "world ownership/handle balance")) yield break;
                if (!Check(entry.InputModes.ActiveLeaseCount == 1 && entry.TimeService.ActiveLeaseCount == 1 && !entry.View.IsFrozen, "host-only lobby scopes")) yield break;
                if (!Check(UnityEngine.Object.FindObjectsByType<GameplayActor>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 0, "actor cleanup")) yield break;
                GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                report.Round();
            }
            report.Finish(null); Write(); finished = true;
            Debug.Log("[TrainingVerify] passed20 rounds with native input/combat and offscreen render requests.");
            Cleanup(); Application.Quit(0);
        }
        private IEnumerator Wait(Func<bool> condition, float seconds, string stage)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + seconds;
            while (!condition())
            {
                if (failed) yield break;
                if (entry.Session?.Error != null || Time.realtimeSinceStartupAsDouble > deadline)
                { Fail(stage + ": " + (entry.Session?.Error ?? "timeout")); yield break; }
                yield return null;
            }
        }
        private void Place(GameplayActor actor, Vector3 location)
        {
            actor.ResetState(); actor.Motor.Controller.enabled = false;
            actor.transform.SetPositionAndRotation(location + Vector3.up * 0.03f, Quaternion.identity);
            actor.Motor.ResetVelocity(); actor.Motor.Controller.enabled = true;
            UnityEngine.Physics.SyncTransforms(); entry.View.BindTarget(actor.CameraAnchor, true);
        }
        private void Render()
        {
            var request = new RenderPipeline.StandardRequest { destination = target };
            if (!RenderPipeline.SupportsRenderRequest(entry.View.Camera, request)) { Fail("render request unsupported"); return; }
            RenderPipeline.SubmitRenderRequest(entry.View.Camera, request);
        }
        private void Capture(string name)
        {
            var previous = RenderTexture.active; var image = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
            var canvas = UnityEngine.Object.FindObjectsByType<TrainingHUD>(FindObjectsSortMode.None).Single().GetComponent<Canvas>();
            var mode = canvas.renderMode; var camera = canvas.worldCamera; float distance = canvas.planeDistance;
            try
            {
                // Offscreen StandardRequest does not include ScreenSpaceOverlay. Only this diagnostic
                // capture borrows the canvas; the authored scene remains an overlay UI.
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = entry.View.Camera;
                canvas.planeDistance = entry.View.Camera.nearClipPlane + 0.5f; Canvas.ForceUpdateCanvases(); Render();
                RenderTexture.active = target; image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                image.Apply(); File.WriteAllBytes(Path.Combine(output, name), image.EncodeToPNG());
            }
            finally
            {
                canvas.renderMode = mode; canvas.worldCamera = camera; canvas.planeDistance = distance;
                RenderTexture.active = previous; UnityEngine.Object.Destroy(image);
            }
        }
        private bool Check(bool condition, string message) { if (!condition) Fail(message); return condition; }
        private void ObserveLog(string condition, string stack, LogType type)
        { if (!finished && !failed && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)) Fail(condition); }
        private void Fail(string message)
        {
            if (failed || finished) return;
            failed = true; report.Finish(message); Write(); Cleanup(); Application.Quit(1);
        }
        private void Write() => File.WriteAllText(Path.Combine(output, "training-player-verification.json"), JsonUtility.ToJson(report, true));
        private void Cleanup()
        {
            Application.logMessageReceived -= ObserveLog;
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
            if (settings != null) settings.backgroundBehavior = previousBackground;
            if (target != null) { target.Release(); UnityEngine.Object.Destroy(target); target = null; }
        }
        private void OnDestroy() => Cleanup();
    }
}
#endif
