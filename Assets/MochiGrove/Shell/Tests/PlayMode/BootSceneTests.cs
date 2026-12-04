using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using MochiGrove.Gameplay.Runtime.Feedback;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.Shell.Runtime;
using MochiGrove.TitanMission.Integration;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MochiGrove.Shell.Tests.PlayMode
{
    public sealed class BootSceneTests : InputTestFixture
    {
        private GameShellController shell;
        private const string BootPath = "Assets/MochiGrove/Shell/Scenes/Boot.unity";
        private string root;

        [UnityTest]
        public IEnumerator BuildIndexZeroPresentsTitleWithAnActiveSelectionAndReachableSettings()
        {
            yield return StartShell();
            Assert.That(shell, Is.Not.Null);
            Assert.That(EventSystem.current?.currentSelectedGameObject, Is.Not.Null);

            var settings = shell.GetComponentsInChildren<Button>().Single(control => Label(control) == "Settings");
            settings.onClick.Invoke();
            yield return null;
            Assert.That(shell.GetComponentsInChildren<Button>().Select(Label), Does.Contain("Apply"));
            Assert.That(shell.GetComponentsInChildren<Button>().Select(Label), Does.Contain("Controls"));
        }

        [UnityTest]
        public IEnumerator NewGameCanPauseSaveReturnToTitleAndContinueTheSameSlot()
        {
            yield return StartShell();
            Capture("title.png");
            Click("New Game");
            Click("Slot 1 · Empty");
            Capture("loading.png");
            yield return WaitForPlay();

            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            yield return CheckPlayerControls(keyboard, mouse, "first New Game", verifyAudio: true);
            var saved = new SaveSlotService(root);
            yield return SaveSlotWithF5(keyboard, saved, 1);
            Press(keyboard.escapeKey, queueEventOnly: true);
            yield return WaitFor(() => FindButton("Resume") != null, "Pause did not open.");
            Release(keyboard.escapeKey, queueEventOnly: true);
            yield return null;
            Capture("pause.png");
            yield return ReturnToTitleFromPause(1);
            Click("New Game");
            Click("Slot 2 · Empty");
            yield return WaitForPlay();
            yield return CheckPlayerControls(keyboard, mouse, "second New Game");
            yield return SaveSlotWithF5(keyboard, saved, 2);

            Press(keyboard.escapeKey, queueEventOnly: true);
            yield return WaitFor(() => FindButton("Resume") != null, "Second pause did not open.");
            Release(keyboard.escapeKey, queueEventOnly: true);
            yield return null;
            yield return ReturnToTitleFromPause(2);
            Click("Continue · Slot 2", prefix: true);
            yield return WaitForPlay();
            // Ice cooldown legitimately survives F5. Exercise an unspent spell in the restored session.
            yield return CheckPlayerControls(keyboard, mouse, "Continue", elementSlot: 2);
            Assert.That(saved.Read(1), Is.Not.Null);
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator TitleLabMenuLoadsAndResetsWithoutASaveSlot()
        {
            yield return StartShell();
            Click("Feature Labs");
            for (int i = 0; i < FeatureLabScenes.Names.Length; i++)
                Assert.That(FindButton($"L{i + 1}  {FeatureLabScenes.Names[i]}"), Is.Not.Null);
            Click("L7  Environment Rules");
            yield return WaitForPlay();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var lab = Object.FindAnyObjectByType<FeatureLab>();
            Assert.That(lab, Is.Not.Null);
            Press(keyboard.f9Key, queueEventOnly: true);
            yield return WaitFor(() => !lab.OverlayVisible, "F9 did not toggle the diagnostics.");
            Release(keyboard.f9Key, queueEventOnly: true);
            Press(keyboard.escapeKey, queueEventOnly: true);
            yield return WaitFor(() => FindButton("Resume") != null, "Lab pause did not open.");
            Release(keyboard.escapeKey, queueEventOnly: true);
            yield return null;
            Assert.That(FindButton("Save"), Is.Null);
            Press(keyboard.f10Key, queueEventOnly: true);
            yield return WaitFor(() => !lab, "F10 did not unload the original lab.");
            Release(keyboard.f10Key, queueEventOnly: true);
            yield return WaitForPlay();
            Assert.That(Object.FindAnyObjectByType<FeatureLab>().OverlayVisible, Is.True);
            Assert.That(new SaveSlotService(root).MostRecent(), Is.Zero);
            Assert.That(FindButton("Resume"), Is.Null, "Reset must close the preceding pause screen.");
            Press(keyboard.escapeKey, queueEventOnly: true);
            yield return WaitFor(() => FindButton("Resume") != null, "Lab pause did not open after reset.");
            Release(keyboard.escapeKey, queueEventOnly: true);
            Assert.That(FindButton("Save"), Is.Null);
        }
#endif

        [UnityTest, Timeout(600000)]
        public IEnumerator NewGameOnV005SpawnsTuxedoAndWalksThirtyMetresOnTerrain()
        {
            const string boot = "Assets/MochiGrove/World/Generated/Ecosystem/PlayableV005/BootV005.unity";
            string evidence = Environment.GetEnvironmentVariable("MOCHI_ENV3_WALK_OUT");
            if (SceneUtility.GetScenePathByBuildIndex(0) != boot)
            {
                Assert.That(string.IsNullOrEmpty(evidence), Is.True, "Select TheBlueV005-Windows before capturing.");
                Assert.Ignore("This test runs with TheBlueV005-Windows after baking the playable area.");
            }

            yield return StartShell();
            Click("New Game");
            Click("Slot 1 · Empty");
            yield return WaitForPlay();
            StringAssert.EndsWith("/TheBlueSandboxV005.unity", SceneManager.GetActiveScene().path);
            var host = Object.FindAnyObjectByType<TitanMissionHost>();
            var prefab = (Component)typeof(TitanMissionHost).GetField("tuxedoPlayerPrefab", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(host);
            var player = Object.FindObjectsByType<CharacterController>(FindObjectsSortMode.None)
                .Single(controller => controller.gameObject.layer == LayerMask.NameToLayer("Player") &&
                    controller.transform.root.name == prefab.name + "(Clone)");
            var terrain = Terrain.activeTerrains.Single();
            yield return WaitFor(() => player.isGrounded, "Tuxedo did not settle on the terrain.");
            Vector3 start = player.transform.position;
            CheckSupport(player, terrain);

            bool capture = !string.IsNullOrEmpty(evidence);
            var camera = Camera.main;
            int frameNumber = 0;
            if (capture)
            {
                Directory.CreateDirectory(evidence);
                CaptureTerrain(camera, Path.Combine(evidence, "Overview.png"), terrain);
                CaptureTerrain(camera, Path.Combine(evidence, "Plain.png"));
            }

            var keyboard = InputSystem.AddDevice<Keyboard>();
            Press(keyboard.wKey, queueEventOnly: true);
            float goal = capture ? 850f : 30f;
            float nextFrame = 0f;
            bool edge = false;
            float progress = 0f;
            double deadline = Time.realtimeSinceStartupAsDouble + (capture ? 480 : 55);
            try
            {
                do
                {
                    yield return null;
                    CheckSupport(player, terrain);
                    progress = player.transform.position.x - start.x;
                    if (capture && progress >= nextFrame)
                    {
                        CaptureTerrain(camera, Path.Combine(evidence, $"Walk-{frameNumber++:D4}.png"));
                        nextFrame += 5f;
                    }
                    if (capture && !edge && progress >= 420f)
                    {
                        CaptureTerrain(camera, Path.Combine(evidence, "Transition.png"));
                        edge = true;
                    }
                }
                while (progress < goal && Time.realtimeSinceStartupAsDouble < deadline);
            }
            finally
            {
                Release(keyboard.wKey, queueEventOnly: true);
            }

            Assert.That(progress, Is.GreaterThanOrEqualTo(goal), "Tuxedo stopped before crossing the test route.");
            if (capture) CaptureTerrain(camera, Path.Combine(evidence, "Forest.png"));
        }

        private static void CheckSupport(CharacterController player, Terrain terrain)
        {
            Vector3 feet = player.transform.position;
            var collider = terrain.GetComponent<TerrainCollider>();
            Assert.That(collider.Raycast(new Ray(feet + Vector3.up * 8f, Vector3.down), out var ground, 16f),
                Is.True, $"TerrainCollider has no support under Tuxedo at {feet}.");
            Assert.That(feet.y - ground.point.y, Is.InRange(-0.15f, 0.8f), $"Tuxedo lost ground at {feet}.");
        }

        private static void CaptureTerrain(Camera camera, string file, Terrain overview = null)
        {
            Assert.That(camera, Is.Not.Null, "The player camera is required for v005 evidence.");
            var target = RenderTexture.GetTemporary(960, 540, 24);
            var previousTarget = RenderTexture.active;
            var previousCameraTarget = camera.targetTexture;
            var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            var position = camera.transform.position;
            var rotation = camera.transform.rotation;
            float previousSize = camera.orthographicSize;
            float previousFar = camera.farClipPlane;
            bool previousProjection = camera.orthographic;
            float previousTreeDistance = overview ? overview.treeDistance : 0f;
            try
            {
                if (overview)
                {
                    var data = overview.terrainData;
                    Vector3 size = data.size;
                    float highest = 0f;
                    const int samples = 32;
                    for (int z = 0; z <= samples; z++)
                    for (int x = 0; x <= samples; x++)
                        highest = Mathf.Max(highest, data.GetInterpolatedHeight(x / (float)samples, z / (float)samples));

                    float altitude = highest + 40f;
                    camera.transform.SetPositionAndRotation(overview.transform.position +
                        new Vector3(size.x / 2, altitude, size.z / 2), Quaternion.Euler(90f, 0f, 0f));
                    camera.orthographic = true;
                    camera.orthographicSize = size.z * 0.53f;
                    camera.farClipPlane = altitude + 1f;
                    overview.treeDistance = new Vector3(size.x / 2, altitude, size.z / 2).magnitude;
                }
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                File.WriteAllBytes(file, pixels.EncodeToPNG());
            }
            finally
            {
                camera.transform.SetPositionAndRotation(position, rotation);
                camera.orthographic = previousProjection;
                camera.orthographicSize = previousSize;
                camera.farClipPlane = previousFar;
                if (overview) overview.treeDistance = previousTreeDistance;
                camera.targetTexture = previousCameraTarget;
                RenderTexture.active = previousTarget;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(pixels);
            }
        }

        private IEnumerator SaveSlotWithF5(Keyboard keyboard, SaveSlotService slots, int slot)
        {
            long lastSave = slots.Read(slot)?.savedUtcTicks ?? 0;
            Press(keyboard.f5Key, queueEventOnly: true);
            yield return WaitFor(() => slots.Read(slot)?.savedUtcTicks > lastSave, $"F5 did not update slot {slot}.");
            Release(keyboard.f5Key, queueEventOnly: true);
            yield return null;
        }

        private IEnumerator ReturnToTitleFromPause(int latestSlot)
        {
            Click("Return to Title");
            Click("Confirm");
            yield return WaitFor(() => FindButton($"Continue · Slot {latestSlot}", prefix: true) != null,
                $"Title did not restore Continue for slot {latestSlot}.");
        }

        private IEnumerator CheckPlayerControls(Keyboard keyboard, Mouse mouse, string entry, bool verifyAudio = false,
            int elementSlot = 1)
        {
            var host = Object.FindAnyObjectByType<TitanMissionHost>();
            var foundation = host.GetComponent<IPlayerFoundation>();
            var player = Object.FindObjectsByType<CharacterController>().Single(controller =>
                controller.gameObject.layer == LayerMask.NameToLayer("Player"));
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Assert.That(host.LiveCastBinding("place").enabled, Is.True);
            Assert.That(host.LiveCastBinding("channel").enabled, Is.True);

            Vector3 start = player.transform.position;
            bool footstep = false;
            Press(keyboard.wKey, queueEventOnly: true);
            yield return WaitFor(() =>
            {
                if (verifyAudio && !footstep) footstep = AudibleClip(source => source.clip.name.Contains("snow_") ||
                    source.clip.name.Contains("grass_") || source.clip.name.Contains("stone_") || source.clip.name.Contains("dirt_"));
                return Vector3.ProjectOnPlane(player.transform.position - start, Vector3.up).sqrMagnitude > .25f &&
                    (!verifyAudio || footstep);
            }, "Walking did not move Tuxedo or play an audible footstep.");
            Release(keyboard.wKey, queueEventOnly: true);
            yield return null;

            var elementKey = elementSlot == 1 ? keyboard.digit1Key : keyboard.digit2Key;
            string element = elementSlot == 1 ? "ice" : "fire";
            Press(elementKey, queueEventOnly: true);
            yield return WaitFor(() => foundation.State.SelectedHotbar == elementSlot, $"{entry} did not select {element}.");
            Release(elementKey, queueEventOnly: true);
            Press(mouse.rightButton, queueEventOnly: true);
            yield return WaitFor(() => host.LiveGameplayBindings.FindAction("Gameplay/Aim", true).IsPressed(), "Aim did not reach Tuxedo.");
            // Aim away from nearby ground so spawn obstruction cannot mask the input check.
            Set(mouse.delta, new Vector2(0, 160), queueEventOnly: true);
            yield return WaitFor(() => Camera.main && Camera.main.transform.forward.y > .1f, $"{entry} did not receive look input.");
            var attack = host.LiveGameplayBindings.FindAction("Gameplay/Attack", true);
            bool attackPressed = false;
            void OnAttack(InputAction.CallbackContext _) => attackPressed = true;
            attack.performed += OnAttack;
            bool committed = false, rejected = false, heardCast = false;
            void OnFeedback(CombatFeedbackEvent feedback)
            {
                committed |= feedback.Kind == FeedbackKind.CastCommitted && feedback.Delivery == FeedbackDelivery.Aimed &&
                    feedback.ElementId == element;
                rejected |= feedback.Kind == FeedbackKind.CastRejected;
            }
            host.Feedback.Received += OnFeedback;
            Press(mouse.leftButton, queueEventOnly: true);
            try
            {
                yield return WaitFor(() =>
                {
                    if (verifyAudio && !heardCast) heardCast = AudibleClip(source => source.clip.name == "cast_" + element);
                    return committed && (!verifyAudio || heardCast);
                }, () => $"{entry} did not cast {element}. Attack: {attackPressed}. Rejected: {rejected}. Audio: {heardCast}.");
            }
            finally
            {
                host.Feedback.Received -= OnFeedback;
                attack.performed -= OnAttack;
            }
            // These button controls share a state byte. Let each queued delta apply
            // before the fixture takes the next device snapshot.
            Release(mouse.leftButton, queueEventOnly: true);
            yield return null;
            Release(mouse.rightButton, queueEventOnly: true);
            yield return null;

            Assert.That(foundation.SetPanel(PlayerPanel.Inventory), Is.EqualTo(PlayerCommandResult.Ok));
            var item = foundation.State.Containers.Where(container => container.Personal)
                .SelectMany(container => container.Cells).First();
            Assert.That(foundation.DropItem(item.InstanceId, 1), Is.EqualTo(PlayerCommandResult.Ok));
            foundation.SetPanel(PlayerPanel.None);
            yield return null;
            Press(keyboard.eKey, queueEventOnly: true);
            yield return WaitFor(() => foundation.State.Panel == PlayerPanel.Inventory, "E did not open the dropped pile.");
            Release(keyboard.eKey, queueEventOnly: true);
            foundation.SetPanel(PlayerPanel.None);
            yield return null;
        }

        private static bool AudibleClip(Func<AudioSource, bool> matches)
        {
            if (AudioListener.volume <= 0 || AudioListener.pause || !Object.FindAnyObjectByType<AudioListener>()) return false;
            return Object.FindObjectsByType<AudioSource>().Any(source => source.isPlaying && !source.mute && source.volume > .01f &&
                source.outputAudioMixerGroup && source.clip && matches(source) &&
                source.outputAudioMixerGroup.audioMixer.GetFloat("MasterVolume", out var master) && master > -75 &&
                source.outputAudioMixerGroup.audioMixer.GetFloat("SfxVolume", out var sfx) && sfx > -75);
        }

        private IEnumerator StartShell()
        {
            MochiUnmodified.Register();
            root = Path.Combine(Path.GetTempPath(), "MochiGroveShellTest-" + Guid.NewGuid().ToString("N"));
            SceneManager.sceneLoaded += ConfigureStorage;
            try
            {
                string active = SceneUtility.GetScenePathByBuildIndex(0);
#if UNITY_EDITOR
                if (active != BootPath && !active.EndsWith("/BootV005.unity", StringComparison.Ordinal))
                    yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(BootPath,
                        new LoadSceneParameters(LoadSceneMode.Single));
                else
#endif
                    yield return SceneManager.LoadSceneAsync(0);
            }
            finally { SceneManager.sceneLoaded -= ConfigureStorage; }
            yield return null;
        }

        private void ConfigureStorage(Scene scene, LoadSceneMode mode)
        {
            if (scene.path != BootPath && !scene.path.EndsWith("/BootV005.unity", StringComparison.Ordinal)) return;
            shell = Object.FindAnyObjectByType<GameShellController>();
            Assert.That(shell, Is.Not.Null, "The Boot scene needs a shell.");
            typeof(GameShellController).GetProperty("StorageRootOverride", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(shell, root);
        }

        private Button FindButton(string caption, bool prefix = false) =>
            shell.GetComponentsInChildren<Button>().FirstOrDefault(control =>
                prefix ? Label(control).StartsWith(caption, StringComparison.Ordinal) : Label(control) == caption);

        private void Click(string caption, bool prefix = false)
        {
            var control = FindButton(caption, prefix);
            Assert.That(control, Is.Not.Null, caption);
            control.onClick.Invoke();
        }

        private IEnumerator WaitForPlay() => WaitFor(() =>
        {
            var host = Object.FindAnyObjectByType<TitanMissionHost>();
            return host && host.ShellReady && !shell.GetComponentsInChildren<TMP_Text>().Any(text => text.text == "Loading");
        }, "Island never became ready.");

        private static IEnumerator WaitFor(Func<bool> condition, string failure) => WaitFor(condition, () => failure);

        private static IEnumerator WaitFor(Func<bool> condition, Func<string> failure)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 50;
            while (!condition() && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            if (!condition()) Assert.Fail(failure());
        }

        private void Capture(string file)
        {
            string folder = Environment.GetEnvironmentVariable("MOCHIGROVE_A5_SCREENSHOTS");
            if (!Directory.Exists(folder)) return;
            // Batch mode has no Game View framebuffer. Render the live shell canvas into a texture.
            var canvas = shell.GetComponentInChildren<Canvas>();
            var cameraObject = new GameObject("Shell evidence camera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(11, 17, 26, 255);
            camera.transform.position = new Vector3(0, -10000, 0);
            camera.farClipPlane = 10;
            var target = RenderTexture.GetTemporary(1280, 720, 24);
            var previousTarget = RenderTexture.active;
            var pixels = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                File.WriteAllBytes(Path.Combine(folder, file), pixels.EncodeToPNG());
            }
            finally
            {
                canvas.worldCamera = null;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                camera.targetTexture = null;
                RenderTexture.active = previousTarget;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(pixels);
                Object.Destroy(cameraObject);
            }
        }

        [UnityTearDown]
        public IEnumerator RemoveShell()
        {
            var host = Object.FindAnyObjectByType<TitanMissionHost>();
            if (host)
            {
                yield return host.CloseForShell();
                Object.Destroy(host.gameObject);
            }
            if (!shell) shell = Object.FindAnyObjectByType<GameShellController>();
            if (shell)
            {
                shell.gameObject.SetActive(false);
                Object.Destroy(shell.gameObject);
            }
            yield return null;
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }

        private static string Label(Button control) => control.GetComponentInChildren<TMP_Text>().text;
    }
}
