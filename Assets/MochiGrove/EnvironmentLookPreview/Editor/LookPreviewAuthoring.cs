using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MochiGrove.EnvironmentLookPreview.Editor
{
    public static class LookPreviewAuthoring
    {
        internal const string Root = "Assets/MochiGrove/EnvironmentLookPreview";
        internal const string ScenePath = Root + "/EnvironmentLook.unity";
        internal const string Materials = Root + "/Materials";

        public static void Open()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        public static void Create()
        {
            if (File.Exists(ScenePath)) throw new InvalidOperationException("The preview is already authored.");
            if (!AssetDatabase.IsValidFolder(Materials)) AssetDatabase.CreateFolder(Root, "Materials");
            ConfigureTextureImports();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var capital = MaterialAsset("Capital", Load<Shader>(Root + "/PreviewGround.shader"));
            capital.SetTexture("_BaseMap", Texture("CapitalPaving_Albedo"));
            capital.SetTexture("_BaseNormal", Texture("CapitalPaving_Normal"));
            capital.SetFloat("_Paving", 1);
            capital.SetVector("_Variation", new Vector4(7.7f, .17f, 10, 38));
            capital.SetVector("_Normals", new Vector4(.30f, 0, 0, 0));

            var meadow = MaterialAsset("Meadow", capital.shader);
            Layers(meadow, "MeadowGrass", "MeadowSoil", "MeadowRock");
            meadow.SetVector("_Repeat", new Vector4(4.4f, 5.9f, 8.1f, 0));
            meadow.SetVector("_Normals", new Vector4(.36f, .28f, .48f, 0));
            meadow.SetVector("_Smoothness", new Vector4(.13f, .08f, .19f, 0));
            meadow.SetVector("_Variation", new Vector4(9, .18f, 13, 39));
            meadow.SetVector("_Blend", new Vector4(.56f, .82f, 27, 47));
            meadow.SetVector("_Path", new Vector4(60, 1.4f, 1.06f, 1));

            var snow = MaterialAsset("Snow", capital.shader);
            snow.SetTexture("_BaseMap", Texture("PowderSnow_Albedo"));
            snow.SetTexture("_BaseNormal", Texture("PowderSnow_Normal"));
            snow.SetTexture("_StoneMap", MeadowTexture("MeadowRock_Albedo"));
            snow.SetTexture("_StoneNormal", MeadowTexture("MeadowRock_Normal"));
            snow.SetColor("_StoneColor", ColorHex("AABBF4"));
            snow.SetVector("_Repeat", new Vector4(3.4f, 5.9f, 8.1f, 0));
            snow.SetVector("_Normals", new Vector4(.18f, .0f, .38f, 0));
            snow.SetVector("_Smoothness", new Vector4(.23f, .1f, .2f, 0));
            snow.SetVector("_Blend", new Vector4(.5f, .8f, 30, 48));
            snow.SetVector("_Variation", new Vector4(13, .09f, 14, 40));
            snow.SetFloat("_Secondary", 0);

            Flat("Capital A", "757086", .27f);
            Flat("Meadow A", "8AA64D", .13f);
            Flat("Snow A", "DCE8F2", .23f);
            var litStone = Flat("Reference limestone", "A29BAD", .24f);
            var darkStone = Flat("Reference dark stone", "6C657F", .31f);

            Lighting();
            Station("Capital", 0, capital, litStone);
            Station("Meadow", 60, meadow, darkStone);
            Station("Snow", 120, snow, darkStone);
            Glow();
            ApplyTuning();
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not save environment preview.");
            AssetDatabase.SaveAssets();
            Debug.Log("[Environment Look] Scene and authoring assets saved.");
        }

        public static void Tune()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ApplyTuning();
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save tuned environment preview.");
            AssetDatabase.SaveAssets();
        }

        private static void ApplyTuning()
        {
            var sun = RenderSettings.sun;
            sun.color = ColorHex("FFCD9D");
            sun.intensity = 1.26f;
            sun.shadowStrength = .92f;
            RenderSettings.ambientSkyColor = ColorHex("869CDC");
            RenderSettings.ambientEquatorColor = ColorHex("4F5C99");
            RenderSettings.ambientGroundColor = ColorHex("3D4677");
            RenderSettings.fogStartDistance = 29;
            RenderSettings.fogEndDistance = 86;
            RenderSettings.fogColor = ColorHex("888FB8");
            var profile = Load<VolumeProfile>(Root + "/Afternoon.asset");
            if (!profile.TryGet(out Bloom bloom)) throw new InvalidOperationException("Preview Bloom not authored.");
            bloom.threshold.Override(.94f);
            bloom.intensity.Override(.96f);
            bloom.scatter.Override(.58f);
            bloom.highQualityFiltering.Override(true);
            bloom.clamp.Override(5);
            EditorUtility.SetDirty(bloom);

            UpdateMaterial("Capital", material =>
            {
                material.SetVector("_Polish", new Vector4(-2, 2.6f, 1.16f, .96f));
                material.SetVector("_Smoothness", new Vector4(.26f, .08f, .2f, .77f));
                material.SetVector("_Variation", new Vector4(8.5f, .26f, 13, 38));
                material.SetVector("_Normals", new Vector4(.38f, 0, 0, 0));
            });
            UpdateMaterial("Meadow", material =>
            {
                material.SetColor("_BaseColor", ColorHex("D2FFBC"));
                material.SetColor("_AccentColor", ColorHex("FFDAB6"));
                material.SetVector("_Path", new Vector4(60, 1f, .86f, 1));
                material.SetVector("_Blend", new Vector4(.62f, .86f, 28, 46));
            });
            UpdateMaterial("Snow", material =>
            {
                material.SetColor("_BaseColor", ColorHex("E2F1FF"));
                material.SetVector("_Normals", new Vector4(.33f, 0, .42f, 0));
                material.SetVector("_Variation", new Vector4(11, .19f, 16, 42));
            });
            UpdateMaterial("Warm core", material => material.SetColor("_BaseColor", new Color(4.2f, 1.45f, .55f)));
            UpdateMaterial("Violet core", material => material.SetColor("_BaseColor", new Color(2.55f, .82f, 4.45f)));
            var sources = GameObject.Find("Capital").transform.Find("Sources");
            sources.Find("Warm").GetComponent<Light>().intensity = 6;
            sources.Find("Violet").GetComponent<Light>().intensity = 5;
        }

        private static void UpdateMaterial(string name, Action<Material> update)
        {
            var material = Load<Material>(Materials + "/" + name + ".mat");
            update(material);
            EditorUtility.SetDirty(material);
        }

        private static void Lighting()
        {
            var sun = new GameObject("Xế chiều · mặt trời").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(32, -46, 0);
            sun.intensity = 1.05f;
            sun.color = ColorHex("FFD3B2");
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .83f;
            sun.shadowBias = .035f;
            sun.shadowNormalBias = .22f;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ColorHex("8797CD");
            RenderSettings.ambientEquatorColor = ColorHex("626382");
            RenderSettings.ambientGroundColor = ColorHex("41445E");
            RenderSettings.fog = true;
            RenderSettings.fogColor = ColorHex("9292BE");
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 19;
            RenderSettings.fogEndDistance = 70;
            var sky = MaterialAsset("Afternoon sky", Shader.Find("Skybox/Procedural"));
            sky.SetColor("_SkyTint", ColorHex("777AC2"));
            sky.SetColor("_GroundColor", ColorHex("BC9BB2"));
            sky.SetFloat("_AtmosphereThickness", .85f);
            sky.SetFloat("_Exposure", .87f);
            RenderSettings.skybox = sky;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, Root + "/Afternoon.asset");
            var tonemap = profile.Add<Tonemapping>(false);
            tonemap.mode.Override(TonemappingMode.Neutral);
            AssetDatabase.AddObjectToAsset(tonemap, profile);
            var bloom = profile.Add<Bloom>(false);
            bloom.threshold.Override(1.15f);
            bloom.intensity.Override(.16f);
            bloom.scatter.Override(.42f);
            bloom.clamp.Override(6);
            AssetDatabase.AddObjectToAsset(bloom, profile);
            var volume = new GameObject("Preview · Neutral and Bloom").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            EditorUtility.SetDirty(profile);
        }

        private static void Station(string label, float x, Material ground, Material reference)
        {
            var root = new GameObject(label).transform;
            root.position = new Vector3(x, 0, 0);
            var surface = new GameObject("Ground").transform;
            surface.SetParent(root, false);
            Primitive(surface, "Forecourt", PrimitiveType.Cube, new Vector3(0, -.25f, 14), new Vector3(22, .5f, 52), ground);
            if (label != "Capital")
            {
                Primitive(surface, "Left bank", PrimitiveType.Cube, new Vector3(-7.5f, .56f, 5.7f),
                    new Vector3(6, .42f, 12), ground).localRotation = Quaternion.Euler(0, -8, -35);
                Primitive(surface, "Right bank", PrimitiveType.Cube, new Vector3(7.9f, .83f, 17),
                    new Vector3(5, .62f, 13), ground).localRotation = Quaternion.Euler(0, 12, 41);
            }
            Primitive(root, "Shadow reference", PrimitiveType.Cube, new Vector3(-3.4f, 1.1f, -1.7f), new Vector3(.9f, 2.2f, 1.05f), reference);
            Primitive(root, "Curved reference", PrimitiveType.Sphere, new Vector3(2.5f, .58f, 2), Vector3.one * 1.16f, reference);
            Primitive(root, "Midground scale", PrimitiveType.Cube, new Vector3(2.4f, .75f, 13), new Vector3(2.4f, 1.5f, 2.6f), reference);
            Primitive(root, "Far scale", PrimitiveType.Cube, new Vector3(-2, 1.3f, 29), new Vector3(5, 2.6f, 2.5f), reference);
            CameraAt(root, "Near", new Vector3(.4f, 2.65f, -5.5f), new Vector3(-.45f, .05f, .7f), false);
            CameraAt(root, "Far", new Vector3(.2f, 2.5f, -8.4f), new Vector3(0, 1, 24), label == "Capital");
        }

        private static void Glow()
        {
            var station = GameObject.Find("Capital").transform;
            var root = new GameObject("Sources").transform;
            root.SetParent(station, false);
            PointSource(root, "Warm", new Vector3(-2, 1.15f, 3.5f), ColorHex("FFC894"), 3.5f, 5.2f);
            PointSource(root, "Violet", new Vector3(2.6f, .95f, 5.4f), ColorHex("C27DFF"), 3.1f, 4.1f);
        }

        private static void PointSource(Transform root, string name, Vector3 position, Color color, float intensity, float range)
        {
            var group = new GameObject(name).transform;
            group.SetParent(root, false);
            group.localPosition = position;
            var material = MaterialAsset(name + " core", Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetColor("_BaseColor", color * 3.1f);
            var core = Primitive(group, "Core", PrimitiveType.Cube, Vector3.zero, new Vector3(.095f, .64f, .11f), material);
            core.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var lamp = group.gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = color;
            lamp.intensity = intensity;
            lamp.range = range;
        }

        private static void CameraAt(Transform root, string name, Vector3 position, Vector3 target, bool enabled)
        {
            var camera = new GameObject(name).AddComponent<Camera>();
            camera.transform.SetParent(root, false);
            camera.transform.localPosition = position;
            camera.transform.localRotation = Quaternion.LookRotation(target - position);
            camera.fieldOfView = 52;
            camera.nearClipPlane = .08f;
            camera.farClipPlane = 82;
            camera.allowHDR = true;
            camera.enabled = enabled;
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        }

        private static Transform Primitive(Transform parent, string name, PrimitiveType shape, Vector3 position, Vector3 scale, Material material)
        {
            var node = GameObject.CreatePrimitive(shape);
            node.name = name;
            node.transform.SetParent(parent, false);
            node.transform.localPosition = position;
            node.transform.localScale = scale;
            node.GetComponent<Renderer>().sharedMaterial = material;
            return node.transform;
        }

        private static void Layers(Material material, string first, string second, string rock)
        {
            material.SetTexture("_BaseMap", MeadowTexture(first + "_Albedo"));
            material.SetTexture("_BaseNormal", MeadowTexture(first + "_Normal"));
            material.SetTexture("_AccentMap", MeadowTexture(second + "_Albedo"));
            material.SetTexture("_AccentNormal", MeadowTexture(second + "_Normal"));
            material.SetTexture("_StoneMap", MeadowTexture(rock + "_Albedo"));
            material.SetTexture("_StoneNormal", MeadowTexture(rock + "_Normal"));
        }

        private static void ConfigureTextureImports()
        {
            foreach (string name in new[] { "CapitalPaving_Albedo", "CapitalPaving_Normal", "PowderSnow_Albedo", "PowderSnow_Normal" })
            {
                string path = Root + "/Textures/" + name + ".png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter ?? throw new IOException("Missing " + path);
                bool normal = name.EndsWith("_Normal", StringComparison.Ordinal);
                importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !normal;
                importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 8;
                importer.SaveAndReimport();
            }
        }

        private static Texture2D Texture(string name) => Load<Texture2D>(Root + "/Textures/" + name + ".png");
        private static Texture2D MeadowTexture(string name) =>
            Load<Texture2D>("Assets/MochiGrove/PlayerEnvironment/Authoring/Textures/" + name + ".png");
        internal static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) is T asset && asset ? asset : throw new IOException("Missing " + path);

        private static Material Flat(string name, string rgb, float smoothness)
        {
            var material = MaterialAsset(name, Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", ColorHex(rgb));
            material.SetFloat("_Smoothness", smoothness);
            return material;
        }

        private static Material MaterialAsset(string name, Shader shader)
        {
            if (!shader) throw new InvalidOperationException("Required preview shader is missing.");
            var material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, Materials + "/" + name + ".mat");
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Color ColorHex(string rgb)
        {
            if (!ColorUtility.TryParseHtmlString("#" + rgb, out var color)) throw new ArgumentException(rgb, nameof(rgb));
            return color;
        }
    }
}
