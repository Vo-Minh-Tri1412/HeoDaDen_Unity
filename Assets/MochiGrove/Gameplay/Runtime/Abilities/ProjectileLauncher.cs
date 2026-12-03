using System;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.Gameplay.Runtime.Physics;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.Gameplay.Runtime.Trajectory;
using UnityEngine;
using Unity.Profiling;

namespace MochiGrove.Gameplay.Runtime.Abilities
{
    public sealed class ProjectileLauncher : IProjectileFactory, IDisposable
    {
        private readonly ProjectileSlot[] slots;
        private readonly Transform liveRoot;
        private readonly Transform stagingRoot;
        private readonly ActorPhysicsQuery query;
        private readonly IProjectileObserverFactory observerFactory;
        private bool disposed;
        private bool cancelling;
        private static readonly ProfilerMarker PreparationMarker = new ProfilerMarker("MochiGrove.Gameplay.ProjectilePrepare");
        private static readonly ProfilerMarker FlightMarker = new ProfilerMarker("MochiGrove.Gameplay.ProjectileFlight");
        public event Action<HitRequest, DamageResult> HitAccepted;
        public event Action<ProjectileImpact> Impacted;
        public int ActiveCount { get { int count = 0; foreach (var slot in slots) if (slot.State == ProjectileState.Active) ++count; return count; } }
        public int ReservedCount { get { int count = 0; foreach (var slot in slots) if (slot.State == ProjectileState.Reserved) ++count; return count; } }

        public ProjectileLauncher(Transform owner, Transform activeContainer, Transform inactiveStaging, int capacity, int collisionMask, IProjectileObserverFactory observers = null)
        {
            if (owner == null || activeContainer == null || inactiveStaging == null || inactiveStaging.gameObject.activeInHierarchy ||
                capacity < 1 || capacity > 64) throw new ArgumentException("Projectile launcher requires an owner, live root and inactive staging root.");
            liveRoot = activeContainer; stagingRoot = inactiveStaging;
            query = new ActorPhysicsQuery(owner, collisionMask);
            observerFactory = observers;
            slots = new ProjectileSlot[capacity];
            for (int i = 0; i < capacity; ++i)
            {
                slots[i] = new ProjectileSlot();
                slots[i].Resolver.Accepted += OnAccepted;
            }
        }

        public AbilityFailure TryPrepare(ProjectileRequest request, out IProjectileReservation reservation)
        {
            using var measurement = PreparationMarker.Auto();
            reservation = null;
            if (disposed || cancelling) return AbilityFailure.Cancelled;
            if (request.Path == null || request.Path.Count < 2 || request.Settings.VisualPrefab == null ||
                request.ActorId == 0 || request.ExecutionId <= 0 ||
                observerFactory == null && request.Settings.WorldInfluences.Count > 0) return AbilityFailure.InvalidRequest;
            if (!request.Settings.PassesThrough &&
                query.OverlapsWorld(request.Path[0], request.Settings.Radius + request.Settings.Skin)) return AbilityFailure.SpawnBlocked;
            for (int i = 0; i < slots.Length; ++i)
            {
                var slot = slots[i];
                if (slot.State != ProjectileState.Free) continue;
                if (slot.View == null || slot.Prefab != request.Settings.VisualPrefab)
                {
                    if (slot.View != null) slot.View.SetActive(false);
                    var prefab = request.Settings.VisualPrefab;
                    slot.View = GetOrCreateView(slot, prefab);
                    slot.Prefab = prefab;
                    slot.Trails = slot.View.GetComponentsInChildren<TrailRenderer>(true);
                    slot.Particles = slot.View.GetComponentsInChildren<ParticleSystem>(true);
                }
                slot.View.SetActive(false);
                if (disposed || cancelling || slot.State != ProjectileState.Free) return AbilityFailure.Cancelled;
                if (observerFactory != null)
                {
                    long preparationGeneration = slot.Generation;
                    var preparation = observerFactory.TryPrepare(request, out var observer);
                    if (preparation != AbilityFailure.None) { observer?.Dispose(); return preparation; }
                    if (observer == null) throw new InvalidOperationException("Observer factory accepted preparation without an owned observer.");
                    if (disposed || cancelling || slot.Generation != preparationGeneration || slot.State != ProjectileState.Free)
                    { observer.Dispose(); return AbilityFailure.Cancelled; }
                    slot.Observer = observer;
                }
                slot.Request = request; slot.State = ProjectileState.Reserved; ++slot.Generation;
                slot.View.transform.position = request.Path[0];
                reservation = new ProjectileReservation(this, i, slot.Generation);
                return AbilityFailure.None;
            }
            return AbilityFailure.CapacityReached;
        }

