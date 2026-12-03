using MochiGrove.Agents.Runtime;

namespace MochiGrove.Audio.Runtime.Contracts
{
    /// <summary>Presentation reads this only after information accepted the corresponding trace.</summary>
    public readonly struct SoundEmission
    {
        public readonly AgentTrace Trace;
        public readonly string CueStackId;
        public readonly bool Sustained;

        public SoundEmission(in AgentTrace trace, string cueStackId, bool sustained) =>
            (Trace, CueStackId, Sustained) = (trace, cueStackId, sustained);
    }
}
