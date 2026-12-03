using MochiGrove.Agents.Runtime;
using MochiGrove.Audio.Runtime.Contracts;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    internal sealed class SandboxAcousticPath : IAcousticPath
    {
        private readonly MissionField field;
        private readonly LayerMask blockers;

        internal SandboxAcousticPath(MissionField field, LayerMask blockers) =>
            (this.field, this.blockers) = (field, blockers);

        public bool TryReadTransmission(in AgentWorldPoint source, in AgentWorldPoint listener, long tick, out float gain)
        {
            Vector3 origin = source.Position + Vector3.up * .35f;
            gain = field.IsUnoccluded(listener.Position, origin, blockers) ? 1 : .4f;
            return source.RegionId == listener.RegionId;
        }
    }
}
