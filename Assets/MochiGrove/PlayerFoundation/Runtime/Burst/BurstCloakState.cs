using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.PlayerFoundation.Runtime.Burst
{
    public readonly struct BurstCloakState
    {
        public readonly SubjectRef Subject;
        public readonly long StartTick, EndTick;

        public BurstCloakState(in SubjectRef subject, long startTick, long endTick) =>
            (Subject, StartTick, EndTick) = (subject, startTick, endTick);

        public bool ActiveAt(long tick) => tick >= StartTick && tick < EndTick;
    }
}
