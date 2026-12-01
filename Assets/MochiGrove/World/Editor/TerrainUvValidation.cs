using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace MochiGrove.World.Editor
{
    public static class TerrainUvValidation
    {
        public static JObject Validate(double size, string imageName = "pilot-uv-probe.png")
        {
            var objects = new List<UnityEngine.Object>();
            Scene previous = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            RenderTexture target = null;
            RenderTexture active = RenderTexture.active;
            try
            {
                SceneManager.SetActiveScene(scene);
                var texture = new Texture2D(32, 32, TextureFormat.RGBA32, false, false) { wrapMode = TextureWrapMode.Repeat };
                objects.Add(texture);
                for (int y = 0; y < 32; y++)
                    for (int x = 0; x < 32; x++) texture.SetPixel(x, y, new Color(x / 31f, y / 31f, 0.25f, 1));
                texture.Apply();
                var material = new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit"));
                objects.Add(material);
                var template = new TerrainLayer
                {
                    diffuseTexture = texture, tileSize = new Vector2(37, 41), tileOffset = new Vector2(17.3f, 23.7f), smoothness = 0
                };
                objects.Add(template);
                for (int side = 0; side < 2; side++)
                {
                    Vector3 origin = new Vector3(side == 0 ? -(float)size : 0, 0, 0);
                    var layer = UnityEngine.Object.Instantiate(template);
                    layer.tileOffset = template.tileOffset + new Vector2(origin.x, origin.z);
                    objects.Add(layer);
                    var data = new TerrainData { heightmapResolution = 33, alphamapResolution = 32, size = new Vector3((float)size, 1, (float)size) };
                    objects.Add(data);
                    data.terrainLayers = new[] { layer };
                    var alpha = new float[32, 32, 1];
                    for (int z = 0; z < 32; z++) for (int x = 0; x < 32; x++) alpha[z, x, 0] = 1;
                    data.SetAlphamaps(0, 0, alpha);
                    var ground = Terrain.CreateTerrainGameObject(data);
                    objects.Add(ground);
                    ground.layer = 31;
                    ground.transform.position = origin;
                    var terrain = ground.GetComponent<Terrain>();
                    terrain.materialTemplate = material;
                    terrain.drawInstanced = true;
                    terrain.allowAutoConnect = false;
                    terrain.basemapDistance = 10000;
                }
                var cameraObject = new GameObject("WorldUVProbeCamera"); objects.Add(cameraObject);
                var camera = cameraObject.AddComponent<Camera>();
                camera.enabled = false;
                camera.cullingMask = 1 << 31;
                camera.orthographic = true; camera.orthographicSize = 2; camera.aspect = 2;
                camera.transform.SetPositionAndRotation(new Vector3(0, 30, 537.4f), Quaternion.Euler(90, 0, 0));
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
                camera.nearClipPlane = 0.1f; camera.farClipPlane = 100;
                var additional = camera.GetUniversalAdditionalCameraData();
                additional.renderPostProcessing = false; additional.renderShadows = false;
                target = RenderTexture.GetTemporary(256, 128, 24, RenderTextureFormat.ARGB32);
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(camera, request))
                    throw new InvalidOperationException("The active GPU/URP cannot render the terrain UV probe.");
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                var image = new Texture2D(256, 128, TextureFormat.RGB24, false); objects.Add(image);
                image.ReadPixels(new Rect(0, 0, 256, 128), 0, 0); image.Apply();
                float difference = 0, minimum = 1, maximum = 0;
                for (int y = 24; y < 104; y++)
                {
                    Color left = image.GetPixel(127, y), right = image.GetPixel(128, y);
                    difference = Mathf.Max(difference, Mathf.Max(Mathf.Abs(left.r - right.r), Mathf.Abs(left.g - right.g)));
                    minimum = Mathf.Min(minimum, image.GetPixel(16, y).r);
                    maximum = Mathf.Max(maximum, image.GetPixel(240, y).r);
                }
                Directory.CreateDirectory("Docs/WorldIsland/Verification");
                File.WriteAllBytes(Path.Combine("Docs/WorldIsland/Verification", imageName), image.EncodeToPNG());
                if (maximum - minimum < 0.01f || difference > 0.04f)
                    throw new InvalidOperationException($"GPU UV phase probe failed: seam={difference}, visibleGradient={maximum - minimum}");
                return new JObject { ["passed"] = true, ["maximumSeamColourDelta"] = difference,
                    ["visibleGradient"] = maximum - minimum, ["image"] = imageName };
            }
            finally
            {
                RenderTexture.active = active;
                if (target != null) RenderTexture.ReleaseTemporary(target);
                for (int i = objects.Count - 1; i >= 0; i--) if (objects[i] != null) UnityEngine.Object.DestroyImmediate(objects[i]);
                EditorSceneManager.CloseScene(scene, true);
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            }
        }
    }
}
