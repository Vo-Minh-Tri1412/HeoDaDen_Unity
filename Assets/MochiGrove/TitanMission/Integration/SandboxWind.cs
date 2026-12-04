using System.Collections.Generic;
using MochiGrove.Environment.Integration;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using MochiGrove.TitanMission.Runtime;
using Unity.Profiling;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    internal sealed class SandboxWind
    {
        internal static readonly ProfilerMarker StepMarker = new("MochiGrove.Wind.Step");
        internal static readonly ProfilerMarker ShelterMarker = new("MochiGrove.Wind.Shelter");
        internal static readonly ProfilerMarker FireMarker = new("MochiGrove.Wind.Fire");
        private readonly Dictionary<Transform, WindShelterSample> shelter = new();
        private readonly List<FireSourceSnapshot> fires = new(32);
        private readonly Dictionary<Vector2Int, float> fireShelter = new();
        private Dictionary<long, string> smokeIds = new(32), refreshedSmoke = new(32);
        private readonly EnvironmentWorldHost environment;
        private readonly TitanMissionHost host;
        private readonly float rangeSquared;
        private Vector3 focus;
        private long tick;

        internal WorldWind Field { get; }
        internal WindTuning Tuning { get; }
        internal WindLoad PlayerLoad { get; private set; }
        internal float PlayerExposure { get; private set; } = 1;
        internal Vector3 PlayerWind { get; private set; }
        internal Vector3 LabSmokeOffset { get; private set; }

        internal SandboxWind(TitanMissionHost host, EnvironmentWorldHost environment, WindTuning tuning)
        {
            this.host = host;
            this.environment = environment;
            Tuning = tuning;
            Field = new WorldWind(tuning, host.SandboxBlockers);
            if (host.IsFeatureLab) Field.LabWind = Vector3.zero;
            environment.BindWind(Field, SpreadFactor);
            rangeSquared = tuning.BodyRange * tuning.BodyRange;
        }

        internal void Step(long simulationTick, float fog, bool crouched, SandboxWorldProps props, float dt)
        {
            using var marker = StepMarker.Auto();
            tick = simulationTick;
            var player = host.Actor.transform;
            focus = player.position;
            if (tick % 60 == 0) fireShelter.Clear();
            Field.Step(host.Session.Data.clock, fog);
            if (host.Mounted || host.Recovering)
                host.Actor.Motor.ClearWindLoad();
            else
            {
                var body = Tuning.PlayerBody;
                if (crouched) body.y *= Tuning.CrouchExposure;
                PlayerWind = ReadBodyWind(player, crouched ? .65f : 1, out var cover);
                PlayerExposure = cover.Exposure;
                PlayerLoad = new WindLoad(PlayerWind, body, host.Actor.Motor.Grounded ? cover.Grip : 0, Tuning.Drag);
                host.Actor.Motor.SetWindLoad(PlayerLoad.SlipAcceleration, PlayerLoad.WalkingBias);
            }
            props.StepWind(this, dt);
        }

        private Vector3 ReadBodyWind(Transform body, float height, out WindShelterSample cover, bool readGrip = true)
        {
            Vector3 point = body.position + Vector3.up * height;
            cover = new WindShelterSample { Exposure = 1, Grip = Tuning.DefaultGrip };
            if ((point - focus).sqrMagnitude > rangeSquared) return Vector3.zero;
            if (!Field.HasGusts && Field.Ambient.sqrMagnitude < .0001f) return Field.Ambient;
            Vector3 heading = Field.Ambient.normalized;
            bool known = shelter.TryGetValue(body, out cover);
            if (!known || tick >= cover.RefreshTick ||
                (point - cover.Position).sqrMagnitude > 2.25f ||
                (heading - cover.Heading).sqrMagnitude > .5f)
            {
                using var marker = ShelterMarker.Auto();
                cover.Position = point;
                cover.Heading = heading;
                cover.RefreshTick = tick + 24 + ((uint)body.GetEntityId().GetHashCode() % 7);
                if (!known || (point - cover.SurfacePosition).sqrMagnitude > 1)
                {
                    cover.SurfacePosition = point;
                    cover.ForestExposure = ForestExposure(point);
                    if (readGrip)
                        cover.TerrainGrip = environment.TrySampleSurfaceProfile(point, out var material)
                            ? material.WindFooting : Tuning.DefaultGrip;
                }
                cover.Exposure = ReadShelter(point, heading, cover.ForestExposure);
                if (readGrip) cover.Grip = ReadGrip(point, height, cover.TerrainGrip);
                shelter[body] = cover;
            }
            return Field.Sample(point, cover.Exposure, body);
        }

        private float ForestExposure(Vector3 point) => Mathf.Lerp(1, Tuning.ForestExposure, environment.ForestCoverage(point));

        private float ReadShelter(Vector3 point, Vector3 heading, float forestExposure)
        {
            if (heading == Vector3.zero) return 1;
            if (Physics.Raycast(point, -heading, out var wall, Tuning.ShelterDistance,
                    host.SandboxBlockers, QueryTriggerInteraction.Ignore))
                forestExposure *= Mathf.Lerp(Tuning.BlockedExposure, 1, wall.distance / Tuning.ShelterDistance);
            return forestExposure;
        }

        private float ReadGrip(Vector3 point, float height, float terrainGrip)
        {
            if (Physics.Raycast(point, Vector3.down, out var hit, height + .45f,
                    host.SandboxBlockers, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<ThermalSupportTile>()) return Tuning.IceGrip;
                var matter = hit.collider.GetComponentInParent<ReactiveMatter>();
                if (matter && matter.Profile) return matter.Profile.WindFooting;
            }
            return terrainGrip;
        }

        internal WindLoad ActorLoad(Transform body, Vector2 massAndArea, float height)
        {
            using var marker = StepMarker.Auto();
            Vector3 velocity = ReadBodyWind(body, height, out var cover);
            return new WindLoad(velocity, massAndArea, cover.Grip, Tuning.Drag);
        }

        internal bool Slide(Transform body, Vector2 massAndArea, float height, float radius, float dt,
            ref Vector3 velocity, out Vector3 grounded, bool heavy = false, Vector3 routeOffset = default)
        {
            grounded = default;
            if (!body.gameObject.activeInHierarchy) { velocity = Vector3.zero; return false; }
            var load = ActorLoad(body, massAndArea, height);
            velocity = WindLoad.StepVelocity(velocity, load.SlipAcceleration, true, dt);
            Vector3 displacement = routeOffset + velocity * dt;
            if (displacement.sqrMagnitude < .00000001f) return false;
            using var marker = StepMarker.Auto();
            if (host.Field.TrySurface(body.position, out var support) &&
                host.Field.TryNavigationStep(support.point, support.point + displacement, heavy, radius,
                    host.SandboxBlockers, out grounded))
                return true;
            velocity = Vector3.zero;
            return false;
        }

        internal void PushProp(MovableWorldObject prop, float dt)
        {
            if (!prop.Available || prop.IsControlled || (!prop.CanReceiveWind && !Field.HasGusts)) return;
            Vector3 velocity = ReadBodyWind(prop.transform, 0, out _, readGrip: false);
            if (velocity.sqrMagnitude > .0001f) prop.ApplyWind(velocity, Tuning.Drag, dt);
        }

        internal Vector3 Sample(Vector3 point)
        {
            Vector3 heading = Field.Ambient.normalized;
            return Field.Sample(point, heading == Vector3.zero ? 1 : ReadShelter(point, heading, ForestExposure(point)));
        }

        private float FireExposure(Vector3 point)
        {
            var key = new Vector2Int(Mathf.FloorToInt(point.x * .5f), Mathf.FloorToInt(point.z * .5f));
            if (fireShelter.TryGetValue(key, out float cached)) return cached;
            using var marker = ShelterMarker.Auto();
            Vector3 heading = Field.Ambient.normalized;
            float exposure = heading == Vector3.zero ? 1 : ReadShelter(point, heading, ForestExposure(point));
            fireShelter[key] = exposure;
            return exposure;
        }

        private float SpreadFactor(Vector3 origin, Vector3 receiver)
        {
            if ((origin - focus).sqrMagnitude > rangeSquared * 4) return 1;
            using var marker = FireMarker.Auto();
            origin += Vector3.up * .35f;
            Vector3 flow = Field.Sample(origin, FireExposure(origin));
            if (Field.HasGusts)
            {
                Vector3 atReceiver = Field.Sample(receiver, FireExposure(receiver));
                if (atReceiver.sqrMagnitude > flow.sqrMagnitude) flow = atReceiver;
            }
            return Tuning.SpreadFactor(flow, receiver - origin);
        }

        internal void StepSmoke(MissionSession mission)
        {
            if (tick % 12 != 0) return;
            using var marker = StepMarker.Auto();
            environment.ReadActiveFires(fires);
            mission.TraceField.RetireExpired(mission.TraceTick);
            float closest = float.PositiveInfinity;
            LabSmokeOffset = Vector3.zero;
            foreach (var fire in fires)
            {
                float distance = (fire.Position - focus).sqrMagnitude;
                if (distance > rangeSquared * 4) continue;
                Vector3 origin = fire.Position + Vector3.up * Mathf.Clamp(fire.Intensity, .6f, 2.5f);
                Vector3 velocity = Field.Sample(origin, FireExposure(origin));
                float range = Mathf.Clamp(18 + fire.Intensity * 8, 20, 42);
                Vector3 offset = Tuning.SmokeOffset(velocity);
                smokeIds.TryGetValue(fire.Id, out string id);
                refreshedSmoke.Add(fire.Id, mission.RefreshWindSmoke(id, origin + offset,
                    range + Tuning.SmokeReach(velocity.magnitude)));
                if (distance < closest)
                {
                    closest = distance;
                    LabSmokeOffset = offset;
                }
            }
            (smokeIds, refreshedSmoke) = (refreshedSmoke, smokeIds);
            refreshedSmoke.Clear();
        }
    }
}
