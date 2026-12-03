using MochiGrove.Agents.Runtime;
using MochiGrove.Audio.Runtime.Contracts;

namespace MochiGrove.Audio.Tests.EditMode
{
    internal sealed class AcousticTestPath : IAcousticPath
    {
        public bool Ready = true;
        public float Gain = 1;

        public bool TryReadTransmission(in AgentWorldPoint source, in AgentWorldPoint ear, long tick,
            out float transmission01)
        {
            transmission01 = Gain;
            return Ready;
        }
    }
}
