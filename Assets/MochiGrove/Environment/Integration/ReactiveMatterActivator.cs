using System;
using System.Collections.Generic;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    /// <summary>Lazily binds dormant ReactiveMatter objects within spell footprints and returns them to sleep when idle.</summary>
    public sealed class ReactiveMatterActivator : IDisposable
    {
        private const float DormancyIdleSeconds = 8f;
        private readonly EnvironmentWorldHost host;
        private readonly ReactiveVfxPool vfxPool;
        private readonly int capacityHeadroom;
        private readonly Collider[] overlapBuffer = new Collider[64];
        private readonly List<ReactiveMatter> activeMatters = new();
        private Func<Guid, WorldObjectChange> restoreLookup;
        private Action<ReactiveMatter, MatterState> stateObserver;
        private bool disposed;

        public int ActiveCount => activeMatters.Count;

        internal ReactiveMatterActivator(EnvironmentWorldHost host, ReactiveVfxPool vfxPool, int maxBodies)
        {
            this.host = host;
            this.vfxPool = vfxPool;
            capacityHeadroom = Mathf.Max(16, maxBodies - 8);
        }

        internal void SetPersistenceHooks(Func<Guid, WorldObjectChange> lookup, Action<ReactiveMatter, MatterState> onStateChanged)
        {
            restoreLookup = lookup;
            stateObserver = onStateChanged;
        }

        public void ActivateMatter(Bounds footprint)
        {
            if (disposed || !host || !host.Ready) return;
            Vector3 extents = Vector3.Max(footprint.extents, Vector3.one * 0.25f);
            int hits = Physics.OverlapBoxNonAlloc(footprint.center, extents, overlapBuffer, Quaternion.identity,
                ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < hits; i++)
            {
                var collider = overlapBuffer[i];
                if (!collider) continue;
                var matter = collider.GetComponentInParent<ReactiveMatter>();
                if (!matter || !matter.isActiveAndEnabled) continue;
                matter.IdleSeconds = 0f;
                if (matter.IsBound) continue;
                ActivateOne(matter);
            }
        }

        internal void ActivateSingle(ReactiveMatter matter)
        {
            if (disposed || !host || !host.Ready || !matter || !matter.isActiveAndEnabled) return;
            matter.IdleSeconds = 0f;
            if (matter.IsBound) return;
            ActivateOne(matter);
        }

        internal void Step(double stepSeconds)
        {
            if (disposed) return;
            vfxPool.Step();
            double ambient = host.Profile.AmbientCelsius;
            double deltaTol = host.Profile.ActivationDifference;
            for (int i = activeMatters.Count - 1; i >= 0; i--)
            {
                var matter = activeMatters[i];
                if (!matter || !matter.gameObject)
                {
                    activeMatters.RemoveAt(i);
                    continue;
                }
                if (matter.PermanentBinding || matter.CurrentState != MatterState.Normal || matter.Wetness > 0.01f)
                {
                    matter.IdleSeconds = 0f;
                    continue;
                }
                if (Math.Abs(matter.LastCelsius - ambient) <= deltaTol)
                {
                    matter.IdleSeconds += (float)stepSeconds;
                    if (matter.IdleSeconds >= DormancyIdleSeconds)
                        PutToSleepAt(i);
                }
                else
                {
                    matter.IdleSeconds = 0f;
                }
            }
        }

        private void ActivateOne(ReactiveMatter matter)
        {
            if (!matter.Profile || !matter.Profile.ThermalMaterial || !matter.VolumeCollider) return;
            while (host.BodyCount >= capacityHeadroom)
            {
                if (!EvictOldestIdle()) return;
            }

            Guid id = ResolveStableId(matter);
            WorldObjectChange saved = restoreLookup?.Invoke(id);
            double initialCelsius = host.Profile.AmbientCelsius;
            if (host.UsesLocalHeat && matter.Profile.CanMelt)
                initialCelsius = Math.Min(initialCelsius, matter.Profile.MeltAboveCelsius - 2);
            if (saved != null)
            {
                if (saved.spent && matter.Profile.CanBurn)
                {
                    matter.CurrentState = MatterState.Charred;
                    matter.RemainingBurnSeconds = 0f;
                }
                else if (saved.burnSecondsRemaining > 0 && matter.Profile.CanBurn)
                {
                    matter.CurrentState = MatterState.Burning;
                    matter.RemainingBurnSeconds = (float)saved.burnSecondsRemaining;
                    if (!host.UsesLocalHeat) initialCelsius = Math.Max(initialCelsius, matter.Profile.IgnitionCelsius + 8.0);
                }
            }

            var body = matter.GetComponent<EnvironmentBody>();
            if (!body) body = matter.gameObject.AddComponent<EnvironmentBody>();
            body.ConfigureLazy(id, matter.Profile.ThermalMaterial, matter.VolumeCollider, initialCelsius, 0);
            body.enabled = true;
            host.Bodies.BindLazyBody(body, id, initialCelsius, 0);
            matter.RuntimeBody = body;

            var driver = matter.GetComponent<MatterStateDriver>();
            if (!driver) driver = matter.gameObject.AddComponent<MatterStateDriver>();
            driver.enabled = true;
            driver.Bind(host, matter, vfxPool, stateObserver);
            matter.Driver = driver;
            matter.ResolvedGuid = id;
            matter.IsBound = true;
            matter.IdleSeconds = 0f;
            activeMatters.Add(matter);
        }

        private bool EvictOldestIdle()
        {
            for (int i = 0; i < activeMatters.Count; i++)
            {
                var candidate = activeMatters[i];
                if (!candidate || candidate.PermanentBinding || candidate.CurrentState != MatterState.Normal) continue;
                PutToSleepAt(i);
                return true;
            }
            for (int i = 0; i < activeMatters.Count; i++)
            {
                var candidate = activeMatters[i];
                if (!candidate || candidate.PermanentBinding || candidate.CurrentState == MatterState.Burning) continue;
                PutToSleepAt(i);
                return true;
            }
            return false;
        }

        private void PutToSleepAt(int index)
        {
            var matter = activeMatters[index];
            activeMatters.RemoveAt(index);
            if (!matter) return;
            if (matter.Driver)
            {
                matter.Driver.Unbind();
                matter.Driver.enabled = false;
            }
            if (matter.RuntimeBody)
            {
                host.Bodies.ReleaseLazyBody(matter.RuntimeBody);
                matter.RuntimeBody.enabled = false;
            }
            matter.IsBound = false;
            matter.IdleSeconds = 0f;
        }

        public static Guid ResolveStableId(ReactiveMatter matter)
        {
            if (matter.TryGetComponent<WorldObjectIdentity>(out var identity) && identity.Id != Guid.Empty)
                return identity.Id;
            Vector3 p = matter.transform.position;
            string key = FormattableString.Invariant($"reactive/{p.x:F2}/{p.y:F2}/{p.z:F2}/{matter.Profile.name}");
            return Guid.ParseExact(Hash128.Compute(key).ToString(), "N");
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            for (int i = activeMatters.Count - 1; i >= 0; i--) PutToSleepAt(i);
            activeMatters.Clear();
            restoreLookup = null;
            stateObserver = null;
        }
    }
}
