using System;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.Gameplay.Runtime.Physics;
using UnityEngine;
namespace MochiGrove.Gameplay.Runtime.Actor
{
    public sealed class MeleeCombat : IDisposable
    {
        private readonly int actor;
        private readonly string id;
        private readonly Transform owner, origin;
        private readonly MeleeDefinition definition;
        private readonly ActorPhysicsQuery query;
        private readonly HitResolver hits = new HitResolver();
        private float executionBonus;
        public float DamageBonus { get; set; }
        public MeleeExecution Execution { get; }
        public event Action<HitRequest, DamageResult> Accepted;
        public MeleeCombat(int actorId, string abilityId, Transform ownerRoot, Transform hitOrigin,
            MeleeDefinition profile, ActionCoordinator actions, ActorPhysicsQuery physics)
        {
            actor = actorId; id = abilityId; owner = ownerRoot; origin = hitOrigin;
            definition = profile; query = physics; Execution = new MeleeExecution(actions);
            hits.Accepted += Forward;
        }
        public bool TryBegin()
        {
            if (!Execution.TryBegin(definition.Snapshot())) return false;
            executionBonus = DamageBonus;
            hits.Begin(actor, Execution.ExecutionId); return true;
        }
        public void Step()
        {
            Execution.Step();
            if (!Execution.HitWindowOpen) return;
            long executionId = Execution.ExecutionId;
            var settings = Execution.Settings;
            Vector3 start = origin.position, end = start + owner.forward * settings.Reach;
            int count = query.OverlapCapsule(start, end, settings.Radius, out var candidates);
            for (int i = 0; i < count; ++i)
            {
                if (!Execution.HitWindowOpen || Execution.ExecutionId != executionId) break;
                var collider = candidates[i];
                if (collider == null || collider.transform.IsChildOf(owner)) continue;
                var hurtbox = collider.GetComponent<Hurtbox>();
                if (hurtbox == null || hurtbox.Receiver == null) continue;
                Vector3 point = collider.ClosestPoint(start), direction = point - start;
                if (direction.sqrMagnitude > 0.00001f && query.Raycast(new Ray(start, direction.normalized), direction.magnitude + 0.02f, out var obstacle))
                {
                    var other = obstacle.collider.GetComponent<Hurtbox>();
                    if (other == null || !ReferenceEquals(other.Receiver, hurtbox.Receiver)) continue;
                }
                hits.TryApply(hurtbox.Receiver, new HitRequest(actor, executionId, id, settings.Damage + executionBonus, point, owner.forward));
            }
        }
        private void Forward(HitRequest request, DamageResult result) => Accepted?.Invoke(request, result);
        public void Cancel() { Execution.Cancel(); hits.Cancel(); }
        public void Dispose() { Cancel(); hits.Accepted -= Forward; }
    }
}
