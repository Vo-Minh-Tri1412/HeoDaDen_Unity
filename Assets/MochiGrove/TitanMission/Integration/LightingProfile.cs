using UnityEngine;
using UnityEngine.Rendering;

namespace MochiGrove.TitanMission.Integration
{
    /// <summary>Data-driven three-layer URP lighting, fog, and post-processing profile for The Blue.</summary>
    [CreateAssetMenu(menuName = "MochiGrove/The Blue/Lighting Profile")]
    public sealed class LightingProfile : ScriptableObject
    {
        [Header("1. Key Light (Sun)")]
        public Color sunColor = new Color(1.0f, 0.90f, 0.74f);
        [Min(0.1f)] public float sunIntensity = 1.65f;
        public Vector3 sunEuler = new Vector3(29f, 134f, 0f);
        [Range(0f, 1f)] public float shadowStrength = 0.88f;

        [Header("2. Environment Fill")]
        public AmbientMode ambientMode = AmbientMode.Skybox;
        [Range(0.2f, 2.5f)] public float ambientIntensity = 0.95f;
        [Range(0f, 2f)] public float reflectionIntensity = 0.82f;
        public Color skyColor = new Color(0.56f, 0.72f, 0.89f);
        public Color equatorColor = new Color(0.54f, 0.62f, 0.68f);
        public Color groundColor = new Color(0.20f, 0.24f, 0.21f);

        [Header("3. Atmosphere (Fog)")]
        public Color fogColor = new Color(0.64f, 0.77f, 0.89f);
        [Range(0f, 0.02f)] public float clearFogDensity = 0.0022f;
        [Range(0f, 0.02f)] public float mistFogDensity = 0.0046f;

        [Header("Post-Processing")]
        public float postExposure = 0.10f;
        [Range(-50f, 50f)] public float contrast = 12f;
        [Range(-50f, 50f)] public float saturation = -6f;
        [Range(-30f, 30f)] public float whiteBalanceTemperature = 5f;
        [Min(0.5f)] public float bloomThreshold = 1.12f;
        [Range(0f, 1f)] public float bloomIntensity = 0.18f;

        [Header("Quality Presets")]
        public GraphicsQualityPreset activePreset = GraphicsQualityPreset.Medium;

        public float ShadowDistanceFor(GraphicsQualityPreset preset) => preset switch
        {
            GraphicsQualityPreset.Low => 45f,
            GraphicsQualityPreset.High => 110f,
            _ => 80f
        };

        public int MaxVfxInstancesFor(GraphicsQualityPreset preset) => preset switch
        {
            GraphicsQualityPreset.Low => 32,
            GraphicsQualityPreset.High => 128,
            _ => 64
        };

        public float GrassDensityFor(GraphicsQualityPreset preset) => preset switch
        {
            GraphicsQualityPreset.Low => 0.45f,
            GraphicsQualityPreset.High => 1.0f,
            _ => 0.75f
        };
    }
}
