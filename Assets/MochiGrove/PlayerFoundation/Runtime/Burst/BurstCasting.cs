using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime.Burst
{
    /// <summary>One actor's staged casting, using the shared participation gate and resource owner.</summary>
    public sealed class BurstCasting : IBurstCasting
    {
        private readonly SubjectRef actor;
        private readonly AbilityBudget budget;
        private readonly IActionParticipation actions;
        private readonly Func<string, MagicElement> elementById;
        private readonly Func<string, CastMethod> methodById;
        private readonly Func<string, string, bool> canCast;
        private readonly Func<string, bool> hasFlag;
        private readonly IBurstPreparation preparation;
        private readonly List<BurstCastRecord> committed = new();

        private ActionExecutionId active;
        private MagicElement element;
        private CastMethod method;
        private BurstOutcomeProfile outcome;
        private string skillId;
        private long startedTick, releaseTick, recoveryEndTick, highestSequence;
        private int cooldownTicks, recoveryTicks, durationTicks;
        private float reserve;
        private bool hasReleased, stepping, finalizing, faulted;

        public event Action<BurstRelease> Released;
        public bool Faulted => faulted;
        public ActionExecutionId Active => active;
        public long StartedTick => startedTick;
        public long ReleaseTick => releaseTick;
        public long RecoveryEndTick => recoveryEndTick;
        public bool InRecovery => active.Number > 0 && hasReleased;

        public BurstCasting(in SubjectRef actor, AbilityBudget budget, IActionParticipation actions,
            Func<string, MagicElement> elementById, Func<string, CastMethod> methodById,
            Func<string, string, bool> canCast, Func<string, bool> hasFlag, IBurstPreparation preparation)
        {
            if (!BurstId.Valid(new ActionExecutionId(actor, 1))) throw new ArgumentException(nameof(actor));
            this.actor = actor;
            this.budget = budget ?? throw new ArgumentNullException(nameof(budget));
            this.actions = actions ?? throw new ArgumentNullException(nameof(actions));
            this.elementById = elementById ?? throw new ArgumentNullException(nameof(elementById));
            this.methodById = methodById ?? throw new ArgumentNullException(nameof(methodById));
            this.canCast = canCast ?? throw new ArgumentNullException(nameof(canCast));
            this.hasFlag = hasFlag;
            this.preparation = preparation ?? throw new ArgumentNullException(nameof(preparation));
        }

        public AbilityFailure TryStart(in ActionExecutionId execution, string elementId, string methodId,
            long tick, float minimumManaAfterRelease)
        {
            if (faulted || !BurstId.Valid(execution) || !execution.Driver.Equals(actor) ||
                !BurstId.Valid(elementId) || !BurstId.Valid(methodId) || tick < 0 ||
                !float.IsFinite(minimumManaAfterRelease) || minimumManaAfterRelease < 0)
                return AbilityFailure.InvalidRequest;
            if (stepping) return AbilityFailure.Busy;

            if (execution.Number <= highestSequence)
            {
                if (active.Equals(execution) && !hasReleased)
                    return Matches(element.Id, method.Id, reserve, elementId, methodId, minimumManaAfterRelease)
                        ? AbilityFailure.None : AbilityFailure.InvalidRequest;
                int index = FindCommit(execution.Number);
                if (index < 0) return AbilityFailure.StaleHandle;
                var old = committed[index];
                return Matches(old.Plan.ElementId, old.Plan.MethodId, old.MinimumManaAfterRelease,
                    elementId, methodId, minimumManaAfterRelease) ? AbilityFailure.None : AbilityFailure.InvalidRequest;
            }

            if (active.Number > 0) return AbilityFailure.Busy;
            var selectedElement = elementById(elementId);
            var selectedMethod = methodById(methodId);
            if (!selectedElement || !selectedMethod || selectedElement.Id != elementId || selectedMethod.Id != methodId ||
                !canCast(elementId, methodId)) return AbilityFailure.InvalidRequest;
            var failure = SpellComposer.ResolveBurst(selectedElement, selectedMethod, hasFlag, out var selectedOutcome);
            if (failure != AbilityFailure.None) return failure;
            string selectedSkill = SpellComposer.SkillId(selectedElement, selectedMethod);
            failure = budget.Check(selectedSkill, 0, tick);
            if (failure != AbilityFailure.None) return failure;
            int windUp = selectedMethod.BurstSettings.WindUpTicks;
            int recovery = selectedMethod.BurstSettings.RecoveryTicks;
            int duration = selectedOutcome.DurationTicks;
            int cooldown = selectedOutcome switch
            {
                BurstCloakProfile cloak => cloak.CooldownTicks,
                BurstFlareProfile flare => flare.CooldownTicks,
                _ => selectedMethod.CooldownTicks
            };
            if (tick > long.MaxValue - windUp - Math.Max(duration, Math.Max(cooldown, recovery)))
                return AbilityFailure.InvalidRequest;
            if (!actions.TryAcquire(execution, ActionKind.Ability, null)) return AbilityFailure.Busy;

            active = execution;
            highestSequence = execution.Number;
            element = selectedElement;
            method = selectedMethod;
            outcome = selectedOutcome;
            skillId = selectedSkill;
            reserve = minimumManaAfterRelease;
            startedTick = tick;
            releaseTick = tick + windUp;
            recoveryTicks = recovery;
            cooldownTicks = cooldown;
            durationTicks = duration;
            return AbilityFailure.None;
        }

        /// <summary>Called after the motor from the session tick. Origin is the resolved body point at release.</summary>
        public AbilityFailure Step(long tick, string regionId, Vector3 origin)
        {
            if (faulted) throw new InvalidOperationException("Burst finalization faulted.");
            if (stepping) return AbilityFailure.Busy;
            if (active.Number <= 0) return AbilityFailure.None;
            if (!actions.Owns(active)) return End(hasReleased ? AbilityFailure.None : AbilityFailure.Cancelled);
            if (hasReleased) return tick >= recoveryEndTick ? End(AbilityFailure.None) : AbilityFailure.None;
            if (tick < releaseTick) return AbilityFailure.None;

            if (string.IsNullOrWhiteSpace(regionId) || !Finite(origin) || !canCast(element.Id, method.Id) ||
                tick > long.MaxValue - Math.Max(durationTicks, Math.Max(cooldownTicks, recoveryTicks)))
                return End(AbilityFailure.InvalidRequest);
            float radius = 0;
            float cost = outcome.FixedMana.GetValueOrDefault();
            if (!outcome.FixedMana.HasValue &&
                !method.BurstSettings.TryPrice(budget.Mana, method.BaseMana, method.ManaPerMetre, out radius, out cost))
                return End(AbilityFailure.InsufficientMana);

            var plan = new BurstPlan(active, element.Id, method.Id, outcome.Id, regionId, origin, tick,
                tick + durationTicks, radius, cost);
            stepping = true;
            try
            {
                var status = preparation.TryPrepare(plan, out var reservation);
                using (reservation)
                {
                    if (status != AbilityFailure.None) return End(status);
                    if (reservation == null) return End(AbilityFailure.InvalidRequest);
                    if (reservation is BurstEffectLease checkedLease)
                    {
                        status = checkedLease.Revalidate();
                        if (status != AbilityFailure.None) return End(status);
                    }
                    if (!active.Equals(plan.Execution) || !actions.Owns(active) || !canCast(plan.ElementId, plan.MethodId))
                        return End(AbilityFailure.Cancelled);
                    if ((double)budget.Mana - cost < reserve) return End(AbilityFailure.InsufficientMana);
                    status = budget.TryCommit(skillId, cost, cooldownTicks, tick);
                    if (status != AbilityFailure.None) return End(status);

                    finalizing = true;
                    hasReleased = true;
                    recoveryEndTick = tick + recoveryTicks;
                    committed.Add(new BurstCastRecord(plan, startedTick, recoveryEndTick, reserve));
                    reservation.Activate();
                }
            }
            catch
            {
                // A failed finalization must stop the tick before further actions or checkpoint writes.
                faulted = finalizing;
                throw;
            }
            finally
            {
                finalizing = stepping = false;
            }

            if (tick >= recoveryEndTick) End(AbilityFailure.None);
            Released?.Invoke(new BurstRelease(plan));
            return AbilityFailure.None;
        }

        public void Interrupt()
        {
            if (!faulted && !finalizing && active.Number > 0) End(AbilityFailure.Cancelled);
        }

        public BurstCastingSnapshot Capture()
        {
            if (faulted || stepping) throw new InvalidOperationException("Cannot capture during Burst finalization.");
            return new BurstCastingSnapshot(highestSequence, InRecovery ? active.Number : 0, committed.ToArray());
        }

        /// <summary>Restore during C00 binding before stepping the actor or subscribing its listeners.</summary>
        public bool TryRestore(long tick, in BurstCastingSnapshot snapshot)
        {
            if (faulted || snapshot.Version != BurstCastingSnapshot.CurrentVersion ||
                highestSequence != 0 || active.Number > 0 || tick < 0 ||
                snapshot.HighestSequence < 0 || snapshot.RecoverySequence < 0 || snapshot.Committed == null)
                return false;
            long previous = 0;
            BurstCastRecord? recovery = null;
            foreach (var record in snapshot.Committed)
            {
                var plan = record.Plan;
                if (plan.Execution.Number <= previous || plan.Execution.Number > snapshot.HighestSequence ||
                    !plan.Execution.Driver.Equals(actor) || !BurstId.Valid(plan.ElementId) ||
                    !BurstId.Valid(plan.MethodId) || !BurstId.Valid(plan.ProfileId) ||
                    string.IsNullOrWhiteSpace(plan.RegionId) || !Finite(plan.Origin) ||
                    record.StartedTick < 0 || plan.Tick < record.StartedTick || plan.Tick > tick ||
                    plan.EndTick <= plan.Tick || record.RecoveryEndTick < plan.Tick ||
                    !float.IsFinite(record.MinimumManaAfterRelease) || record.MinimumManaAfterRelease < 0 ||
                    !float.IsFinite(plan.CostMana) || plan.CostMana < 0 ||
                    !float.IsFinite(plan.RadiusMeters) || plan.RadiusMeters < 0)
                    return false;
                previous = plan.Execution.Number;
                if (previous == snapshot.RecoverySequence) recovery = record;
            }
            if (snapshot.RecoverySequence > 0 &&
                (!recovery.HasValue || snapshot.RecoverySequence != snapshot.HighestSequence)) return false;
            if (recovery.HasValue && recovery.Value.RecoveryEndTick > tick)
            {
                var record = recovery.Value;
                if (!actions.TryAcquire(record.Plan.Execution, ActionKind.Ability, null)) return false;
                active = record.Plan.Execution;
                startedTick = record.StartedTick;
                releaseTick = record.Plan.Tick;
                recoveryEndTick = record.RecoveryEndTick;
                hasReleased = true;
            }
            highestSequence = snapshot.HighestSequence;
            committed.AddRange(snapshot.Committed);
            return true;
        }

        private AbilityFailure End(AbilityFailure status)
        {
            if (active.Number > 0) actions.Release(active);
            active = default;
            hasReleased = false;
            element = null;
            method = null;
            outcome = null;
            return status;
        }

        private int FindCommit(long number)
        {
            int first = 0;
            int last = committed.Count - 1;
            while (first <= last)
            {
                int middle = first + (last - first) / 2;
                long current = committed[middle].Plan.Execution.Number;
                if (number == current) return middle;
                if (number < current) last = middle - 1;
                else first = middle + 1;
            }
            return -1;
        }

        private static bool Matches(string oldElement, string oldMethod, float oldReserve,
            string newElement, string newMethod, float newReserve) =>
            oldElement == newElement && oldMethod == newMethod && oldReserve == newReserve;

        internal static bool Finite(Vector3 value) =>
            float.IsFinite(value.x) && float.IsFinite(value.y) && float.IsFinite(value.z);
    }
}
