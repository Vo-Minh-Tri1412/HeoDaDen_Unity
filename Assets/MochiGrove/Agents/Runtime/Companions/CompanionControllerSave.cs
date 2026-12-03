using System;
using System.Linq;
using MochiGrove.Agents.Runtime.Contracts.Companions;

namespace MochiGrove.Agents.Runtime.Companions
{
    public sealed partial class CompanionController
    {
        public CompanionSaveSection CaptureSection() => new()
        {
            version = CompanionSaveSection.CurrentVersion,
            attempt = attempt,
            definition = definition,
            observer = companion.Value,
            partner = partner.Value,
            horse = horse.Value,
            saddle = saddle,
            affinity = affinity,
            step = step,
            execution = execution,
            lastStep = lastStep,
            phase = phase,
            reason = reason,
            hasActive = active.HasValue,
            active = active is CompanionRequest request ? new CompanionRequestSave(request) : null,
            hasCounteroffer = counteroffer.HasValue,
            counteroffer = counteroffer is CompanionRequest offered ? new CompanionRequestSave(offered) : null,
            signal = signal,
            replies = replies.Values.OrderBy(reply => reply.Request.RequestId, StringComparer.Ordinal)
                .ThenBy(reply => reply.Request.Revision).Select(reply => new CompanionReplySave(reply)).ToArray(),
            choices = choices.OrderBy(key => key, StringComparer.Ordinal).ToArray(),
            evidence = evidence.OrderBy(key => key, StringComparer.Ordinal).ToArray(),
            traces = traces.OrderBy(key => key, StringComparer.Ordinal).ToArray()
        };

        public void RestoreSection(CompanionSaveSection section, long checkpointTick)
        {
            if (section == null || section.version != CompanionSaveSection.CurrentVersion || section.attempt != attempt ||
                section.definition != definition || section.observer != companion.Value || section.partner != partner.Value ||
                section.horse != horse.Value || section.saddle != saddle || section.affinity < 0 || section.affinity > 100 ||
                section.lastStep < -1 || section.lastStep > checkpointTick || section.step < 0 || section.execution < 0 ||
                section.execution == long.MaxValue || !Enum.IsDefined(typeof(CompanionPhase), section.phase) ||
                section.replies == null || section.choices == null || section.evidence == null || section.traces == null ||
                (section.hasActive && section.active == null) || (section.hasCounteroffer && section.counteroffer == null) ||
                Array.Exists(section.replies, entry => entry == null))
                throw new ArgumentException("Invalid companion checkpoint.", nameof(section));

            var restored = section.replies.Select(entry => entry.Read())
                .ToDictionary(entry => (entry.Request.RequestId, entry.Request.Revision));
            foreach (var reply in restored.Values)
            {
                if (!IsAddressed(reply.Request) || reply.Tick < 0 || reply.Tick > checkpointTick ||
                    reply.Tick >= reply.Request.ExpiresTick || !Enum.IsDefined(typeof(Answer), reply.Answer) ||
                    (reply.Answer == Answer.Counteroffer) != reply.Alternative.HasValue ||
                    (reply.Alternative is CompanionRequest offer && (!IsAddressed(offer) ||
                     offer.RequestId != reply.Request.RequestId || offer.Revision != reply.Request.Revision + 1)))
                    throw new ArgumentException("Invalid companion reply in checkpoint.", nameof(section));
            }

            var restoredActive = section.hasActive ? section.active.Read() : (CompanionRequest?)null;
            var restoredOffer = section.hasCounteroffer ? section.counteroffer.Read() : (CompanionRequest?)null;
            var restoredPhase = section.phase;
            var restoredReason = string.IsNullOrEmpty(section.reason) ? null : section.reason;
            if (restoredActive is CompanionRequest activeRequest)
            {
                if (!restored.TryGetValue((activeRequest.RequestId, activeRequest.Revision), out var accepted) ||
                    accepted.Answer != Answer.Accepted || !SameRequest(accepted.Request, activeRequest) || section.execution == 0)
                    throw new ArgumentException("Unconfirmed companion work in checkpoint.", nameof(section));

                var plan = jobs.TryGetValue(activeRequest.JobId, out var job) ? job.FindPlan(activeRequest.PlanId) : null;
                if (plan == null)
                {
                    restoredPhase = CompanionPhase.Withdrawing;
                    restoredReason = Reason(CompanionConstraint.Unverified);
                }
                else if (section.step > plan.Steps.Count ||
                    (section.phase == CompanionPhase.Completed) != (section.step == plan.Steps.Count))
                    throw new ArgumentException("Invalid companion step in checkpoint.", nameof(section));
            }
            else if (section.step != 0 || section.execution != 0)
                throw new ArgumentException("Missing companion work in checkpoint.", nameof(section));

            if (restoredOffer is CompanionRequest offered &&
                (!restored.TryGetValue((offered.RequestId, offered.Revision - 1), out var prior) ||
                 prior.Alternative is not CompanionRequest alternative || !SameRequest(alternative, offered)))
                throw new ArgumentException("Unconfirmed counteroffer in checkpoint.", nameof(section));

            var restoredChoices = ValidateKeys(section.choices);
            var restoredEvidence = ValidateKeys(section.evidence);
            var restoredTraces = ValidateKeys(section.traces);
            affinity = section.affinity;
            lastStep = section.lastStep;
            step = section.step;
            execution = section.execution;
            phase = restoredPhase;
            reason = restoredReason;
            active = restoredActive;
            counteroffer = restoredOffer;
            signal = section.signal.IsValid && restoredActive.HasValue ? section.signal : default;
            replies.Clear();
            foreach (var entry in restored)
                replies.Add(entry.Key, entry.Value);
            choices.Clear();
            choices.UnionWith(restoredChoices);
            evidence.Clear();
            evidence.UnionWith(restoredEvidence);
            traces.Clear();
            traces.UnionWith(restoredTraces);
        }

        private static System.Collections.Generic.HashSet<string> ValidateKeys(string[] keys)
        {
            var set = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            foreach (var key in keys)
            {
                if (!InformationReadings.HasId(key) || !set.Add(key))
                    throw new ArgumentException("Invalid companion checkpoint key.");
            }
            return set;
        }
    }
}
