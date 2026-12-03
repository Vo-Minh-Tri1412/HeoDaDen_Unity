using System;
using System.Linq;
using MochiGrove.Agents.Runtime;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal sealed class AgentRoutineSave
    {
        public RoutineProgressSave[] progress;
        public RoutineCheckInSave[] checkIns;
        public RoutineLearningSave[] learned;

        internal AgentRoutineSave(RoutineSnapshot snapshot)
        {
            progress = snapshot.Progress.Select(item => new RoutineProgressSave(item)).ToArray();
            checkIns = snapshot.CheckIns.Select(item => new RoutineCheckInSave(item)).ToArray();
            learned = snapshot.Knowledge.Select(item => new RoutineLearningSave(item)).ToArray();
        }

        internal RoutineSnapshot ToSnapshot() => new(RoutineSnapshot.CurrentVersion,
            progress.Select(item => item.ToProgress()), checkIns.Select(item => item.ToRecord()),
            learned?.Select(item => item.Read()) ?? Array.Empty<LearnedRoutine>());
    }
}
