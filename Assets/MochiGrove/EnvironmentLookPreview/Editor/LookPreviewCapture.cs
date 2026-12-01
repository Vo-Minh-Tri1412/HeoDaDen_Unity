using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static MochiGrove.EnvironmentLookPreview.Editor.LookPreviewAuthoring;
using Object = UnityEngine.Object;

namespace MochiGrove.EnvironmentLookPreview.Editor
{
    public static class LookPreviewCapture
    {
        [MenuItem("MochiGrove/Environment Look/Camera/Capital Near")]
        public static void CapitalNear() => SelectView("Capital", "Near");
        [MenuItem("MochiGrove/Environment Look/Camera/Capital Far")]
        public static void CapitalFar() => SelectView("Capital", "Far");
        [MenuItem("MochiGrove/Environment Look/Camera/Meadow Near")]
        public static void MeadowNear() => SelectView("Meadow", "Near");
        [MenuItem("MochiGrove/Environment Look/Camera/Meadow Far")]
        public static void MeadowFar() => SelectView("Meadow", "Far");
        [MenuItem("MochiGrove/Environment Look/Camera/Snow Near")]
        public static void SnowNear() => SelectView("Snow", "Near");
        [MenuItem("MochiGrove/Environment Look/Camera/Snow Far")]
        public static void SnowFar() => SelectView("Snow", "Far");

        private static void SelectView(string station, string angle)
        {
            var camera = GameObject.Find(station)?.transform.Find(angle)?.GetComponent<Camera>();
            if (!camera || camera.gameObject.scene.path != ScenePath)
                throw new InvalidOperationException("Open the Environment Look preview first.");
            foreach (var candidate in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
                if (candidate.gameObject.scene == camera.gameObject.scene) candidate.enabled = candidate == camera;
            Selection.activeGameObject = camera.gameObject;
        }

        public static void Capture()
        {
            string output = System.Environment.GetEnvironmentVariable("MOCHI_LOOK_CAPTURE");
            if (string.IsNullOrWhiteSpace(output) || !Path.IsPathRooted(output))
                throw new InvalidOperationException("Set an absolute MOCHI_LOOK_CAPTURE directory.");
            Directory.CreateDirectory(output);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var volume = Object.FindFirstObjectByType<Volume>();
            var authored = volume.sharedProfile;
            if (!authored.TryGet(out Bloom original)) throw new InvalidOperationException("Bloom is missing.");
            var runtime = Object.Instantiate(authored);
            var bloom = Object.Instantiate(original);
            runtime.components = authored.components.Select(value => value == original ? bloom : value).ToList();
            volume.sharedProfile = runtime;
            var sources = GameObject.Find("Capital").transform.Find("Sources").gameObject;
            string csv = Path.Combine(output, "cameras.csv");
            File.WriteAllText(csv, "file,x,y,z,pitch,yaw,fov,width,height\n");
            try
            {
                bloom.active = false;
                sources.SetActive(false);
                foreach (string station in new[] { "Capital", "Meadow", "Snow" })
                {
                    var root = GameObject.Find(station).transform;
                    var ground = root.Find("Ground").GetComponentsInChildren<Renderer>();
                    var baseline = Load<Material>(Materials + "/" + station + " A.mat");
                    var candidate = Load<Material>(Materials + "/" + station + ".mat");
                    foreach (string angle in new[] { "Near", "Far" })
                    {
                        var camera = root.Find(angle).GetComponent<Camera>();
                        ApplyGround(ground, baseline);
                        Shot(camera, output, station + "-" + angle + "-A", csv);
                        ApplyGround(ground, candidate);
                        Shot(camera, output, station + "-" + angle + "-B", csv);
                        if (station != "Capital") continue;
                        sources.SetActive(true);
                        Shot(camera, output, station + "-" + angle + "-C", csv);
                        bloom.active = true;
                        Shot(camera, output, station + "-" + angle + "-D", csv);
                        bloom.active = false;
                        sources.SetActive(false);
                    }
                }
                sources.SetActive(true);
                bloom.active = true;
                var moving = GameObject.Find("Capital").transform.Find("Near").GetComponent<Camera>();
                Vector3 start = moving.transform.position;
                Quaternion startRotation = moving.transform.rotation;
                try
                {
                    for (int frame = 0; frame < 72; frame++)
                    {
                        float t = frame / 71f;
                        moving.transform.position = start + new Vector3(Mathf.Lerp(-1.8f, 1.8f, t), 0, 2.2f * t);
                        moving.transform.rotation = Quaternion.AngleAxis(Mathf.Lerp(5, -5, t), Vector3.up) * startRotation;
                        Shot(moving, output, $"Move-{frame:00}", csv, 960, 540);
                    }
                }
                finally { moving.transform.SetPositionAndRotation(start, startRotation); }
            }
            finally
            {
                volume.sharedProfile = authored;
                sources.SetActive(true);
                Object.DestroyImmediate(bloom);
                Object.DestroyImmediate(runtime);
            }
            var shader = Load<Shader>(Root + "/PreviewGround.shader");
            var messages = ShaderUtil.GetShaderMessages(shader);
            File.WriteAllLines(Path.Combine(output, "shader-messages.txt"),
                new[] { "Shader supported: " + shader.isSupported, "Graphics device: " + SystemInfo.graphicsDeviceName,
                    "Render pipeline: " + GraphicsSettings.currentRenderPipeline?.name }
                .Concat(messages.Select(message => $"{message.severity} {message.platform} {message.line} {message.message}")));
            if (!shader.isSupported || ShaderUtil.ShaderHasError(shader))
                throw new InvalidOperationException("Preview Ground did not compile on the capture renderer.");
            Debug.Log("[Environment Look] Finished URP capture and shader check.");
        }

        public static void TuneAndCapture()
        {
            Tune();
            Capture();
        }

        private static void ApplyGround(Renderer[] ground, Material material)
        {
            foreach (var surface in ground) surface.sharedMaterial = material;
        }

        private static void Shot(Camera camera, string output, string name, string csv, int width = 1920, int height = 1080)
        {
            var texture = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                // URP's full stack request updates the Volume framework before it renders a Base camera.
                var request = new RenderPipeline.StandardRequest { destination = texture };
                if (!RenderPipeline.SupportsRenderRequest(camera, request))
                    throw new InvalidOperationException("The active pipeline cannot render the URP preview camera.");
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = texture;
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                File.WriteAllBytes(Path.Combine(output, name + ".png"), image.EncodeToPNG());
                var p = camera.transform.position;
                var a = camera.transform.eulerAngles;
                File.AppendAllText(csv, FormattableString.Invariant($"{name},{p.x},{p.y},{p.z},{a.x},{a.y},{camera.fieldOfView},{width},{height}\n"));
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(texture);
                Object.DestroyImmediate(image);
            }
        }
    }
}
