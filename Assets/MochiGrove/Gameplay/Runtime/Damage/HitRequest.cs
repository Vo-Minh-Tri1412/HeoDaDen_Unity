using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Damage
{
    public readonly struct HitRequest
    {
        public int ActorId { get; }
        public long ExecutionId { get; }
        public string AbilityId { get; }
        public float Damage { get; }
        public Vector3 Point { get; }
        public Vector3 Direction { get; }
        public bool IsValid => ActorId != 0 && ExecutionId > 0 && !string.IsNullOrWhiteSpace(AbilityId) &&
            float.IsFinite(Damage) && Damage > 0 && Finite(Point) && Finite(Direction);

        public HitRequest(int actorId, long executionId, string abilityId, float damage, Vector3 point, Vector3 direction)
        { ActorId = actorId; ExecutionId = executionId; AbilityId = abilityId; Damage = damage; Point = point; Direction = direction; }
        private static bool Finite(Vector3 point) => float.IsFinite(point.x) && float.IsFinite(point.y) && float.IsFinite(point.z);
    }
}
