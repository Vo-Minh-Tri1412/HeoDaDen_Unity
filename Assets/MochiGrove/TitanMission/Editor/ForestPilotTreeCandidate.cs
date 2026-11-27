using UnityEngine;

namespace MochiGrove.TitanMission.Editor
{
    internal readonly struct ForestPilotTreeCandidate
    {
        internal readonly string Id, Zone;
        internal readonly Vector2 Point;
        internal readonly float Crown;

        internal ForestPilotTreeCandidate(string id, string zone, Vector2 point, float crown)
        { Id = id; Zone = zone; Point = point; Crown = crown; }
    }
}
