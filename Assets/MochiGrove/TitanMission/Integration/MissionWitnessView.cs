using System;
using MochiGrove.NpcReaction.Runtime;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed class MissionWitnessView : MonoBehaviour
    {
        [SerializeField] private Transform eyes;
        [SerializeField] private ReactionProfile reaction;
        [SerializeField] private LayerMask occlusionMask;
        [SerializeField] private string witnessId;
        private readonly ReactionSensor sensor = new ReactionSensor();
        private MissionCombatTarget combat;
        private WitnessSchedule route;
        private TitanV004Field field;
        private double nextScan, visibleSince = -1;
        private double investigateUntil;
        private Vector3 suspicion;
        private Quaternion postRotation;
        private readonly double[] receivedClue = { -1, -1, -1, -1, -1 };
        private Renderer[] visuals;
        private Collider[] colliders;
        private bool visible = true;

        public string Identity => witnessId;
        public bool Presence => visible;
        internal bool CanInvestigate(MissionSession session) => visible && field && route != null &&
            route.Military && session.Fact(witnessId).seenAt < 0 && session.Fact(witnessId).diedAt < 0;
        internal bool SeesObject(ReactionTarget target) =>
            sensor.Sample(eyes, target, reaction.SightRange * .6f, reaction.FieldOfView, occlusionMask).Visible;
        internal void Investigate(Vector3 point, double until) { suspicion = point; investigateUntil = until; }

        internal void Bind(MissionSession session, WitnessSchedule plan, TitanV004Field v004)
        {
            if (!eyes || !reaction || plan.id != witnessId) throw new InvalidOperationException("Invalid witness binding.");
            route = plan;
            field = v004;
            postRotation = transform.rotation;
            combat = GetComponent<MissionCombatTarget>();
            if (combat) combat.Bind(session);
            visuals = GetComponentsInChildren<Renderer>(true);
            colliders = GetComponentsInChildren<Collider>(true);
        }

        internal string Step(MissionSession session, ReactionTarget target)
        {
            var state = session.Data;
            var fact = session.Fact(witnessId);
            bool present = session.IsField && fact.diedAt < 0 && fact.reportedAt < 0;
            bool investigating = present && state.sandbox != null && route.Military &&
                fact.seenAt < 0 && state.clock < investigateUntil;
            if (investigating) MoveTowardsClue();
            else if (present && route.role != WitnessRole.WallPublic)
            {
                present = MoveAlongSchedule(session, fact);
                transform.rotation = postRotation;
            }
            SetPresence(present);
            if (!present || state.clock < nextScan)
            {
                if (!present) visibleSince = -1;
                return null;
            }
            nextScan = state.clock + reaction.ScanInterval;
            float rangeForSight = reaction.SightRange * (route.Military && session.SearchActive ? session.Tuning.searchSightMultiplier : 1);
            rangeForSight *= session.LocalVisibility(state.titan);
            bool atPost = !field || HorizontalDistanceSquared(transform.position, route.post) <= .35f * .35f;
            if ((atPost || investigating) && sensor.Sample(eyes, target, rangeForSight, reaction.FieldOfView, occlusionMask).Visible)
            {
                if (visibleSince < 0) visibleSince = state.clock;
                if (state.clock - visibleSince >= reaction.RecognitionSeconds) session.Witness(witnessId);
            }
            else visibleSince = -1;

            foreach (var signal in state.clues)
            {
                if (signal.created <= receivedClue[(int)signal.kind]) continue;
                bool smell = signal.kind == MissionClue.Scent;
                float range = signal.range * (smell ? 1 : session.LocalVisibility(signal.position));
                if (session.Expedition == null && signal.covered) range *= .18f;
                var offset = signal.position + Vector3.up * .35f - eyes.position;
                if (offset.sqrMagnitude > range * range ||
                    (!smell && Physics.Raycast(eyes.position, offset.normalized, offset.magnitude, occlusionMask, QueryTriggerInteraction.Ignore)))
                    continue;
                receivedClue[(int)signal.kind] = signal.created;
                if (state.sandbox != null && atPost && route.Military && fact.seenAt < 0 &&
                    (signal.kind == MissionClue.Light || signal.kind == MissionClue.Smoke))
                {
                    Investigate(signal.position, state.clock + 6);
                }
                return route.label + " nhận dấu hiệu " + ClueLabel(signal.kind) + ". Chưa xác nhận Titan.";
            }
            return null;
        }

        private void MoveTowardsClue()
        {
            Vector3 heading = suspicion - transform.position;
            heading.y = 0;
            if (heading.sqrMagnitude < .09f) return;
            transform.rotation = Quaternion.LookRotation(heading);
            Vector3 next = transform.position + Vector3.ClampMagnitude(heading, .045f);
            if (field.AllowsPlayer(next) && field.TrySurface(next, out var ground) &&
                !Physics.Linecast(eyes.position, next + Vector3.up * .6f, occlusionMask, QueryTriggerInteraction.Ignore))
                transform.position = ground.point + Vector3.up * .86f;
        }

        private bool MoveAlongSchedule(MissionSession session, WitnessFact fact)
        {
            double time = session.Data.clock - session.Data.campaignStarted;
            if (fact.seenAt >= 0 && session.Data.clock >= fact.seenAt + route.reactionDelay)
            {
                double transit = session.Data.clock - fact.seenAt - route.reactionDelay;
                if (!PlaceAlongRoute(Mathf.Clamp01((float)(transit / route.transit)))) return false;
                if (route.Military && transit >= route.transit * .55) session.Escape(witnessId);
                if (transit >= route.transit)
                {
                    session.Arrived(witnessId);
                    session.Report(witnessId);
                    return false;
                }
                return true;
            }
            double cycle = time - route.departure;
            if (cycle < 0) return false;
            cycle %= route.recurrence;
            if (cycle >= route.transit + route.fieldDuration + route.transit) return false;
            float factor = Mathf.Min(1f, Mathf.Min((float)(cycle / route.transit),
                (float)((2 * route.transit + route.fieldDuration - cycle) / route.transit)));
            return PlaceAlongRoute(1 - factor);
        }

        private bool PlaceAlongRoute(float fraction)
        {
            Vector3 point;
            if (!route.useReturnWaypoint) point = Vector3.Lerp(route.post, route.home, fraction);
            else
            {
                float first = Vector3.Distance(route.post, route.returnWaypoint);
                float second = Vector3.Distance(route.returnWaypoint, route.home);
                float split = first / Mathf.Max(.001f, first + second);
                point = fraction < split
                    ? Vector3.Lerp(route.post, route.returnWaypoint, Mathf.InverseLerp(0, split, fraction))
                    : Vector3.Lerp(route.returnWaypoint, route.home, Mathf.InverseLerp(split, 1, fraction));
            }
            if (field)
            {
                if (!field.TrySurface(point, out var ground)) return false;
                point.y = ground.point.y + .86f;
            }
            transform.position = point;
            return true;
        }

        private static float HorizontalDistanceSquared(Vector3 first, Vector3 second)
        {
            var delta = first - second;
            return delta.x * delta.x + delta.z * delta.z;
        }

        private void SetPresence(bool active)
        {
            if (visible == active) return;
            visible = active;
            foreach (var renderer in visuals) renderer.enabled = active;
            foreach (var collider in colliders) collider.enabled = active;
        }

        internal static string ClueLabel(MissionClue kind) => kind switch
        {
            MissionClue.IceBridge => "cầu băng",
            MissionClue.Light => "ánh lửa",
            MissionClue.Smoke => "khói",
            MissionClue.Scent => "mùi thức ăn",
            _ => "dấu chân"
        };
    }
}
