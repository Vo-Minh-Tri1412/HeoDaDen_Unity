using System;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    public readonly struct SearchSite
    {
        public string SiteId { get; }
        public string SectorId { get; }
        public AgentWorldPoint Position { get; }
        public Vector3 LookDirection { get; }

        public SearchSite(string siteId, string sectorId, in AgentWorldPoint position, Vector3 lookDirection)
        {
            if (!AppraisalReadings.IsId(siteId) || !AppraisalReadings.IsId(sectorId) ||
                !AppraisalReadings.IsWorldPoint(position) || !float.IsFinite(lookDirection.x) ||
                !float.IsFinite(lookDirection.y) || !float.IsFinite(lookDirection.z) || lookDirection.sqrMagnitude == 0)
                throw new ArgumentException("Invalid search site.");
            (SiteId, SectorId, Position, LookDirection) = (siteId, sectorId, position, lookDirection);
        }
    }
}
