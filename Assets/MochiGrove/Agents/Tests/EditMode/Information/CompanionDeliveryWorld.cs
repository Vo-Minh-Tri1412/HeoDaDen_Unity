using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Companions;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.Information
{
    internal sealed class CompanionDeliveryWorld : ICompanionReportEndpoints, ITraceRegionMap
    {
        public AgentId Scout, Recipient;
        public Vector3 Separation;
        public bool Meeting, CrossRegion, ProjectionReady = true;
        public bool CanExchangeLocally(AgentId sender, AgentId recipient, long tick) => Meeting;

        public bool TryReadPosition(AgentId actor, long tick, out AgentWorldPoint position)
        {
            var scout = actor.Equals(Scout);
            position = new AgentWorldPoint(scout || !CrossRegion ? "bridge" : "shore",
                scout ? Vector3.zero : Separation);
            return scout || actor.Equals(Recipient);
        }

        public bool TryProject(in AgentWorldPoint point, string targetRegionId, out AgentWorldPoint projected)
        {
            projected = new AgentWorldPoint(targetRegionId, point.Position);
            return ProjectionReady;
        }
    }
}
