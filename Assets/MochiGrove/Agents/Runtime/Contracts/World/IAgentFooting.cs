using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>Navigation owns the footing probe consumed by motors, MountTravel, and PhysicalActions.</summary>
    public interface IAgentFooting
    {
        StepSupport Probe(in SubjectRef actor, in AgentWorldPoint from, in AgentWorldPoint to,
            string gaitId, float supportedKg, long tick, out AgentWorldPoint supportedTo,
            out long worldRevision);
    }
}
