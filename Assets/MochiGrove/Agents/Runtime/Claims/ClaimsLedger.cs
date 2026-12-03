using System;
using System.Collections.Generic;
using System.Linq;

namespace MochiGrove.Agents.Runtime.Claims
{
    public sealed class ClaimsLedger
    {
        private readonly string attempt;
        private readonly Func<AgentId, AgentId, TrustPolicy> readTrustPolicy;
        private Dictionary<string, ClaimSave> claims = new(StringComparer.Ordinal);

        public event Action<ClaimExposure> Exposed;

        // The trust policy is read as (listener, speaker).
        public ClaimsLedger(string attempt, Func<AgentId, AgentId, TrustPolicy> readTrustPolicy)
        {
            if (string.IsNullOrWhiteSpace(attempt))
                throw new ArgumentException("Expected an attempt ID.", nameof(attempt));
            this.attempt = attempt;
            this.readTrustPolicy = readTrustPolicy ?? throw new ArgumentNullException(nameof(readTrustPolicy));
        }

        // A committed statement denying an authored kind of fact in a particular scope and interval.
        public bool TryRecord(string id, AgentId speaker, AgentId listener, AgentId subject, ClaimDefinition definition,
            string scopeId, long fromTick, long throughTick, long spokenAt)
        {
            if (definition == null || !definition.IsValid)
                return false;
            var claim = new ClaimSave
            {
                id = id, definition = definition.Id, speaker = speaker, listener = listener, subject = subject, scope = scopeId,
                fromTick = fromTick, throughTick = throughTick, spokenAt = spokenAt,
                contradiction = definition.Contradiction, trustLoss = definition.TrustLoss
            };
            if (!Valid(claim, spokenAt))
                return false;
            if (claims.TryGetValue(id, out var prior))
                return prior.speaker.Equals(speaker) && prior.listener.Equals(listener) && prior.subject.Equals(subject) &&
                    prior.definition == definition.Id && prior.scope == scopeId && prior.fromTick == fromTick &&
                    prior.throughTick == throughTick && prior.spokenAt == spokenAt &&
                    prior.contradiction.Equals(claim.contradiction) && prior.trustLoss == claim.trustLoss;

            claims.Add(id, claim);
            return true;
        }

        public int Receive(in ReceivedClaimEvidence evidence, long tick)
        {
            if (!evidence.IsValid || evidence.ReceivedTick > tick)
                return 0;

            List<ClaimExposure> exposures = null;
            foreach (var claim in claims.Values)
            {
                if (claim.exposedAt >= 0 || !claim.listener.Equals(evidence.Recipient) || claim.scope != evidence.ScopeId ||
                    !claim.subject.Equals(evidence.Subject) ||
                    tick < claim.spokenAt || evidence.OccurredTick < claim.fromTick || evidence.OccurredTick > claim.throughTick ||
                    !claim.contradiction.Matches(evidence.Observation))
                    continue;

                claim.exposedBy = evidence.ReceiptId;
                claim.exposedAt = tick;
                (exposures ??= new List<ClaimExposure>()).Add(new ClaimExposure(claim));
            }

            if (exposures == null)
                return 0;
            exposures.Sort((left, right) => StringComparer.Ordinal.Compare(left.ClaimId, right.ClaimId));
            foreach (var exposure in exposures)
                Exposed?.Invoke(exposure);
            return exposures.Count;
        }

        public bool TryReadExposure(string claimId, out ClaimExposure exposure)
        {
            exposure = default;
            if (claimId == null || !claims.TryGetValue(claimId, out var claim) || claim.exposedAt < 0)
                return false;
            exposure = new ClaimExposure(claim);
            return true;
        }

        public int ReadTrust(AgentId listener, AgentId speaker, out TrustBehaviour behaviour)
        {
            var policy = readTrustPolicy(listener, speaker);
            if (policy == null || !policy.IsValid)
                throw new InvalidOperationException("Missing or invalid trust policy.");

            int trust = policy.Initial;
            foreach (var claim in claims.Values)
            {
                if (claim.exposedAt >= 0 && claim.listener.Equals(listener) && claim.speaker.Equals(speaker))
                    trust = Math.Max(0, trust - claim.trustLoss);
            }
            behaviour = trust <= policy.LowAtOrBelow ? policy.LowTrustBehaviour : TrustBehaviour.None;
            return trust;
        }

        public ClaimsSaveSection CaptureSection() => new()
        {
            attempt = attempt,
            claims = claims.Values.OrderBy(value => value.id, StringComparer.Ordinal).Select(value => value.Copy()).ToArray()
        };

        public void RestoreSection(ClaimsSaveSection section, long checkpointTick)
        {
            var restored = new Dictionary<string, ClaimSave>(StringComparer.Ordinal);
            if (section != null)
            {
                if (section.version != ClaimsSaveSection.CurrentVersion || section.attempt != attempt ||
                    section.claims == null || checkpointTick < 0)
                    throw new ArgumentException("Invalid claims checkpoint.", nameof(section));
                foreach (var claim in section.claims)
                {
                    if (claim == null || !Valid(claim, checkpointTick) || !restored.TryAdd(claim.id, claim.Copy()))
                        throw new ArgumentException("Invalid claim in checkpoint.", nameof(section));
                }
            }
            claims = restored;
        }

        private static bool Valid(ClaimSave claim, long checkpointTick) =>
            HasId(claim.id) && HasId(claim.definition) && HasId(claim.scope) && claim.speaker.IsValid &&
            claim.listener.IsValid && claim.subject.IsValid && !claim.speaker.Equals(claim.listener) &&
            claim.contradiction.IsValid && claim.trustLoss > 0 && claim.trustLoss <= 100 &&
            claim.fromTick >= 0 && claim.fromTick <= claim.throughTick &&
            claim.throughTick <= claim.spokenAt && claim.spokenAt <= checkpointTick &&
            (claim.exposedAt == -1 ? !HasId(claim.exposedBy)
                : claim.exposedAt >= claim.spokenAt && claim.exposedAt <= checkpointTick && HasId(claim.exposedBy));

        private static bool HasId(string value) => !string.IsNullOrWhiteSpace(value);
    }
}
