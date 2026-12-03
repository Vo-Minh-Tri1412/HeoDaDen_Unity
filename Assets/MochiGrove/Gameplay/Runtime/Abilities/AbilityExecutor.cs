using System;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.Gameplay.Runtime.Trajectory;

namespace MochiGrove.Gameplay.Runtime.Abilities
{
    public sealed class AbilityExecutor : IDisposable
    {
        private readonly int actor;
        private readonly ActionCoordinator actions;
        private readonly AbilityBudget budget;
        private readonly SimulationClock clock;
        private readonly TimeOverrideService time;
        private readonly IProjectileFactory projectiles;
        private ActionToken token;
        private ProjectileSettings settings;
        private TimeOverrideLease slowMotion;
        private long sequence;
        private long releaseAt;
        private bool disposed;
        public AbilityPhase Phase { get; private set; }
        internal long ExecutionNumber => token.Value;
        public ProjectileSettings CurrentSettings => settings;
        public bool IsCollectingInput => Phase == AbilityPhase.CollectingInput && actions.Owns(token);
        public int ReleaseElapsedTicks => Phase == AbilityPhase.Releasing ? (int)(clock.Tick - releaseAt + settings.RecoveryTicks) : 0;

        public AbilityExecutor(int actorId, ActionCoordinator coordinator, AbilityBudget resources,
            SimulationClock simulation, TimeOverrideService timeOwner, IProjectileFactory factory)
        {
            if (actorId == 0) throw new ArgumentOutOfRangeException(nameof(actorId));
            actor = actorId; actions = coordinator ?? throw new ArgumentNullException(nameof(coordinator));
            budget = resources ?? throw new ArgumentNullException(nameof(resources));
            clock = simulation ?? throw new ArgumentNullException(nameof(simulation));
            time = timeOwner ?? throw new ArgumentNullException(nameof(timeOwner));
            projectiles = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        public AbilityFailure TryExecuteUtility<T>(string id, float cost, int cooldownTicks,
            PrepareAbilityEffect<T> prepare, out T effect) where T : class, IDisposable
        {
            effect = null;
            if (disposed) return AbilityFailure.Cancelled;
            if (prepare == null || cooldownTicks < 0) return AbilityFailure.InvalidRequest;
            if (Phase != AbilityPhase.None || actions.IsBusy) return AbilityFailure.Busy;
            var check = budget.Check(id, cost, clock.Tick);
            if (check != AbilityFailure.None) return check;
            if (!actions.TryAcquire(ActionKind.Ability, out var acquired)) return AbilityFailure.Busy;
            token = acquired;
            T reserved = null;
            try
            {
                var result = prepare(out reserved);
                if (result != AbilityFailure.None) return result;
                if (reserved == null) throw new InvalidOperationException("Accepted utility execution requires an owned effect.");
                if (disposed || !actions.Owns(acquired)) return AbilityFailure.Cancelled;
                result = budget.TryCommit(id, cost, cooldownTicks, clock.Tick);
                if (result != AbilityFailure.None) return result;
                effect = reserved;
                reserved = null;
                return AbilityFailure.None;
            }
            finally
            {
                actions.Release(acquired);
                reserved?.Dispose();
            }
        }

        public AbilityFailure TryBegin(AbilityRequest request, out AbilityHandle handle)
        {
            handle = default;
            if (disposed) return AbilityFailure.Cancelled;
            if (!float.IsFinite(request.InputTimeFactor) || request.InputTimeFactor <= 0 || request.InputTimeFactor > 1 ||
                request.Settings.RecoveryTicks < 1) return AbilityFailure.InvalidRequest;
            if (Phase != AbilityPhase.None || actions.IsBusy) return AbilityFailure.Busy;
            var check = budget.Check(request.Settings.Id, request.Settings.ManaCost, clock.Tick);
            if (check != AbilityFailure.None) return check;
            if (!actions.TryAcquire(ActionKind.Ability, out var acquired)) return AbilityFailure.Busy;
            try { slowMotion = request.InputTimeFactor < 1 ? time.Acquire(request.InputTimeFactor) : null; }
            catch { actions.Release(acquired); throw; }
            token = acquired; settings = request.Settings;
            Phase = AbilityPhase.CollectingInput;
            handle = new AbilityHandle(this, ++sequence);
            return AbilityFailure.None;
        }

        public AbilityFailure Commit(AbilityHandle handle, TrajectorySnapshot trajectory)
        {
            if (!Owns(handle) || !IsCollectingInput) return AbilityFailure.StaleHandle;
            if (trajectory == null || trajectory.Count < 2) return AbilityFailure.InvalidTrajectory;
            var prepared = projectiles.TryPrepare(new ProjectileRequest(actor, token.Value, settings, trajectory), out var reservation);
            if (prepared != AbilityFailure.None) return prepared;
            if (reservation == null) throw new InvalidOperationException("Projectile factory accepted a reservation without an owner.");
            using (reservation)
            {
                // Instantiating a replaceable visual can invoke user callbacks: validate ownership again.
                if (!Owns(handle) || !IsCollectingInput) return AbilityFailure.StaleHandle;
                var result = budget.TryCommit(settings.Id, settings.CostFor(trajectory.Length), settings.CooldownTicks, clock.Tick);
                if (result != AbilityFailure.None) return result;
                Phase = AbilityPhase.Releasing;
                releaseAt = clock.Tick + settings.RecoveryTicks;
                slowMotion?.Dispose(); slowMotion = null;
                if (!reservation.Activate())
                {
                    // Factory guarantees activation after reservation; a reentrant cancellation is not refunded.
                    Cancel(handle);
                    return AbilityFailure.Cancelled;
                }
            }
            return AbilityFailure.None;
        }

        public AbilityFailure Cancel(AbilityHandle handle)
        {
            if (!Owns(handle)) return AbilityFailure.StaleHandle;
            CancelAll();
            return AbilityFailure.None;
        }

        public void Step()
        {
            if (Phase == AbilityPhase.None) return;
            if (!actions.Owns(token) || (Phase == AbilityPhase.Releasing && clock.Tick >= releaseAt)) CancelAll();
        }

        public void CancelAll()
        {
            ++sequence;
            actions.Release(token);
            slowMotion?.Dispose(); slowMotion = null;
            Phase = AbilityPhase.None;
        }

        private bool Owns(AbilityHandle handle) => !disposed && ReferenceEquals(handle.Owner, this) &&
            handle.Value == sequence && Phase != AbilityPhase.None;

        public void Dispose()
        {
            if (disposed) return;
            CancelAll(); disposed = true;
        }
    }
}
