using MochiGrove.Agents.Runtime;

namespace MochiGrove.Audio.Runtime.Contracts
{
    /// <summary>World returns false when the geometry for this segment and tick is unavailable.</summary>
    public interface IAcousticPath
    {
        bool TryReadTransmission(in AgentWorldPoint source, in AgentWorldPoint ear, long tick,
            out float transmission01);
    }
}
