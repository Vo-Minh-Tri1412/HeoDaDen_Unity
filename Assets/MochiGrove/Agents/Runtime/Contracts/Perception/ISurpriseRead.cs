using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>Perception supplies the defender sight window with Appraisal posture for PhysicalActions admission.</summary>
    public interface ISurpriseRead
    {
        bool TryReadDefenderWindow(in SubjectRef defender, in SubjectRef initiator, long tick,
            out SightReading sight, out AgentAttitude attitude);
    }
}
