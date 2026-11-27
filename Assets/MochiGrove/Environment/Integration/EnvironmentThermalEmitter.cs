using System;
using MochiGrove.Environment.Runtime;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    public sealed class EnvironmentThermalEmitter : MonoBehaviour
    {
        [SerializeField] private EnvironmentWorldHost host;
        [SerializeField] private ThermalSourceProfile profile;
        [SerializeField] private string sourceGuid;
        [SerializeField] private bool emitting;
        private IThermalInfluence source;
        private long sequence, lastTick = -1;
        private Vector3 position;
        public bool Emitting => emitting;
        public string LastError { get; private set; }
        public void SetEmitting(bool value) { emitting = value; if (!value) Close(); }
        public void Step(long tick)
        {
            if (tick <= lastTick) return; lastTick = tick;
            if (!isActiveAndEnabled || !emitting || host == null || !host.Ready) { Close(); return; }
            if (!host.Simulation.RegionActive(host.Grid.Region(host.Grid.X(transform.position.x), host.Grid.Z(transform.position.z)))) { Close(); return; }
            if (source != null && (!source.IsActive || position != transform.position)) Close();
            if (source == null)
            {
                if (profile == null || !Guid.TryParse(sourceGuid, out var id) || id == Guid.Empty) { LastError = "Emitter requires an explicit profile and GUID."; emitting = false; return; }
                var snapshot = profile.Snapshot(); position = transform.position;
                var result = host.Influences.TryOpen(new SourceIdentity(id, ++sequence), snapshot, new Bounds(position, Vector3.one * snapshot.Radius * 2), out source);
                if (result != ThermalFailure.None) { LastError = host.LastPreparationError ?? result.ToString(); emitting = false; return; }
                LastError = null;
            }
            var applied = source.Apply(new SweptInfluenceInterval(position, position, 1.0 / 60));
            if (applied != ThermalFailure.None) { LastError = applied.ToString(); emitting = false; Close(); }
        }
        private void Close()
        {
            source?.Dispose(); source = null;
            if (host != null && host.Ready) host.Simulation.Flush();
        }
        private void OnDisable() => Close();
    }
}
