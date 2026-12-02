using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    public readonly struct CommandNode
    {
        public string NodeId { get; }
        public AgentId Receiver { get; }
        public string SiteId { get; }
        public IReadOnlyList<string> UnitIds { get; }

        public CommandNode(string nodeId, AgentId receiver, string siteId, IReadOnlyList<string> unitIds)
        {
            NodeId = nodeId;
            Receiver = receiver;
            SiteId = siteId;
            UnitIds = unitIds;
        }
    }
}
