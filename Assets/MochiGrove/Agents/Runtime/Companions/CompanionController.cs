using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime.Contracts.Companions;

namespace MochiGrove.Agents.Runtime.Companions
{
    // One recruited companion and its directed relationship in one attempt.
    public sealed partial class CompanionController : ICompanion
    {
        private readonly AgentId companion, partner, horse;
        private readonly string attempt, definition, saddle;
        private readonly ICompanionExecutionWorld world;
        private readonly CompanionRiskPolicy risk;
        private readonly IReadOnlyDictionary<string, CompanionJob> jobs;
        private readonly IReadOnlyDictionary<string, CompanionChoicePolicy> policies;
        private readonly Dictionary<(string Id, int Revision), ReplyFact> replies = new();
        private readonly HashSet<string> choices = new(StringComparer.Ordinal);
        private readonly HashSet<string> evidence = new(StringComparer.Ordinal);
        private readonly HashSet<string> traces = new(StringComparer.Ordinal);
        private readonly IReadOnlyDictionary<CompanionConstraint, string> reasons;
        private int affinity;
        private CompanionRequest? active, counteroffer;
        private CompanionSignalAgreement signal;
        private int step;
        private long execution, lastStep = -1;
        private CompanionPhase phase;
        private string reason;

        public event Action<ReplyFact> Decided;
        public event Action<CompanionProgress> Progressed;
        public event Action<KnownChoice, int, string> AffinityChanged;

        public CompanionController(string attempt, CompanionProfile profile, AgentId companion, AgentId partner,
            AgentId horse, string saddle, ICompanionExecutionWorld world)
        {
            if (!InformationReadings.HasId(attempt) || !companion.IsValid || !partner.IsValid || companion.Equals(partner) ||
                !horse.IsValid || horse.Equals(companion) || horse.Equals(partner) ||
                !InformationReadings.HasId(saddle))
                throw new ArgumentException("Invalid companion profile binding.");
            if (profile == null)
                throw new ArgumentNullException(nameof(profile));
            this.attempt = attempt;
            definition = profile.Id;
            this.companion = companion;
            this.partner = partner;
            this.horse = horse;
            this.saddle = saddle;
            affinity = profile.InitialAffinity;
            this.world = world ?? throw new ArgumentNullException(nameof(world));
            risk = profile.Risk;
            jobs = profile.Jobs;
            policies = profile.Choices;
            reasons = profile.Reasons;
        }

        public AgentId Horse => horse;
        public string Saddle => saddle;
        public CompanionProgress? Progress => active is CompanionRequest request
            ? new CompanionProgress(request, phase, step, execution, lastStep, reason)
            : null;

        public int ReadAffinity(AgentId observer, AgentId toward)
        {
            if (!observer.Equals(companion) || !toward.Equals(partner))
                throw new ArgumentException("Companion relationship is not registered.");
            return affinity;
        }

        public bool TryPropose(in CompanionRequest request, long tick, out ReplyFact reply)
        {
            reply = default;
            if (!IsAddressed(request) || tick < 0)
                return false;
            var key = (request.RequestId, request.Revision);
            if (replies.TryGetValue(key, out var previous))
            {
                if (!SameRequest(previous.Request, request))
                    return false;
                reply = previous;
                return true;
            }

            if (tick < lastStep || request.ExpiresTick <= tick ||
                !jobs.TryGetValue(request.JobId, out var job) || request.ExpiresTick - tick > job.MaximumTicks ||
                (request.Revision == 0
                    ? request.PlanId != job.Plans[0].Id
                    : counteroffer is not CompanionRequest candidate || !SameRequest(candidate, request)) ||
                !world.TryRead(request, tick, out var reading) || !reading.Communicating)
                return false;

            var plan = job.FindPlan(request.PlanId);
            if (plan == null)
                return false;
            var canWork = world.CanWork(companion, tick);
            var constraint = canWork
                ? risk.Evaluate(reading, affinity, plan.Discretionary, plan.CastStep != null)
                : CompanionConstraint.Condition;
            var alternative = constraint != CompanionConstraint.None && constraint != CompanionConstraint.Goal &&
                request.Revision == 0 && canWork
                ? FindAlternative(job, request, tick) : null;
            var answer = constraint == CompanionConstraint.None ? Answer.Accepted :
                alternative.HasValue ? Answer.Counteroffer : Answer.Refused;
            reply = new ReplyFact(request, answer, Reason(constraint), alternative, tick);
            replies.Add(key, reply);
            if (answer == Answer.Accepted)
            {
                counteroffer = null;
                if (active.HasValue && phase != CompanionPhase.Completed && phase != CompanionPhase.Ended)
                    world.CancelUncommitted(active.Value, execution, tick);
                active = request;
                phase = CompanionPhase.Working;
                signal = default;
                step = 0;
                execution++;
                reason = null;
            }
            else if (request.Revision != 0 || alternative.HasValue)
                counteroffer = alternative;

            Decided?.Invoke(reply);
            return true;
        }

