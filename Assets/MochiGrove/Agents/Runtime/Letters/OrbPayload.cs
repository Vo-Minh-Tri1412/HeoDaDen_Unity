using System;
using System.Collections.Generic;
using System.Linq;

namespace MochiGrove.Agents.Runtime.Letters
{
    public sealed class OrbPayload
    {
        public OrbMessageRef Message { get; }
        public long CreatedTick { get; }
        public long ExpiresTick { get; }
        public IReadOnlyList<LetterMapClaim> Claims { get; }
        public IReadOnlyList<AgentEvidence> TacticalEvidence { get; }

        public OrbPayload(OrbMessageRef message, long createdTick, long expiresTick,
            IEnumerable<LetterMapClaim> claims = null, IEnumerable<AgentEvidence> tacticalEvidence = null)
        {
            if (!InformationReadings.HasId(message.AttemptId) || !InformationReadings.HasId(message.MessageId) ||
                !InformationReadings.HasId(message.Sender.InstanceId) || !InformationReadings.HasId(message.Recipient.InstanceId) ||
                message.Sender.Equals(message.Recipient) || message.Sender.Generation < 0 ||
                message.Recipient.Generation < 0 || message.Revision <= 0 || createdTick < 0 ||
                expiresTick <= createdTick || !Enum.IsDefined(typeof(OrbPurpose), message.Purpose))
                throw new ArgumentException("Invalid orb payload.");
            var frozenClaims = claims?.ToArray() ?? Array.Empty<LetterMapClaim>();
            var frozenEvidence = tacticalEvidence?.ToArray() ?? Array.Empty<AgentEvidence>();
            if (frozenClaims.Any(claim => claim == null || claim.ObservedTick > createdTick) ||
                frozenClaims.Select(claim => claim.ClaimId).Distinct(StringComparer.Ordinal).Count() != frozenClaims.Length ||
                frozenEvidence.Any(evidence => !InformationReadings.IsObservation(evidence) ||
                    evidence.ObservedTick > createdTick || evidence.ExpiresTick <= createdTick) ||
                frozenEvidence.Select(evidence => evidence.ObservationId).Distinct(StringComparer.Ordinal).Count() != frozenEvidence.Length ||
                (message.Purpose == OrbPurpose.Tactical && (frozenClaims.Length != 0 || frozenEvidence.Length == 0)) ||
                (message.Purpose == OrbPurpose.Reply && frozenEvidence.Length != 0))
                throw new ArgumentException("Invalid orb payload entries.");

            Message = message;
            CreatedTick = createdTick;
            ExpiresTick = expiresTick;
            Claims = Array.AsReadOnly(frozenClaims);
            TacticalEvidence = Array.AsReadOnly(frozenEvidence);
        }
    }
}
