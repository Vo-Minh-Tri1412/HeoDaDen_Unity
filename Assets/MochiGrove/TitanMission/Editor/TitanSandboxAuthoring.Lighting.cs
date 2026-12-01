using System;
using System.IO;
using System.Linq;
using MochiGrove.Gameplay.Runtime.View;
using MochiGrove.TitanMission.Integration;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Editor
{
    public static partial class TitanMissionAuthoring
    {
        public static void ConfigureLighting(TitanMissionHost host)
        {
            var profile = EnsureAsset<LightingProfile>(SandboxContent + "/LightingProfile.asset");
            var defaults = ScriptableObject.CreateInstance<LightingProfile>();
            try { EditorUtility.CopySerialized(defaults, profile); }
            finally { Object.DestroyImmediate(defaults); }
            EditorUtility.SetDirty(profile);

            // 1. Key Light (Sun)
            var sun = RenderSettings.sun ? RenderSettings.sun :
                Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).FirstOrDefault(l => l.type == LightType.Directional);
            if (sun)
            {
                sun.color = profile.sunColor;
                sun.intensity = profile.sunIntensity;
                sun.transform.rotation = Quaternion.Euler(profile.sunEuler);
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = profile.shadowStrength;
                RenderSettings.sun = sun;
                EditorUtility.SetDirty(sun);
            }

            // 2. Environment Fill (Skybox + balanced fill + reflections)
            var sky = AssetDatabase.LoadAssetAtPath<Material>(Corridor + "/Baked/Corridor sky.mat");
            if (sky) RenderSettings.skybox = sky;
            RenderSettings.ambientMode = profile.ambientMode;
            RenderSettings.ambientIntensity = profile.ambientIntensity;
            RenderSettings.reflectionIntensity = profile.reflectionIntensity;
            RenderSettings.ambientSkyColor = profile.skyColor;
            RenderSettings.ambientEquatorColor = profile.equatorColor;
            RenderSettings.ambientGroundColor = profile.groundColor;
            DynamicGI.UpdateEnvironment();

            // 3. Atmosphere (ExponentialSquared horizon fog)
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = profile.fogColor;
            RenderSettings.fogDensity = profile.clearFogDensity;

            // 4. Global Volume & Post-Processing (persist sub-assets cleanly on TheBlueVolumeProfile)
            var volumeProfile = EnsureAsset<VolumeProfile>(SandboxContent + "/TheBlueVolumeProfile.asset");
            ConfigureVolumeProfile(volumeProfile, profile);
            var volumeNode = GameObject.Find("ThreeLayerPostVolume");
            if (!volumeNode)
            {
                volumeNode = new GameObject("ThreeLayerPostVolume");
                volumeNode.transform.SetParent(host.transform, false);
            }
            if (!volumeNode.TryGetComponent<Volume>(out var volume)) volume = volumeNode.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = volumeProfile;
            EditorUtility.SetDirty(volume);

            // 5. Subtle contact SSAO on PC_Renderer
            EnsureRendererSsao();

            // 6. Gameplay Camera: enable Post-Processing & SMAA
            var view = (ThirdPersonView)new SerializedObject(host).FindProperty("view").objectReferenceValue;
            if (view && view.Camera)
            {
                var uac = view.Camera.GetUniversalAdditionalCameraData();
                uac.renderPostProcessing = true;
                uac.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                uac.antialiasingQuality = AntialiasingQuality.High;
                EditorUtility.SetDirty(view.Camera);
                EditorUtility.SetDirty(uac);
            }

            // 6. Trail blend shader migration (eliminates 5.8cm square dither holes on Corridor trails)
            var trailShader = AssetDatabase.LoadAssetAtPath<Shader>(Corridor + "/Authoring/CorridorTrail.shader");
            if (trailShader)
            {
                foreach (string trailMat in new[] { Corridor + "/Baked/Trail.mat", Corridor + "/Baked/Shoulder wash.mat" })
                {
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(trailMat);
                    if (mat && mat.shader != trailShader)
                    {
                        mat.shader = trailShader;
                        EditorUtility.SetDirty(mat);
                    }
                }
            }

            // 7. Vegetation & Terrain material tuning (low smoothness, two-sided leaves)
            TuneVegetationMaterials();

            // 8. Bind LightingProfile onto TitanSandbox
            var sandbox = host.GetComponent<TitanSandbox>();
            if (sandbox)
            {
                Fields(sandbox, fields =>
                {
                    var prop = fields.FindProperty("lightingProfile");
                    if (prop != null) prop.objectReferenceValue = profile;
                });
            }

            Debug.Log("[The Blue Lighting] Configured 3-layer URP lighting, Global Volume, SMAA, and trail/vegetation materials.");
        }

        private static void ConfigureVolumeProfile(VolumeProfile vp, LightingProfile lp)
        {
            vp.components.RemoveAll(c => !c);

            T EnsureComponent<T>() where T : VolumeComponent
            {
                if (!vp.TryGet<T>(out var comp) || !comp)
                    comp = vp.Add<T>(true);
                comp.hideFlags |= HideFlags.HideInHierarchy;
                if (!AssetDatabase.Contains(comp))
                    AssetDatabase.AddObjectToAsset(comp, vp);
                return comp;
            }

            var tone = EnsureComponent<Tonemapping>();
            tone.active = true;
            tone.mode.Override(TonemappingMode.ACES);

            var color = EnsureComponent<ColorAdjustments>();
            color.active = true;
            color.postExposure.Override(lp.postExposure);
            color.contrast.Override(lp.contrast);
            color.saturation.Override(lp.saturation);

            var split = EnsureComponent<SplitToning>();
            split.active = true;
            split.shadows.Override(new Color(0.56f, 0.70f, 0.85f, 1f));
            split.highlights.Override(new Color(1.0f, 0.91f, 0.77f, 1f));
            split.balance.Override(10f);

            var wb = EnsureComponent<WhiteBalance>();
            wb.active = true;
            wb.temperature.Override(lp.whiteBalanceTemperature);
            wb.tint.Override(2f);

            var bloom = EnsureComponent<Bloom>();
            bloom.active = true;
            bloom.threshold.Override(lp.bloomThreshold);
            bloom.intensity.Override(lp.bloomIntensity);
            bloom.scatter.Override(0.68f);

            var vignette = EnsureComponent<Vignette>();
            vignette.active = true;
            vignette.intensity.Override(0.14f);
            vignette.smoothness.Override(0.42f);

            foreach (var c in vp.components)
                if (c) EditorUtility.SetDirty(c);
            vp.isDirty = true;
            EditorUtility.SetDirty(vp);
            AssetDatabase.SaveAssets();
        }

        private static void EnsureRendererSsao()
        {
            const string rendererPath = "Assets/Settings/PC_Renderer.asset";
            var rendererData = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(rendererPath);
            if (!rendererData) return;

            var ssaoType = typeof(UniversalRendererData).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
            if (ssaoType == null) return;

            ScriptableRendererFeature ssao = rendererData.rendererFeatures
                .FirstOrDefault(f => f && f.GetType() == ssaoType);
            if (!ssao)
            {
                ssao = (ScriptableRendererFeature)ScriptableObject.CreateInstance(ssaoType);
                ssao.name = "ScreenSpaceAmbientOcclusion";
                ssao.hideFlags |= HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(ssao, rendererData);
                AssetDatabase.SaveAssets();

                long localId = 0;
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ssao, out _, out localId);

                var rdSo = new SerializedObject(rendererData);
                var features = rdSo.FindProperty("m_RendererFeatures");
                var featureMap = rdSo.FindProperty("m_RendererFeatureMap");
                int idx = features.arraySize;
                features.arraySize = idx + 1;
                features.GetArrayElementAtIndex(idx).objectReferenceValue = ssao;
                if (featureMap != null)
                {
                    featureMap.arraySize = idx + 1;
                    featureMap.GetArrayElementAtIndex(idx).longValue = localId;
                }
                rdSo.ApplyModifiedPropertiesWithoutUndo();
            }

            ssao.SetActive(true);
            var ssaoSo = new SerializedObject(ssao);
            var settings = ssaoSo.FindProperty("m_Settings");
            if (settings != null)
            {
                void SetBool(string name, bool v) { var p = settings.FindPropertyRelative(name); if (p != null) p.boolValue = v; }
                void SetInt(string name, int v) { var p = settings.FindPropertyRelative(name); if (p != null) p.intValue = v; }
                void SetEnum(string name, int v) { var p = settings.FindPropertyRelative(name); if (p != null) p.enumValueIndex = v; }
                void SetFloat(string name, float v) { var p = settings.FindPropertyRelative(name); if (p != null) p.floatValue = v; }

                SetBool("Downsample", true);
                SetBool("AfterOpaque", false);
                SetEnum("Source", 1); // DepthNormals
                SetEnum("NormalSamples", 1); // Medium
                SetFloat("Intensity", 0.55f);
                SetFloat("DirectLightingStrength", 0.15f);
                SetFloat("Radius", 0.25f);
                SetEnum("Samples", 1); // Medium
                SetEnum("BlurQuality", 1); // Medium
                SetFloat("Falloff", 65f);
                SetInt("SampleCount", -1);
            }
            ssaoSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ssao);
            rendererData.SetDirty();
            EditorUtility.SetDirty(rendererData);
            AssetDatabase.SaveAssets();
        }

        private static void TuneVegetationMaterials()
        {
            string[] dirs =
            {
                "Assets/MochiGrove/TitanMission/Content/ForestPilot",
                "Assets/MochiGrove/World/BlueCorridor",
                "Assets/MochiGrove/World/BiomeCover/Baked/Grass"
            };
            foreach (string dir in dirs)
            {
                if (!Directory.Exists(dir)) continue;
                foreach (string path in Directory.GetFiles(dir, "*.mat", SearchOption.AllDirectories))
                {
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(path.Replace('\\', '/'));
                    if (!mat) continue;
                    bool dirty = false;
                    if (!mat.enableInstancing)
                    {
                        mat.enableInstancing = true;
                        dirty = true;
                    }
                    bool isWater = path.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   path.IndexOf("Creek", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   path.IndexOf("Ice", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!isWater && mat.HasProperty("_Smoothness") && mat.GetFloat("_Smoothness") > 0.08f)
                    {
                        mat.SetFloat("_Smoothness", 0.04f);
                        dirty = true;
                    }
                    bool isFoliage = path.IndexOf("Leaf", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                     path.IndexOf("Canopy", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                     path.IndexOf("Grass", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                     path.IndexOf("Shrub", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                     path.IndexOf("Fern", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                     path.IndexOf("Needle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                     path.IndexOf("Spruce", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (isFoliage && mat.HasProperty("_Cull") && mat.GetFloat("_Cull") > 0.5f)
                    {
                        mat.SetFloat("_Cull", 0f);
                        dirty = true;
                    }
                    if (dirty) EditorUtility.SetDirty(mat);
                }
            }
        }
    }
}
