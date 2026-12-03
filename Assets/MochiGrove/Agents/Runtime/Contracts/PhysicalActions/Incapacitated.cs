using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>PhysicalActions commits a newly incapacitated living target for MissionFlow, recovery, and presentation.</summary>
    public readonly struct Incapacitated
    {
        public readonly ActionEffectKey Cause;
        public readonly SubjectRef Target;
        public readonly long Tick, WakeTick;
        public Incapacitated(ActionEffectKey cause, SubjectRef target, long tick, long wakeTick) =>
            (Cause, Target, Tick, WakeTick) = (cause, target, tick, wakeTick);
    }
}
