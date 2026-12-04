#if UNITY_EDITOR
using System.Collections;
using System.IO;
using MochiGrove.TitanMission.Integration;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MochiGrove.TitanMission.Tests.PlayMode
{
    public sealed class FeatureLabSmokeTests
    {
        private static readonly int[] Labs = { 0, 1, 2, 3, 4, 5, 6 };

        [UnityTest]
        public IEnumerator FeatureLab_Loads_ShowsDiagnostics_AndResets([ValueSource(nameof(Labs))] int index)
        {
            string path = FeatureLabScenes.Path(index);
            yield return FeatureLab.Load(path);
            yield return WaitUntilReady();
            Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(path));
            var lab = UnityEngine.Object.FindAnyObjectByType<FeatureLab>();
            Assert.That(lab, Is.Not.Null);
            Assert.That(lab.Index, Is.EqualTo(index));
            Assert.That(lab.OverlayVisible, Is.True);
            Assert.That(lab.OverlayText.Trim(), Is.Not.Empty);
            var host = lab.GetComponent<TitanMissionHost>();
            var home = host.Actor.transform.position;

            yield return CaptureToggle(lab, host, index);
            host.Actor.transform.position = home + Vector3.right * 3;
            lab.ResetLab();
            yield return null;
            double deadline = Time.realtimeSinceStartupAsDouble + 15;
            while (lab && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(!lab, "Reset must unload the original scene instance.");
            yield return WaitUntilReady();
            var replacement = UnityEngine.Object.FindAnyObjectByType<FeatureLab>();
            Assert.That(replacement, Is.Not.Null);
            Assert.That(replacement.OverlayVisible, Is.True);
            Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(path));
            Assert.That(Vector3.Distance(home, replacement.GetComponent<TitanMissionHost>().Actor.transform.position),
                Is.LessThan(.4f), "Reset must restore the starting player position.");
        }

        private static IEnumerator WaitUntilReady()
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 15;
            var host = UnityEngine.Object.FindAnyObjectByType<TitanMissionHost>();
            Assert.That(host, Is.Not.Null, "Lab must contain the production mission host.");
            while (!host.ShellReady && host.ShellLoadingError == null && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            Assert.That(host.ShellLoadingError, Is.Null);
            Assert.That(host.ShellReady, Is.True);
            yield return null;
        }

        private static IEnumerator CaptureToggle(FeatureLab lab, TitanMissionHost host, int index)
        {
            string output = System.Environment.GetEnvironmentVariable("MOCHIGROVE_LAB_CAPTURE");
            if (!string.IsNullOrEmpty(output))
                for (int frame = 0; frame < 24; frame++) yield return null;
            lab.SetOverlay(false);
            Assert.That(lab.OverlayVisible, Is.False);
            if (!string.IsNullOrEmpty(output))
            {
                yield return null;
                CaptureFrame(host.View.Camera, Path.Combine(output, $"L{index + 1}-00.png"));
            }
            lab.SetOverlay(true);
            Assert.That(lab.OverlayVisible, Is.True);
            if (string.IsNullOrEmpty(output)) yield break;
            yield return null;
            CaptureFrame(host.View.Camera, Path.Combine(output, $"L{index + 1}-01.png"));
            if (index == 2)
            {
                host.Place(host.Session.Data.sandbox.firePosition + Vector3.right * 1.2f);
                host.AdvanceSimulation(6);
            }
            if (index == 3)
            {
                host.Place(host.TabbyPosition - Vector3.forward * 1.8f);
                host.SetWaypoint(host.Map.WorldToUv(new Vector3(6, 0, 8)));
                host.RequestTabbyScout();
            }
            if (index == 5) host.RequestBurst("ice");
            for (int frame = 0; frame < 32; frame++) yield return null;
            if (index == 5) StringAssert.Contains("Burst", lab.OverlayText.Split('\n')[2]);
            CaptureFrame(host.View.Camera, Path.Combine(output, $"L{index + 1}-02.png"));
        }

        internal static void CaptureFrame(Camera camera, string file)
        {
            // The batch Editor has no Game View. Render the same live camera and canvases to a temporary target.
            var canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude);
            var overlays = new System.Collections.Generic.List<Canvas>();
            var target = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32);
            var texture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            var previousTarget = camera.targetTexture;
            try
            {
                foreach (var canvas in canvases)
                {
                    if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                    overlays.Add(canvas);
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = 1;
                }
                camera.targetTexture = target;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                texture.Apply();
                File.WriteAllBytes(file, texture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previous;
                foreach (var overlay in overlays)
                {
                    overlay.worldCamera = null;
                    overlay.renderMode = RenderMode.ScreenSpaceOverlay;
                }
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.Destroy(texture);
            }
        }

        [UnityTearDown]
        public IEnumerator CloseLab()
        {
            var host = UnityEngine.Object.FindAnyObjectByType<TitanMissionHost>();
            if (host) yield return host.CloseForShell();
            var scene = SceneManager.GetActiveScene();
            var clean = SceneManager.CreateScene("After Feature Lab");
            SceneManager.SetActiveScene(clean);
            yield return SceneManager.UnloadSceneAsync(scene);
        }
    }
}
#endif

