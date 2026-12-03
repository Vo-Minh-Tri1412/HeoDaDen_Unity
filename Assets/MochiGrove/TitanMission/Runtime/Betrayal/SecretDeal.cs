using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Claims;

namespace MochiGrove.TitanMission.Runtime.Betrayal
{
    public sealed class SecretDeal
    {
        private readonly SecretDealDefinition definition;
        private readonly AgentId offerer, beneficiary;
        private readonly ISecretDealWorld world;
        private readonly string transaction;
        private SecretDealSaveSection state;

        public SecretDeal(string attemptId, SecretDealDefinition definition, AgentId offerer, AgentId beneficiary,
            ISecretDealWorld world)
        {
            if (!HasId(attemptId) || definition == null || !definition.IsValid || !offerer.IsValid ||
                !beneficiary.IsValid || offerer.Equals(beneficiary))
                throw new ArgumentException("Invalid secret deal binding.");
            this.definition = definition;
            this.offerer = offerer;
            this.beneficiary = beneficiary;
            this.world = world ?? throw new ArgumentNullException(nameof(world));
            transaction = FormattableString.Invariant(
                $"deal:{attemptId.Length}:{attemptId}{definition.Id.Length}:{definition.Id}{offerer.Value.Length}:{offerer}{beneficiary}");
        }

        public SecretDealPhase ReadPhase(long tick)
        {
            if (state == null)
                return BeforeDeadline(definition.AcceptByTick, tick) ? SecretDealPhase.Available : SecretDealPhase.Expired;
            if (state.paidAt >= 0)
                return SecretDealPhase.Paid;
            if (state.deliveredAt >= 0)
                return SecretDealPhase.HandedOver;
            return WithinDeliveryWindow(state.acceptedAt, tick) ? SecretDealPhase.Accepted : SecretDealPhase.Expired;
        }

        public bool WasAcceptedAt(long tick) => state != null && state.acceptedAt <= tick;

        public bool TryAccept(string encounterFactId, long tick)
        {
            if (state != null)
                return state.acceptedEncounter == encounterFactId && state.acceptedAt == tick;
            if (tick < 0 || !HasId(encounterFactId) || !BeforeDeadline(definition.AcceptByTick, tick) ||
                !world.IsEncounter(beneficiary, offerer, encounterFactId, tick) || !Meets(definition.AcceptConditions, tick))
                return false;

            state = new SecretDealSaveSection
            {
                transaction = transaction, acceptedEncounter = encounterFactId, acceptedAt = tick,
                agreedReward = definition.Reward
            };
            return true;
        }

        public bool TryHandover(string encounterFactId, IReadOnlyList<ReceivedClaimEvidence> proofs, long tick)
        {
            if (state == null || !HasId(encounterFactId) || proofs == null)
                return false;
            if (state.deliveredAt >= 0)
                return state.deliveryEncounter == encounterFactId && tick == state.deliveredAt &&
                    SameProofs(proofs, state.evidenceIds);

            if (!WithinDeliveryWindow(state.acceptedAt, tick) || !world.IsEncounter(beneficiary, offerer, encounterFactId, tick) ||
                (!Meets(definition.HandoverConditions, tick) &&
                 (definition.AlternateHandoverConditions.Count == 0 || !Meets(definition.AlternateHandoverConditions, tick))))
                return false;

            var criteria = definition.RequiredEvidence;
            if (proofs.Count != criteria.Count)
                return false;
            var required = new Dictionary<string, EvidenceCriterion>(StringComparer.Ordinal);
            foreach (var criterion in criteria)
                required.Add(criterion.TypeId, criterion);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var proof in proofs)
            {
                var observation = proof.Observation;
                if (!proof.Recipient.Equals(beneficiary) || proof.ScopeId != definition.Id || proof.ReceivedTick > tick ||
                    !required.Remove(observation.EvidenceTypeId, out var criterion) || !criterion.Matches(observation) ||
                    !ids.Add(observation.ObservationId) ||
                    !world.QualifiesProof(definition.Id, beneficiary, proof))
                    return false;
            }

            if (!world.TryCommitHandover(transaction, beneficiary, offerer, encounterFactId, proofs, tick))
                return false;

            state.evidenceIds = new string[ids.Count];
            ids.CopyTo(state.evidenceIds);
            Array.Sort(state.evidenceIds, StringComparer.Ordinal);
            state.deliveryEncounter = encounterFactId;
            state.deliveredAt = tick;
            return true;
        }

        public bool TryPay(long tick)
        {
            if (state == null || state.deliveredAt < 0 || tick < state.deliveredAt)
                return false;
            if (state.paidAt >= 0)
                return tick >= state.paidAt;
            if (!world.TryCommitReward(transaction, beneficiary, state.agreedReward, tick))
                return false;

            state.paidAt = tick;
            return true;
        }

        public SecretDealSaveSection CaptureSection() => state?.Copy();

        public void RestoreSection(SecretDealSaveSection section, long checkpointTick)
        {
            if (section != null && !Valid(section, checkpointTick))
                throw new ArgumentException("Invalid secret deal checkpoint.", nameof(section));
            state = section?.Copy();
        }

        private bool Valid(SecretDealSaveSection value, long tick)
        {
            if (value.version != SecretDealSaveSection.CurrentVersion || value.transaction != transaction ||
                !value.agreedReward.IsValid || !HasId(value.acceptedEncounter) || value.acceptedAt < 0 ||
                value.acceptedAt > tick || !BeforeDeadline(definition.AcceptByTick, value.acceptedAt))
                return false;
            if (value.deliveredAt == -1)
                return value.paidAt == -1 && !HasId(value.deliveryEncounter) &&
                    (value.evidenceIds == null || value.evidenceIds.Length == 0);
            if (value.deliveredAt > tick || !WithinDeliveryWindow(value.acceptedAt, value.deliveredAt) ||
                !HasId(value.deliveryEncounter) || value.evidenceIds == null ||
                value.evidenceIds.Length != definition.RequiredEvidence.Count ||
                (value.paidAt != -1 && (value.paidAt < value.deliveredAt || value.paidAt > tick)))
                return false;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in value.evidenceIds)
            {
                if (!HasId(id) || !ids.Add(id))
                    return false;
            }
            return true;
        }

        private bool Meets(IReadOnlyList<string> conditions, long tick)
        {
            foreach (var condition in conditions)
            {
                if (!world.MeetsCondition(beneficiary, condition, tick))
                    return false;
            }
            return true;
        }

        private bool SameProofs(IReadOnlyList<ReceivedClaimEvidence> proofs, string[] ids)
        {
            var remaining = new HashSet<string>(ids, StringComparer.Ordinal);
            foreach (var proof in proofs)
            {
                if (!proof.Recipient.Equals(beneficiary) || proof.ScopeId != definition.Id ||
                    !remaining.Remove(proof.Observation.ObservationId))
                    return false;
            }
            return remaining.Count == 0;
        }

        private bool WithinDeliveryWindow(long accepted, long tick) =>
            tick >= accepted && BeforeDeadline(definition.DeliverWithinTicks, tick - accepted);

        private static bool BeforeDeadline(long deadline, long tick) => deadline < 0 || tick <= deadline;
        private static bool HasId(string value) => !string.IsNullOrWhiteSpace(value);
    }
}
