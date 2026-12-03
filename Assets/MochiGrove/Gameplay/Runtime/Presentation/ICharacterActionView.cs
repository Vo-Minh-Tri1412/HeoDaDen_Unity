using MochiGrove.Gameplay.Runtime.Actions;

namespace MochiGrove.Gameplay.Runtime.Presentation
{
    public interface ICharacterActionView
    {
        void ReadMelee(string actionId, long number, ActionTiming timing, int elapsed, long tick);
        void ReadCast(long number, long tick);
        void CommitCast(long number, long tick, int motionTicks, int recoveryTicks);
        void CommitMeleeContact(long tick);
        void End(long tick);
        bool TrySample(long tick, out ActionKind kind, out double clipSeconds);
    }
}
