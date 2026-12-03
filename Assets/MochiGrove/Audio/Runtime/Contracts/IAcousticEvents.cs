using System;
using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Contracts.Movement;

namespace MochiGrove.Audio.Runtime.Contracts
{
    /// <summary>Receives owner facts after commit, in simulation tick and owner order.</summary>
    public interface IAcousticEvents
    {
        AcousticCommit CommitFootfall(in GroundContact contact, in LocomotionRead locomotion,
            in AcousticLoadRead load, AgentId source);
        AcousticCommit CommitImpact(in AcousticImpact impact);
        AcousticCommit CommitSource(in AcousticSourceRead source);
        AcousticCommit CommitAmbience(in AcousticAmbienceRead ambience);
        AcousticCommit StopSource(string occurrenceId, long tick);
        event Action<SoundEmission> Emitted;
        event Action<SoundEnded> Ended;
    }
}
