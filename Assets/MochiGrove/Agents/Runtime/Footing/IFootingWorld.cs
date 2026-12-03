using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.Footing
{
    public interface IFootingWorld
    {
        bool TryReadLimits(in SubjectRef actor, string gaitId, out FootingLimits limits);

        // Sample each required contact across the whole segment, including turning and seams.
        // LoadFraction is the total load allocation in that tile at that sample, including co-located legs.
        // Clearance covers the rotated full body and carried objects. Return Unknown for any incomplete sweep.
        StepSupport Sweep(in SubjectRef actor, in AgentWorldPoint from, in AgentWorldPoint to, string gaitId,
            long tick, List<FootingSample> support, out AgentWorldPoint supportedTo, out float clearance,
            out long worldRevision);
    }
}
