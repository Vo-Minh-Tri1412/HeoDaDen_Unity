using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime
{
    public readonly struct CoverSlotSnapshot
    {
        public const int CurrentVersion = 1;
        public readonly int Version;
        public readonly string SlotId;
        public readonly SubjectRef? Occupant;
        public readonly ActionEffectKey? PendingKey;
        public readonly SubjectRef? PendingSubject;
        public readonly bool Exiting;
        public readonly long ExpiresTick;

        public CoverSlotSnapshot(int version, string slotId, SubjectRef? occupant, ActionEffectKey? pendingKey,
            SubjectRef? pendingSubject, bool exiting, long expiresTick)
        {
            (Version, SlotId, Occupant, PendingKey, PendingSubject, Exiting, ExpiresTick) =
                (version, slotId, occupant, pendingKey, pendingSubject, exiting, expiresTick);
        }
    }
}
