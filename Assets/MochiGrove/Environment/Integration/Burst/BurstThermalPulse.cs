using System;
using System.Collections.Generic;
using MochiGrove.Environment.Runtime;
using MochiGrove.Environment.Runtime.Burst;
using MochiGrove.Gameplay.Runtime.Timing;

namespace MochiGrove.Environment.Integration.Burst
{
    /// <summary>Stationary exposure using Environment's solver and the same material writer as other heat sources.</summary>
    public sealed class BurstThermalPulse : IDisposable
    {
        private readonly ThermalWorld world;
        private readonly ThermalSourceLease lease;
        private readonly BurstThermalState source;
        private readonly List<(EnvironmentKey Key, double Joules)> doses = new();
        private long cursor, command;
        private bool activated, disposed, faulted;

        private BurstThermalPulse(ThermalWorld world, ThermalSourceLease lease, in BurstThermalState source)
        {
            this.world = world;
            this.lease = lease;
            this.source = source;
            cursor = source.AppliedUntilTick;
            command = source.Command;
        }

        public static ThermalFailure TryReserve(ThermalWorld world, in BurstThermalState state, out BurstThermalPulse pulse)
        {
            pulse = null;
            if (world == null || state.Version != BurstThermalState.CurrentVersion ||
                !state.Identity.IsValid || !state.Profile.IsValid ||
                string.IsNullOrWhiteSpace(state.RegionId) || !float.IsFinite(state.Origin.x) ||
                !float.IsFinite(state.Origin.y) || !float.IsFinite(state.Origin.z) ||
                state.StartTick < 0 || state.AppliedUntilTick < state.StartTick || state.Command < 0 ||
                state.EndTick <= state.AppliedUntilTick ||
                (state.EndTick - state.StartTick) * SimulationClock.StepSeconds > state.Profile.MaximumSeconds)
                return ThermalFailure.InvalidInput;
            var result = world.TryOpenSource(state.Identity, out var lease);
            if (result == ThermalFailure.None) pulse = new BurstThermalPulse(world, lease, state);
            return result;
        }

        public void Activate()
        {
            if (disposed || activated || !lease.IsAlive) throw new InvalidOperationException("Stale thermal Burst lease.");
            activated = true;
        }

        /// <summary>Advance an interval with known geometry and unchanged owner/support state.</summary>
        public void Advance(long tick, IReadOnlyList<BurstThermalTarget> targets, IEnvironmentExposure geometry, int refinement)
        {
            if (faulted) throw new InvalidOperationException("Thermal Burst finalization faulted.");
            if (!activated || disposed || tick <= cursor) return;

            long until = Math.Min(source.EndTick, tick);
            double seconds = (until - cursor) * SimulationClock.StepSeconds;
            doses.Clear();
            foreach (var target in targets)
            {
                if (!world.TryRead(target.Key, out var sample) || !sample.Active) continue;
                double energy = BurstThermalExposure.Joules(target.Volume, target.Key, target.BelongsToCaster,
                    source.Origin, source.Profile, seconds, refinement, geometry);
                if (energy == 0) continue;
                doses.Add((target.Key, energy));
            }
            doses.Sort((first, second) => first.Key.CompareTo(second.Key));
            for (int i = 1; i < doses.Count; i++)
                if (doses[i].Key.Equals(doses[i - 1].Key))
                    throw new InvalidOperationException("Duplicate thermal target.");
            if (command > long.MaxValue - doses.Count) throw new InvalidOperationException("Thermal cursor exhausted.");
            foreach (var entry in doses)
            {
                var result = world.Deposit(lease, entry.Key, entry.Joules, ++command);
                if (result != ThermalFailure.None)
                {
                    faulted = true;
                    throw new InvalidOperationException("Thermal Burst: " + result);
                }
            }
            cursor = until;
            if (cursor == source.EndTick) Dispose();
        }

        public bool TryCapture(out BurstThermalState state)
        {
            if (faulted) throw new InvalidOperationException("Cannot capture a faulted thermal Burst.");
            state = new BurstThermalState(source.Identity, source.RegionId, source.Origin, source.Profile,
                source.StartTick, cursor, source.EndTick, command);
            return activated && !disposed;
        }

        public void Dispose()
        {
            disposed = true;
            lease.Dispose();
        }
    }
}
