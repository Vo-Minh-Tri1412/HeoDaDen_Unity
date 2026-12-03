using UnityEngine;

namespace MochiGrove.Agents.Runtime.TitanBehaviour
{
    public struct TitanMemory
    {
        public string ObservationId;
        public TitanMemoryKind Kind;
        public AgentWorldPoint Region;
        public float Radius, Confidence;
        public long Observed, Expires;
        public int CheckedLocations;

        public readonly float ConfidenceAt(long tick) => Expires == long.MaxValue ? Confidence :
            tick >= Expires || tick < Observed ? 0 : Confidence * (float)((double)(Expires - tick) / (Expires - Observed));

        public readonly AgentWorldPoint SearchPoint(Vector2 offset) => new(Region.RegionId,
            Region.Position + new Vector3(offset.x, 0, offset.y) * Radius);
    }
}