        /// <summary>Prepare one inactive view per spell while its owning actor is loading.</summary>
        internal void PrewarmFirstView(GameObject prefab)
        {
            if (prefab && !disposed) GetOrCreateView(slots[0], prefab);
        }

        private GameObject GetOrCreateView(ProjectileSlot slot, GameObject prefab)
        {
            if (slot.ViewCache.TryGetValue(prefab, out var view) && view) return view;
            // An inactive parent prevents arbitrary visual OnEnable callbacks during preparation.
            view = UnityEngine.Object.Instantiate(prefab, stagingRoot, false);
            view.SetActive(false);
            view.transform.SetParent(liveRoot, false);
            slot.ViewCache[prefab] = view;
            return view;
        }

        internal bool Activate(int index, long generation)
        {
            var slot = slots[index];
            if (disposed || cancelling || slot.Generation != generation || slot.State != ProjectileState.Reserved) return false;
            slot.Sweep = new TrajectorySweep(query, slot.Request.Path, slot.Request.Settings.Radius, slot.Request.Settings.Skin,
                slot.Request.Settings.PassesThrough);
            slot.Resolver.Begin(slot.Request.ActorId, slot.Request.ExecutionId);
            slot.Ticks = 0; slot.State = ProjectileState.Active;
            bool activated = slot.Observer == null || slot.Observer.Activate();
            if (disposed || slot.Generation != generation || slot.State != ProjectileState.Active) return false;
            if (!activated) { ResetSlot(slot); return false; }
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
            using var measurement = FlightMarker.Auto();
            if (disposed || cancelling) return;
            foreach (var slot in slots)
            {
                if (slot.State != ProjectileState.Active) continue;
                long generation = slot.Generation;
                var request = slot.Request;
                bool hit = slot.Sweep.Advance(request.Settings.Speed / SimulationClock.TicksPerSecond, slot.Observer, out var impact);
                if (disposed) return;
                if (slot.Generation != generation || slot.State != ProjectileState.Active) continue;
                slot.View.transform.position = slot.Sweep.Position;
                ++slot.Ticks;
                if (hit)
                {
                    var contact = new ProjectileImpact(impact.Collider, impact.Point, impact.Normal,
                        request.Settings.SuppressDefaultImpactPresentation, request.Settings.Id, request.Settings.ImpactVisualPrefab);
                    slot.Observer?.Impact(contact, slot.Sweep.Position);
                    if (disposed) return;
                    if (slot.Generation != generation || slot.State != ProjectileState.Active) continue;
                    var hurtbox = impact.Collider != null ? impact.Collider.GetComponent<Hurtbox>() : null;
                    if (hurtbox != null && request.Settings.Damage > 0) slot.Resolver.TryApply(hurtbox.Receiver, new HitRequest(request.ActorId,
                        request.ExecutionId, request.Settings.Id, request.Settings.Damage, impact.Point, -impact.Normal));
                    if (!disposed && slot.Generation == generation)
                        Impacted?.Invoke(contact);
                }
                // A view/event callback may reset or dispose the session. Never free a reused slot.
                if (!disposed && slot.Generation == generation && slot.State == ProjectileState.Active &&
                    (hit || slot.Sweep.Completed || slot.Ticks >= request.Settings.LifetimeTicks))
                    ResetSlot(slot, hit ? ProjectileEndReason.Impact : slot.Sweep.Completed ? ProjectileEndReason.PathComplete : ProjectileEndReason.Lifetime);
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

        private static void ResetSlot(ProjectileSlot slot, ProjectileEndReason reason = ProjectileEndReason.Cancelled)
        {
            var observer = slot.Observer; slot.Observer = null;
            long cleanupGeneration = ++slot.Generation; slot.State = ProjectileState.Free;
            slot.Request = default; slot.Sweep = null; slot.Resolver.Cancel();
            if (observer != null)
            {
                // Extension faults cannot strand visuals or prevent cancellation of the other slots.
                try { observer.End(reason); } catch (Exception error) { Debug.LogException(error); }
                try { observer.Dispose(); } catch (Exception error) { Debug.LogException(error); }
            }
            if (slot.Generation != cleanupGeneration || slot.State != ProjectileState.Free) return;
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
                foreach (var view in slot.ViewCache.Values)
                {
                    if (view != null) UnityEngine.Object.Destroy(view);
                }
                slot.ViewCache.Clear();
                slot.View = null; slot.Prefab = null;
            }
        }
    }
}
