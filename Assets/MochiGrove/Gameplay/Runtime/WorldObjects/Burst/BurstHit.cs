using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.WorldObjects.Burst
{
    public readonly struct BurstHit
    {
        public readonly string TargetId;
        public readonly float Distance, Weight;
        public readonly Vector3 Point, Direction;

        public BurstHit(string targetId, float distance, float weight, Vector3 point, Vector3 direction) =>
            (TargetId, Distance, Weight, Point, Direction) = (targetId, distance, weight, point, direction);
    }
}