        private CompanionRequest? FindAlternative(CompanionJob job, in CompanionRequest request, long tick)
        {
            for (var index = 1; index < job.Plans.Count; index++)
            {
                var plan = job.Plans[index];
                if (!world.TryLocateAlternative(request, plan, tick, out var goal, out var rendezvous) ||
                    !InformationReadings.HasPoint(goal) || !InformationReadings.HasPoint(rendezvous))
                    continue;
                var candidate = new CompanionRequest(request.Sender, request.Recipient, request.RequestId,
                    request.JobId, plan.Id, request.TargetInstanceId, request.Revision + 1,
                    plan.Quantity ?? request.Quantity, goal, rendezvous, request.ExpiresTick);
                if (world.TryRead(candidate, tick, out var reading) && reading.Communicating &&
                    risk.Evaluate(reading, affinity, plan.Discretionary, plan.CastStep != null) == CompanionConstraint.None)
                    return candidate;
            }
            return null;
        }

        public bool RecordKnownChoice(in KnownChoice choice) => ApplyChoice(choice);

        // The caller stages evidence for one committed choice together so policy priority
        // is independent of the order in which the observers provided it.
        public bool RecordKnownChoices(IReadOnlyList<KnownChoice> candidates)
        {
            var best = -1;
            for (var index = 0; index < candidates.Count; index++)
            {
                var candidate = candidates[index];
                if (!EligibleChoice(candidate, out var policy))
                    continue;
                if (best < 0 || policy.Priority > policies[candidates[best].PolicyId].Priority ||
                    (policy.Priority == policies[candidates[best].PolicyId].Priority &&
                     StringComparer.Ordinal.Compare(candidate.PolicyId, candidates[best].PolicyId) < 0))
                    best = index;
            }
            return best >= 0 && ApplyChoice(candidates[best]);
        }

        private bool ApplyChoice(in KnownChoice choice)
        {
            if (!EligibleChoice(choice, out var policy))
                return false;
            choices.Add(ChoiceKey(choice, policy));
            evidence.Add(choice.EvidenceId);
            affinity = Math.Clamp(affinity + policy.Delta, 0, 100);
            AffinityChanged?.Invoke(choice, affinity, policy.ReasonId);
            return true;
        }

        private bool EligibleChoice(in KnownChoice choice, out CompanionChoicePolicy policy)
        {
            policy = null;
            return choice.Observer.Equals(companion) && choice.Decider.Equals(partner) && choice.Tick >= 0 &&
                InformationReadings.HasId(choice.IncidentId) && InformationReadings.HasId(choice.EvidenceId) &&
                choice.PolicyId != null && policies.TryGetValue(choice.PolicyId, out policy) &&
                !evidence.Contains(choice.EvidenceId) && !choices.Contains(ChoiceKey(choice, policy)) &&
                world.HasEvidence(choice);
        }

        private static string ChoiceKey(in KnownChoice choice, CompanionChoicePolicy policy) =>
            policy.IncidentGroup.Length + ":" + policy.IncidentGroup + choice.IncidentId;

