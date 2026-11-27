using MochiGrove.Environment.Runtime;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    // Swaps authored appearance only; phase cannot change collision or damage through this component.
    public sealed class EnvironmentPhasePresentation : MonoBehaviour
    {
        [SerializeField] private EnvironmentWorldHost host;
        [SerializeField] private EnvironmentBody body;
        [SerializeField] private Renderer surface;
        [SerializeField] private Material liquidAppearance, solidAppearance;
        private Material original, applied;
        private void Awake() { if (surface != null) original = surface.sharedMaterial; }
        private void LateUpdate()
        {
            if (host == null || body == null || surface == null || liquidAppearance == null || solidAppearance == null ||
                !host.TryReadBody(body, out var state)) return;
            var appearance = state.Phase == ThermalPhase.Solid ? solidAppearance : liquidAppearance;
            if (applied == appearance) return;
            surface.sharedMaterial = appearance; applied = appearance;
        }
        private void OnDisable() { if (surface != null && applied != null) surface.sharedMaterial = original; applied = null; }
    }
}
