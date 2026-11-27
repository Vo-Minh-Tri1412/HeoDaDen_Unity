using System;
using System.Collections.Generic;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Timing;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    internal sealed class EnvironmentProjectileObserverFactory : IProjectileObserverFactory, IDisposable
    {
        private readonly EnvironmentWorldHost host;
        private readonly Dictionary<string, ThermalSourceSnapshot> profiles = new Dictionary<string, ThermalSourceSnapshot>(StringComparer.Ordinal);
        private readonly List<EnvironmentProjectileObserver> owned = new List<EnvironmentProjectileObserver>();
        private bool disposed;
        internal EnvironmentProjectileObserverFactory(EnvironmentWorldHost owner, ProjectileThermalBinding[] bindings)
        {
            host = owner;
            foreach (var binding in bindings)
            {
                if (binding == null) throw new InvalidOperationException("Null projectile influence binding.");
                var snapshot = binding.Snapshot();
                if (profiles.ContainsKey(binding.AbilityId)) throw new InvalidOperationException("Duplicate projectile influence ID: " + binding.AbilityId);
                profiles.Add(binding.AbilityId, snapshot);
            }
        }
        public AbilityFailure TryPrepare(ProjectileRequest request, out IProjectileObserver observer)
        {
            observer = null; if (disposed) return AbilityFailure.Cancelled;
            if (!host.Ready)
            {
                host.LastPreparationError = host.LastError ?? "Environmental world is not ready for projectile execution.";
                return AbilityFailure.InvalidRequest;
            }
            if (!profiles.TryGetValue(request.Settings.Id, out var source))
            { host.LastPreparationError = "No environmental source mapping for ability: " + request.Settings.Id; return AbilityFailure.InvalidRequest; }
            if (request.Path == null || request.Path.Count < 2 || source.MaximumSeconds < request.Settings.LifetimeTicks * SimulationClock.StepSeconds)
            { host.LastPreparationError = "Source lifetime must cover projectile lifetime, and a committed path is required."; return AbilityFailure.InvalidRequest; }
            Bounds bounds = new Bounds(request.Path[0], Vector3.zero);
            for (int i = 1; i < request.Path.Count; ++i) bounds.Encapsulate(request.Path[i]); bounds.Expand(source.Radius * 2);
            var identity = new SourceIdentity(new Guid(request.ActorId, 0x0C01, 0x0114, new byte[8]), request.ExecutionId);
            var result = host.Influences.TryOpen(identity, source, bounds, out var influence);
            if (result != ThermalFailure.None) return result == ThermalFailure.Capacity ? AbilityFailure.CapacityReached : AbilityFailure.InvalidRequest;
            var prepared = new EnvironmentProjectileObserver(this, influence, request.Settings.Speed); owned.Add(prepared); observer = prepared;
            return AbilityFailure.None;
        }
        internal void ReportFailure(ThermalFailure failure) { host.LastPreparationError = "Projectile environmental execution stopped: " + failure; }
        internal void Release(EnvironmentProjectileObserver observer) => owned.Remove(observer);
        public void Dispose() { if (disposed) return; disposed = true; while (owned.Count > 0) owned[owned.Count - 1].Dispose(); }
    }
}
