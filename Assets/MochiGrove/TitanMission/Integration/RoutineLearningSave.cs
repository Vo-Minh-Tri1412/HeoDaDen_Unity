using System;
using MochiGrove.Agents.Runtime;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal sealed class RoutineLearningSave
    {
        public string learner, subject, routine, block, source;
        public long tick;

        internal RoutineLearningSave(in LearnedRoutine value) =>
            (learner, subject, routine, block, source, tick) = (value.Learner.Value, value.Subject.Value,
                value.RoutineId, value.BlockId, value.Source.Value, value.LearnedTick);

        internal LearnedRoutine Read() => new(new AgentId(learner), new AgentId(subject), routine,
            block, new AgentId(source), tick);
    }
}
