using MochiGrove.Gameplay.Runtime.Damage;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    // Disabled fixture policy by default. This adapter does not establish injury rules for the game.
    public sealed class EnvironmentDamagePolicy : MonoBehaviour
    {
        [SerializeField] private EnvironmentWorldHost host;
        [SerializeField] private EnvironmentBody body;
        [SerializeField] private HealthReceiver receiver;
        [SerializeField] private bool policyEnabled;
        [SerializeField] private float belowCelsius;
        [SerializeField, Min(0.01f)] private float damagePerPulse = 5;
        [SerializeField, Min(1)] private int ticksBetweenPulses = 60;
        [SerializeField] private int environmentActorId = -1;
        [SerializeField] private string policyId = "thermal-fixture";
        private readonly HitResolver resolver = new HitResolver();
        private long nextTick, execution;
        public void Step(long tick)
        {
            if (!policyEnabled || !isActiveAndEnabled || host == null || body == null || receiver == null || tick < nextTick ||
                !host.TryReadBody(body, out var state) || !state.Active || state.TemperatureCelsius >= belowCelsius) return;
            if (environmentActorId == 0 || damagePerPulse <= 0 || !float.IsFinite(damagePerPulse) || ticksBetweenPulses < 1 || string.IsNullOrWhiteSpace(policyId))
                throw new System.InvalidOperationException("Invalid fixture damage policy.");
            nextTick = tick + ticksBetweenPulses; resolver.Begin(environmentActorId, ++execution);
            resolver.TryApply(receiver, new HitRequest(environmentActorId, execution, policyId, damagePerPulse, body.transform.position, Vector3.up));
        }
        private void OnDisable() { resolver.Cancel(); nextTick = 0; }
    }
}
