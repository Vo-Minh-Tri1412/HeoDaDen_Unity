using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Footing;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Tests.EditMode.Footing
{
    internal sealed class FootingTestWorld : IFootingWorld
    {
        internal float Depth = 1, Slope = 30, Capacity = 100, Clearance = 2;
        internal StepSupport Status = StepSupport.Ready;
        internal long Revision = 3;

        public bool TryReadLimits(in SubjectRef actor, string gaitId, out FootingLimits limits)
        {
            limits = new FootingLimits(1, 30, 2, 2);
            return true;
        }

        public StepSupport Sweep(in SubjectRef actor, in AgentWorldPoint from, in AgentWorldPoint to, string gaitId,
            long tick, List<FootingSample> support, out AgentWorldPoint supportedTo, out float clearance,
            out long worldRevision)
        {
            supportedTo = to;
            clearance = Clearance;
            worldRevision = Revision;
            support.Add(new FootingSample(Depth, Slope, .25f, Capacity));
            return Status;
        }
    }
}
