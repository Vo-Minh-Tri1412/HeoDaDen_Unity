using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.Environment.Integration;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.Gameplay.Runtime.Interaction;
using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    internal sealed class SandboxWorldProps
    {
        private const string ControlAbility = "sandbox.infused-object";
        private readonly TitanMissionHost host;
        private readonly EnvironmentWorldHost heat;
        private readonly WorldObjectRegistry objects;
        private readonly List<(Guid id, Vector3 home, MovableWorldObject prop, EnvironmentBody thermal, HealthReceiver health)> props = new();
        private readonly HashSet<Guid> waitingForGround = new();
        private double nextImpact;
        private MatterControlLease controlled;
        private float controlDepth;

        // These are sandbox controls for already infused objects.
        private const float PullRange = 9, MaximumMass = 24, ManaPerSecond = 4, PushImpulse = 84;
        internal bool IsControlling => controlled?.IsActive == true;
        internal IReadOnlyList<WorldInteraction> Interactions { get; }

        internal bool Obstructs(Vector3 start, Vector3 finish, float radius)
        {
            Vector3 segment = finish - start;
            foreach (var entry in props)
            {
                if (!entry.prop.Available) continue;
                Bounds bounds = entry.prop.Bounds;
                bounds.Expand(radius * 2);
                if (bounds.Contains(finish) || segment.sqrMagnitude > .0001f &&
                    !bounds.Contains(start) && bounds.IntersectRay(new Ray(start, segment.normalized), out float hit) &&
                    hit <= segment.magnitude)
                    return true;
            }
            return false;
        }

        internal SandboxWorldProps(TitanMissionHost host, EnvironmentWorldHost heat, WorldObjectRegistry objects,
            IReadOnlyList<SandboxPropPlacement> configured, ReactiveWorldObjects reactiveWorld)
        {
            this.host = host;
            this.heat = heat;
            this.objects = objects;
            var saved = host.Session.Data.sandbox.props?.ToDictionary(x => Guid.ParseExact(x.id, "N")) ?? new();
            var actions = new List<WorldInteraction>();
            foreach (var entry in configured)
            {
                Guid id = entry.Id;
                Vector3 home = host.FieldStart + entry.Offset;
                bool restored = saved.Remove(id, out var record);
                Vector3 position = restored ? record.position : home;
                if (!host.Field.Contains(position) || !host.Field.Contains(home))
                    throw new InvalidDataException("Movable world object outside the sandbox: " + id);
                var prop = objects.Spawn(id, entry.Prefab, position, false);
                prop.TryGetComponent(out HealthReceiver durability);
                if (!prop.TryGetComponent(out EnvironmentBody thermal))
                    throw new InvalidOperationException("Sandbox prop prefab needs a thermal body.");
                if (restored)
                {
                    prop.transform.rotation = record.rotation;
                    heat.BindRestoredBody(thermal, id, record.celsius, record.liquidFraction);
                    if (record.hasDurability && durability) durability.RestoreHealth(record.health);
                }
                else
                {
                    waitingForGround.Add(id);
                    heat.BindHierarchy(prop.transform, id);
                }
                if (reactiveWorld) reactiveWorld.Track(id, prop.gameObject);
                props.Add((id, home, prop, thermal, durability));
                var action = new WorldInteraction("push.prop", "interact.push_prop", () => prop.Available ? prop.Center : null,
                    () => Push(prop), promptArg: () => prop.DisplayName);
                actions.Add(action);
                prop.Impacted += Impact;
            }
            if (saved.Count > 0) throw new InvalidDataException("Missing authored prop for the saved sandbox.");
            Interactions = actions;
            UpdatePlacement();
        }

        private bool Push(MovableWorldObject prop)
        {
            Vector3 direction = Vector3.ProjectOnPlane(prop.Center - host.Actor.transform.position, Vector3.up);
            if (!host.Mounted && direction.sqrMagnitude > .001f && prop.TryPush(direction.normalized * PushImpulse)) return true;
            host.SandboxNotice(GameStrings.Get("notice.push_dismount"));
            return false;
        }

        private void Impact(Vector3 point, float speed)
        {
            double now = host.Session.Data.clock;
            if (speed < 2.5f || now < nextImpact) return;
            nextImpact = now + .4;
            host.CommitWorldImpact("combat.hit_armor", point, "wood", Mathf.Clamp01(speed / 7));
        }

        internal void ReadControl(bool pressed, bool held)
        {
            if (!held || host.Mounted || !host.Field.HasFootSupport(host.Actor.transform.position)) { Release(); return; }
            if (!pressed || IsControlling) return;
            var ray = ViewRay();
            MovableWorldObject selected = null;
            float nearest = float.PositiveInfinity;
            foreach (var entry in props)
            {
                if (!entry.prop.AimHit(ray, 20, out var hit) || hit.distance >= nearest ||
                    !Reachable(entry.prop.Center)) continue;
                nearest = hit.distance;
                selected = entry.prop;
            }
            if (!selected) return;
            AbilityFailure Reserve(out MatterControlLease lease) =>
                selected.TryClaim(host.Actor.ActorId, MaximumMass, out lease) ? AbilityFailure.None : AbilityFailure.InvalidRequest;
            var result = host.Actor.TryExecuteUtility(ControlAbility, 1, 0, Reserve, out MatterControlLease control);
            if (result != AbilityFailure.None)
            {
                host.SandboxNotice(GameStrings.Get(result == AbilityFailure.InsufficientMana ? "notice.not_enough_mp" : "notice.control_matter_failed"));
                return;
            }
            controlled = control;
            controlDepth = Vector3.Dot(control.Center - ray.origin, ray.direction);
        }

        internal void Step(float dt)
        {
            UpdatePlacement();
            if (!IsControlling) return;
            var target = ViewRay().GetPoint(controlDepth);
            if (!Reachable(controlled.Center) || !Reachable(target) || !host.Field.World.IsReadyAt(target) ||
                host.Actor.TryCommitUtility(ControlAbility, ManaPerSecond * dt, 0) != AbilityFailure.None ||
                !controlled.TryMoveTowards(target, 4, 20))
                Release();
        }

        internal void StepWind(SandboxWind wind, float dt)
        {
            foreach (var entry in props) wind.PushProp(entry.prop, dt);
        }

        private void UpdatePlacement()
        {
            foreach (var entry in props)
            {
                if (entry.health && entry.health.CurrentHealth <= 0)
                {
                    if (entry.prop.gameObject.activeSelf)
                    {
                        host.CommitWorldImpact("combat.hit_armor", entry.prop.Center, "wood", 1);
                        objects.SetPlacement(entry.id, null);
                    }
                    continue;
                }
                Vector3 position = entry.prop.transform.position;
                if (!host.Field.Contains(position) || position.y < entry.home.y - 40)
                {
                    objects.SetPlacement(entry.id, null);
                    entry.prop.transform.SetPositionAndRotation(entry.home, Quaternion.identity);
                    waitingForGround.Add(entry.id);
                    position = entry.home;
                }
                if (waitingForGround.Contains(entry.id))
                {
                    if (!host.Field.TrySurface(position, out var support)) continue;
                    position = support.point + Vector3.up * (entry.prop.HalfHeight + .04f);
                    waitingForGround.Remove(entry.id);
                }
                bool ready = host.Field.World.IsReadyAt(position);
                if (entry.prop.gameObject.activeSelf != ready)
                    objects.SetPlacement(entry.id, ready ? position : null);
            }
        }

        private Ray ViewRay() => host.View.Camera.ViewportPointToRay(new Vector3(.5f, .5f));

        private bool Reachable(Vector3 position)
        {
            Vector3 start = host.Actor.transform.position;
            return (position - start).sqrMagnitude <= PullRange * PullRange &&
                !Physics.Linecast(start + Vector3.up * 1.35f, position, host.SandboxBlockers, QueryTriggerInteraction.Ignore);
        }

        internal List<SandboxPropState> Capture()
        {
            var records = new List<SandboxPropState>(props.Count);
            foreach (var entry in props)
            {
                if (waitingForGround.Contains(entry.id)) continue;
                if (!heat.TryReadBody(entry.thermal, out var sample))
                    throw new InvalidOperationException("Missing movable prop thermal state.");
                records.Add(new SandboxPropState { id = entry.id.ToString("N"), position = entry.prop.transform.position,
                    rotation = entry.prop.transform.rotation, celsius = sample.TemperatureCelsius, liquidFraction = sample.LiquidFraction,
                    hasDurability = entry.health, health = entry.health ? entry.health.CurrentHealth : 0 });
            }
            return records;
        }

        internal MovableWorldObject Get(Guid id)
        {
            foreach (var entry in props) if (entry.id == id) return entry.prop;
            return null;
        }

        internal void Release()
        {
            controlled?.Dispose();
            controlled = null;
        }

        internal void Close()
        {
            Release();
            foreach (var entry in props) if (entry.prop) entry.prop.Impacted -= Impact;
        }
    }
}
