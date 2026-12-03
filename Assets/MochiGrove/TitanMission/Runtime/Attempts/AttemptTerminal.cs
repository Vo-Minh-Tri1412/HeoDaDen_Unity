using MochiGrove.Agents.Runtime;

namespace MochiGrove.TitanMission.Runtime.Attempts
{
    public readonly struct AttemptTerminal
    {
        public readonly string AttemptId;
        public readonly long Generation;
        public readonly EggLost LastLoss;

        public AttemptTerminal(string attemptId, long generation, in EggLost lastLoss) =>
            (AttemptId, Generation, LastLoss) = (attemptId, generation, lastLoss);
    }
}
