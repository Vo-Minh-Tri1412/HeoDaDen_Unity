using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    public readonly struct AgentWorldPoint
    {
        public string RegionId { get; }
        public Vector3 Position { get; }

        public AgentWorldPoint(string regionId, Vector3 position)
        {
            RegionId = regionId;
            Position = position;
        }
    }
}
