using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.Encounters
{
    public readonly struct EncounterOrder
    {
        public readonly EncounterEffectKind Kind;
        public readonly SubjectRef Actor;
        public readonly SubjectRef? Recipient;
        public readonly string MoveOrRouteId, ContactCandidateId;
        public readonly long ContactTick;

        internal EncounterOrder(EncounterEffectKind kind, SubjectRef actor, SubjectRef? recipient,
            string moveOrRouteId, string contactCandidateId = null, long contactTick = 0) =>
            (Kind, Actor, Recipient, MoveOrRouteId, ContactCandidateId, ContactTick) =
            (kind, actor, recipient, moveOrRouteId, contactCandidateId, contactTick);
    }
}
