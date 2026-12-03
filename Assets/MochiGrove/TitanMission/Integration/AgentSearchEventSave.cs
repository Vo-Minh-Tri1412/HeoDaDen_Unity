using System;
using MochiGrove.Agents.Runtime;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal struct AgentSearchEventSave
    {
        public long tick;
        public string order;
        public bool deploy;

        internal AgentSearchEventSave((long Tick, string Id, bool Deploy) value)
        {
            tick = value.Tick;
            order = value.Id;
            deploy = value.Deploy;
        }

        internal (long Tick, string Id, bool Deploy) ToEvent() => (tick, order, deploy);
    }
}
