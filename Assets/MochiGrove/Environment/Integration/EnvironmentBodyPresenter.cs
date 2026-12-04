using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    public sealed class EnvironmentBodyPresenter : MonoBehaviour
    {
        [SerializeField] private EnvironmentWorldHost host;
        [SerializeField] private EnvironmentBody body;
        [SerializeField] private Renderer[] renderers;
        [SerializeField] private Color cold = new Color(0.15f, 0.6f, 1);
        [SerializeField] private Color neutral = new Color(0.7f, 0.7f, 0.7f);
        [SerializeField] private Color hot = new Color(1, 0.25f, 0.05f);
        [SerializeField] private float visualRangeCelsius = 20;
        [SerializeField] private float neutralCelsius = 20;
        private MaterialPropertyBlock properties;
        private static readonly int ColourId = Shader.PropertyToID("_BaseColor");
        private double previous = double.NaN;
        private void Awake() => properties = new MaterialPropertyBlock();
        private void LateUpdate()
        {
            if (host == null || body == null || renderers == null || !host.TryReadBody(body, out var state) || state.TemperatureCelsius == previous) return;
            previous = state.TemperatureCelsius; float amount = Mathf.Clamp((float)(state.TemperatureCelsius - neutralCelsius) / Mathf.Max(0.01f, visualRangeCelsius), -1, 1);
            var colour = amount < 0 ? Color.Lerp(neutral, cold, -amount) : Color.Lerp(neutral, hot, amount);
            foreach (var target in renderers)
                if (target != null) { target.GetPropertyBlock(properties); properties.SetColor(ColourId, colour); target.SetPropertyBlock(properties); }
        }
        private void OnDisable() { if (renderers != null) foreach (var target in renderers) if (target != null) target.SetPropertyBlock(null); previous = double.NaN; }
    }
}