        public void Step(AgentId agent, long tick)
        {
            if (!agent.Equals(companion) || tick < 0 || tick <= lastStep)
                return;
            lastStep = tick;
            if (counteroffer is CompanionRequest offered && offered.ExpiresTick <= tick)
                counteroffer = null;
            if (!world.CanWork(companion, tick))
            {
                if (active.HasValue && phase != CompanionPhase.Completed && phase != CompanionPhase.Ended)
                    Interrupt(active.Value, CompanionPhase.Ended, CompanionConstraint.Condition, tick);
                return;
            }
            if (active is not CompanionRequest request || phase == CompanionPhase.Completed || phase == CompanionPhase.Ended)
            {
                world.ResumeRoutine(companion, tick);
                return;
            }
            if (phase == CompanionPhase.Withdrawing)
            {
                if (world.TryWithdraw(request, execution, tick) == StepResult.Committed)
                    SetProgress(request, CompanionPhase.Ended, reason, tick);
                return;
            }
            var plan = jobs[request.JobId].FindPlan(request.PlanId);
            var stepId = plan.Steps[step];
            if (world.HasCommittedStep(request, stepId, execution, tick))
            {
                CommitStep(request, plan, tick);
                return;
            }
            if (tick >= request.ExpiresTick)
            {
                Interrupt(request, CompanionPhase.Withdrawing, CompanionConstraint.Expiry, tick);
                return;
            }

            if (!world.TryRead(request, tick, out var reading))
                return;
            var constraint = risk.Evaluate(reading, affinity, plan.Discretionary, plan.CastStep == stepId);
            if (constraint != CompanionConstraint.None)
            {
                var next = constraint == CompanionConstraint.Trust || constraint == CompanionConstraint.Unverified
                    ? CompanionPhase.Holding : CompanionPhase.Withdrawing;
                if (phase != next || reason != Reason(constraint))
                    Interrupt(request, next, constraint, tick);
                return;
            }

            if (phase == CompanionPhase.Holding)
                SetProgress(request, CompanionPhase.Working, null, tick);
            var result = world.TryAdvance(request, stepId, execution, tick, out var stepReason);
            if (result == StepResult.Interrupted)
            {
                world.CancelUncommitted(request, execution++, tick);
                SetProgress(request, CompanionPhase.Withdrawing, stepReason ?? Reason(CompanionConstraint.Condition), tick);
            }
            else if (result == StepResult.Committed)
                CommitStep(request, plan, tick);
        }

        private void CommitStep(in CompanionRequest request, CompanionPlan plan, long tick)
        {
            step++;
            execution++;
            SetProgress(request, step == plan.Steps.Count ? CompanionPhase.Completed : CompanionPhase.Working,
                null, tick);
        }

        private void Interrupt(in CompanionRequest request, CompanionPhase next, CompanionConstraint constraint, long tick)
        {
            world.CancelUncommitted(request, execution++, tick);
            SetProgress(request, next, Reason(constraint), tick);
        }

        private void SetProgress(in CompanionRequest request, CompanionPhase next, string nextReason, long tick)
        {
            phase = next;
            reason = nextReason;
            Progressed?.Invoke(new CompanionProgress(request, next, step, execution, tick, nextReason));
        }

        private string Reason(CompanionConstraint constraint) =>
            constraint == CompanionConstraint.None ? null : reasons[constraint];

        private bool IsAddressed(in CompanionRequest request) =>
            request.Sender.Equals(partner) && request.Recipient.Equals(companion) &&
            InformationReadings.HasId(request.RequestId) && InformationReadings.HasId(request.JobId) &&
            InformationReadings.HasId(request.PlanId) && request.Revision >= 0 && request.Quantity >= 0 &&
            InformationReadings.HasPoint(request.Goal) && InformationReadings.HasPoint(request.Rendezvous);

        private static bool SameRequest(in CompanionRequest left, in CompanionRequest right) =>
            left.Sender.Equals(right.Sender) && left.Recipient.Equals(right.Recipient) &&
            left.RequestId == right.RequestId && left.Revision == right.Revision && left.JobId == right.JobId &&
            left.PlanId == right.PlanId &&
            (left.TargetInstanceId ?? string.Empty) == (right.TargetInstanceId ?? string.Empty) &&
            left.Quantity == right.Quantity && left.ExpiresTick == right.ExpiresTick &&
            InformationReadings.SamePoint(left.Goal, right.Goal) &&
            InformationReadings.SamePoint(left.Rendezvous, right.Rendezvous);
    }
}
