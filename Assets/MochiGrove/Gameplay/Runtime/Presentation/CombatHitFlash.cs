using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Presentation
{
    [DisallowMultipleComponent]
    internal sealed class CombatHitFlash : MonoBehaviour
    {
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock block;
        private Renderer target;
        private Material[] materials;
        private int[] properties;
        private Color[] baseline, applied;
        private Color tint;
        private float start;

        private void Awake() => block = new MaterialPropertyBlock();

        internal static void Play(Renderer renderer, Color color)
        {
            if (!renderer) return;
            if (!renderer.TryGetComponent(out CombatHitFlash flash))
                flash = renderer.gameObject.AddComponent<CombatHitFlash>();
            flash.Begin(renderer, color);
        }

        private void Begin(Renderer renderer, Color color)
        {
            Restore();
            target = renderer;
            materials = renderer.sharedMaterials;
            if (properties == null || properties.Length != materials.Length)
            {
                properties = new int[materials.Length];
                baseline = new Color[materials.Length];
                applied = new Color[materials.Length];
            }
            for (int i = 0; i < materials.Length; i++)
            {
                var material = materials[i];
                int property = material && material.HasProperty(Emission) && material.IsKeywordEnabled("_EMISSION")
                    ? Emission : material && material.HasProperty(BaseColor) ? BaseColor : 0;
                properties[i] = property;
                if (property == 0) continue;
                target.GetPropertyBlock(block, i);
                applied[i] = baseline[i] = block.HasProperty(property)
                    ? block.GetColor(property) : material.GetColor(property);
            }
            start = Time.unscaledTime;
            tint = color;
            Apply(1);
            enabled = true;
        }

        private void LateUpdate()
        {
            float elapsed = Time.unscaledTime - start;
            if (elapsed >= .15f)
            {
                enabled = false;
                return;
            }
            Apply(1 - Mathf.Clamp01((elapsed - .09f) / .06f));
        }

        private void Apply(float intensity)
        {
            if (!target) return;
            for (int i = 0; i < properties.Length; i++)
            {
                int property = properties[i];
                if (property == 0) continue;
                target.GetPropertyBlock(block, i);
                var live = block.HasProperty(property)
                    ? block.GetColor(property) : materials[i].GetColor(property);
                if (live != applied[i]) baseline[i] = live;
                Color color = property == Emission ? baseline[i] + tint * intensity :
                    Color.Lerp(baseline[i], tint, .64f * intensity);
                color.a = baseline[i].a;
                block.SetColor(property, applied[i] = color);
                target.SetPropertyBlock(block, i);
            }
        }

        private void OnDisable() => Restore();

        private void Restore()
        {
            Apply(0);
            target = null;
        }
    }
}
