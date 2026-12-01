using System;
using System.Collections.Generic;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    internal sealed class EnvironmentProjectileObserverFactory : IProjectileObserverFactory, IDisposable
    {
        private readonly EnvironmentWorldHost host;
        private readonly Dictionary<string, (ThermalSourceSnapshot source, float impactSeconds)> profiles = new(StringComparer.Ordinal);
        private readonly List<EnvironmentProjectileObserver> owned = new List<EnvironmentProjectileObserver>();
        private bool disposed;
        internal EnvironmentProjectileObserverFactory(EnvironmentWorldHost owner, ProjectileThermalBinding[] bindings)
        {
            host = owner;
            foreach (var binding in bindings ?? Array.Empty<ProjectileThermalBinding>())
            {
                if (binding == null) throw new InvalidOperationException("Null projectile influence binding.");
                var snapshot = binding.Snapshot();
                if (profiles.ContainsKey(binding.AbilityId)) throw new InvalidOperationException("Duplicate projectile influence ID: " + binding.AbilityId);
                profiles.Add(binding.AbilityId, (snapshot, binding.ImpactExposureSeconds));
            }
        }
        public AbilityFailure TryPrepare(ProjectileRequest request, out IProjectileObserver observer)
        {
            observer = null;
            if (disposed) return AbilityFailure.Cancelled;
            if (!host.Ready)
            {
                host.LastPreparationError = host.LastError ?? "Environmental world is not ready for projectile execution.";
                return AbilityFailure.InvalidRequest;
            }
            bool hasThermal = profiles.TryGetValue(request.Settings.Id ?? "", out var thermal);
            var authored = request.Settings.WorldInfluences;
            if (!hasThermal && authored.Count == 0)
            {
                host.LastPreparationError = "No world influence configured for ability: " + request.Settings.Id;
                return AbilityFailure.InvalidRequest;
            }
            if (request.Path == null || request.Path.Count < 2)
            {
                host.LastPreparationError = "A committed path is required.";
                return AbilityFailure.InvalidRequest;
            }

            var effects = new IWorldInfluence[authored.Count + (hasThermal ? 1 : 0)];
            bool transferred = false;
            host.LastPreparationError = null;
            try
            {
                int next = 0;
                var bounds = new Bounds(request.Path[0], Vector3.zero);
                for (int i = 1; i < request.Path.Count; ++i) bounds.Encapsulate(request.Path[i]);
                double travelSeconds = request.Settings.LifetimeTicks * SimulationClock.StepSeconds;
                WorldInfluenceContext Context(int index) =>
                    new WorldInfluenceContext(host, host.OcclusionMask, bounds, request.ActorId, request.ExecutionId, index, travelSeconds, request.Path);
                if (hasThermal)
                {
                    effects[next] = ThermalWorldInfluence.Open(host, Context(next + 1), thermal.source, thermal.impactSeconds);
                    next++;
                }
                foreach (var profile in authored)
                {
                    if (!profile) throw new InvalidOperationException("A projectile influence asset is missing.");
                    var effect = profile.Open(Context(next + 1));
                    effects[next++] = effect;
                    if (effect?.IsActive != true) throw new InvalidOperationException("Inactive projectile influence: " + profile.name);
                }

                if (disposed || !host.Ready) return AbilityFailure.Cancelled;
                var prepared = new EnvironmentProjectileObserver(this, effects, request.Settings.Speed);
                owned.Add(prepared);
                observer = prepared;
                transferred = true;
                return AbilityFailure.None;
            }
            catch (ThermalPreparationException error)
            {
                host.LastPreparationError ??= error.Message;
                return error.Failure == ThermalFailure.Capacity ? AbilityFailure.CapacityReached : AbilityFailure.InvalidRequest;
            }
            catch (Exception error) when (error is InvalidOperationException or ArgumentException)
            {
                host.LastPreparationError = error.Message;
                return AbilityFailure.InvalidRequest;
            }
            finally
            {
                if (!transferred) EnvironmentProjectileObserver.DisposeEffects(effects);
            }
        }

        internal void ReportFailure() => host.LastPreparationError ??= "Projectile world influence stopped.";
        internal bool ExtractsHeat(string abilityId) => abilityId != null &&
            profiles.TryGetValue(abilityId, out var profile) && profile.source.PowerDensity < 0;
        internal void Release(EnvironmentProjectileObserver observer) => owned.Remove(observer);
        public void Dispose() { if (disposed) return; disposed = true; while (owned.Count > 0) owned[owned.Count - 1].Dispose(); }
    }
}
