using System;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.Gameplay.Runtime.Physics;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.Gameplay.Runtime.Trajectory;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Abilities
{
    public sealed class ProjectileLauncher : IProjectileFactory, IDisposable
    {
        private readonly ProjectileSlot[] slots;
        private readonly Transform liveRoot;
        private readonly Transform stagingRoot;
        private readonly ActorPhysicsQuery query;
        private bool disposed;
        private bool cancelling;
        public event Action<HitRequest, DamageResult> HitAccepted;
        public event Action<ProjectileImpact> Impacted;
        public int ActiveCount { get { int count = 0; foreach (var slot in slots) if (slot.State == ProjectileState.Active) ++count; return count; } }
        public int ReservedCount { get { int count = 0; foreach (var slot in slots) if (slot.State == ProjectileState.Reserved) ++count; return count; } }

        public ProjectileLauncher(Transform owner, Transform activeContainer, Transform inactiveStaging, int capacity, int collisionMask)
        {
            if (owner == null || activeContainer == null || inactiveStaging == null || inactiveStaging.gameObject.activeInHierarchy ||
                capacity < 1 || capacity > 64) throw new ArgumentException("Projectile launcher requires an owner, live root and inactive staging root.");
            liveRoot = activeContainer; stagingRoot = inactiveStaging;
            query = new ActorPhysicsQuery(owner, collisionMask);
            slots = new ProjectileSlot[capacity];
            for (int i = 0; i < capacity; ++i)
            {
                slots[i] = new ProjectileSlot();
                slots[i].Resolver.Accepted += OnAccepted;
            }
        }

        public AbilityFailure TryPrepare(ProjectileRequest request, out IProjectileReservation reservation)
        {
            reservation = null;
            if (disposed || cancelling) return AbilityFailure.Cancelled;
            if (request.Path == null || request.Path.Count < 2 || request.Settings.VisualPrefab == null ||
                request.ActorId == 0 || request.ExecutionId <= 0) return AbilityFailure.InvalidRequest;
            if (query.OverlapsWorld(request.Path[0], request.Settings.Radius + request.Settings.Skin)) return AbilityFailure.SpawnBlocked;
            for (int i = 0; i < slots.Length; ++i)
            {
                var slot = slots[i];
                if (slot.State != ProjectileState.Free) continue;
                if (slot.View == null || slot.Prefab != request.Settings.VisualPrefab)
                {
                    if (slot.View != null) UnityEngine.Object.Destroy(slot.View);
                    // Inactive parent prevents arbitrary visual OnEnable callbacks during reservation.
                    slot.View = UnityEngine.Object.Instantiate(request.Settings.VisualPrefab, stagingRoot, false);
                    slot.View.SetActive(false);
                    slot.View.transform.SetParent(liveRoot, false);
                    slot.Prefab = request.Settings.VisualPrefab;
                    slot.Trails = slot.View.GetComponentsInChildren<TrailRenderer>(true);
                    slot.Particles = slot.View.GetComponentsInChildren<ParticleSystem>(true);
                }
                slot.Request = request; slot.State = ProjectileState.Reserved; ++slot.Generation;
                slot.View.transform.position = request.Path[0];
                reservation = new ProjectileReservation(this, i, slot.Generation);
                return AbilityFailure.None;
            }
            return AbilityFailure.CapacityReached;
        }

        internal bool Activate(int index, long generation)
        {
            var slot = slots[index];
            if (disposed || cancelling || slot.Generation != generation || slot.State != ProjectileState.Reserved) return false;
            slot.Sweep = new TrajectorySweep(query, slot.Request.Path, slot.Request.Settings.Radius, slot.Request.Settings.Skin);
            slot.Resolver.Begin(slot.Request.ActorId, slot.Request.ExecutionId);
            slot.Ticks = 0; slot.State = ProjectileState.Active;
            foreach (var trail in slot.Trails) trail.Clear();
            slot.View.SetActive(true);
            if (disposed || slot.Generation != generation || slot.State != ProjectileState.Active) return false;
            foreach (var particle in slot.Particles) particle.Play(true);
            return true;
        }

        internal void ReleaseReservation(int index, long generation)
        {
            if (!disposed && slots[index].Generation == generation && slots[index].State == ProjectileState.Reserved) ResetSlot(slots[index]);
        }

        public void Step()
        {
            if (disposed || cancelling) return;
            foreach (var slot in slots)
            {
                if (slot.State != ProjectileState.Active) continue;
                long generation = slot.Generation;
                var request = slot.Request;
                bool hit = slot.Sweep.Advance(request.Settings.Speed / SimulationClock.TicksPerSecond, out var impact);
                slot.View.transform.position = slot.Sweep.Position;
                ++slot.Ticks;
                if (hit)
                {
                    var hurtbox = impact.Collider != null ? impact.Collider.GetComponent<Hurtbox>() : null;
                    if (hurtbox != null) slot.Resolver.TryApply(hurtbox.Receiver, new HitRequest(request.ActorId,
                        request.ExecutionId, request.Settings.Id, request.Settings.Damage, impact.Point, -impact.Normal));
                    if (!disposed && slot.Generation == generation) Impacted?.Invoke(impact);
                }
                // A view/event callback may reset or dispose the session. Never free a reused slot.
                if (!disposed && slot.Generation == generation && slot.State == ProjectileState.Active &&
                    (hit || slot.Sweep.Completed || slot.Ticks >= request.Settings.LifetimeTicks)) ResetSlot(slot);
                if (disposed) return;
            }
        }

        public void CancelAll()
        {
            if (cancelling) return;
            cancelling = true;
            try { foreach (var slot in slots) ResetSlot(slot); }
            finally { cancelling = false; }
        }

        private static void ResetSlot(ProjectileSlot slot)
        {
            ++slot.Generation; slot.State = ProjectileState.Free;
            slot.Request = default; slot.Sweep = null; slot.Resolver.Cancel();
            if (slot.View == null) return;
            foreach (var particle in slot.Particles) particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            foreach (var trail in slot.Trails) trail.Clear();
            slot.View.SetActive(false);
        }

        private void OnAccepted(HitRequest request, DamageResult result) => HitAccepted?.Invoke(request, result);

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            CancelAll();
            foreach (var slot in slots)
            {
                slot.Resolver.Accepted -= OnAccepted;
                if (slot.View != null) UnityEngine.Object.Destroy(slot.View);
                slot.View = null; slot.Prefab = null;
            }
        }
    }
}
