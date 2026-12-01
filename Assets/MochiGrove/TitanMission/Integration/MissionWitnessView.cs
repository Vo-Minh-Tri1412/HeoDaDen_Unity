using System;
using System.Collections.Generic;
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
        private double nextScan;
        internal ReactionMemory Memory { get; private set; } = new();
        private double investigateUntil;
        private Vector3 suspicion;
        private Quaternion postRotation;
        private FieldNavigator navigator;
        private Predicate<MissionSignal> acceptsStimulus;
        internal GuardObjective Objective { get; private set; }
        internal bool HasLiveInvestigation(double now) => now < investigateUntil;
        internal event Action<MissionWitnessView, MissionSignal> Perceived;
        private readonly List<MissionSignal> receivedClues = new();
        private Renderer[] visuals;
        private Collider[] colliders;
        private ElementalActorState elemental;
        private bool visible = true;

        public string Identity => witnessId;
        public bool Presence => visible;
        internal bool CanInvestigate(MissionSession session) => visible && field && route != null &&
            route.Military && session.Fact(witnessId).seenAt < 0 && session.Fact(witnessId).diedAt < 0;
        internal bool SeesObject(ReactionTarget target) =>
            sensor.Sample(eyes, target, reaction.SightRange * .6f * (field && target ? field.VisibilityAt(target.transform.position) : 1),
                reaction.FieldOfView, occlusionMask).Visible;
        internal void Investigate(Vector3 point, double now, ClueOrigin origin, string reporter = null)
        {
            if (!Memory.RecordClue(point, now, origin, reporter)) return;
            suspicion = point;
            investigateUntil = now + 6;
        }

        internal void Bind(MissionSession session, WitnessSchedule plan, TitanV004Field v004)
        {
            if (!eyes || !reaction || plan.id != witnessId) throw new InvalidOperationException("Invalid witness binding.");
            route = plan;
            Memory = new ReactionMemory();
            receivedClues.Clear();
            nextScan = investigateUntil = 0;
            field = v004;
            acceptsStimulus = signal => !receivedClues.Contains(signal);
            navigator = v004 ? new FieldNavigator(v004, occlusionMask, false, .28f) : null;
            postRotation = transform.rotation;
            combat = GetComponent<MissionCombatTarget>();
            if (combat) combat.Bind(session);
            if (!TryGetComponent(out elemental)) elemental = gameObject.AddComponent<ElementalActorState>();
            elemental.Configure(.65f, .9f, .6f, 4f);
            visuals = GetComponentsInChildren<Renderer>(true);
            colliders = GetComponentsInChildren<Collider>(true);
        }

        internal string Step(MissionSession session, ReactionTarget target)
        {
            var state = session.Data;
            var fact = session.Fact(witnessId);
            bool present = session.IsField && fact.diedAt < 0 && fact.reportedAt < 0;
            if (present && elemental != null)
            {
                elemental.Step((float)MochiGrove.Gameplay.Runtime.Timing.SimulationClock.StepSeconds);
                if (elemental.IsAlerted && field && route.Military && fact.seenAt < 0)
                    Investigate(elemental.LastStimulusPoint, state.clock, ClueOrigin.Perceived);
                Vector3 push = elemental.ConsumeDisplacement((float)MochiGrove.Gameplay.Runtime.Timing.SimulationClock.StepSeconds);
                if (push.sqrMagnitude > .0001f && field &&
                    field.TryNavigationStep(transform.position, transform.position + push, false, .28f, occlusionMask, out var pushed))
                    transform.position = pushed + Vector3.up * .86f;
            }
            float pace = elemental != null ? elemental.SpeedMultiplier : 1f;
            bool reporting = present && state.sandbox != null && field && fact.seenAt >= 0 &&
                state.clock >= fact.seenAt + route.reactionDelay && route.role != WitnessRole.WallPublic;
            bool investigating = present && !reporting && state.sandbox != null && field && route.Military &&
                fact.seenAt < 0 && state.clock < investigateUntil && field.World.IsReadyAt(transform.position);
            Objective = reporting ? GuardObjective.Report : investigating ? GuardObjective.Investigate : GuardObjective.Patrol;
            if (reporting) present = ReturnToReport(session, fact, pace);
            else if (investigating) MoveToward(suspicion, state.clock, .045f * pace);
            else if (present && route.role != WitnessRole.WallPublic)
            {
                present = MoveAlongSchedule(session, fact);
                transform.rotation = postRotation;
            }
            if (present && state.sandbox != null && field) present = field.World.IsReadyAt(transform.position);
            SetPresence(present);
            if (!present || state.clock < nextScan)
            {
                if (!present && (Memory.Visible || Memory.HasLastSeen || Memory.HasClue)) Memory.Observe(default, state.clock, reaction);
                return null;
            }
            nextScan = state.clock + reaction.ScanInterval;
            float rangeForSight = reaction.SightRange * (route.Military && session.SearchActive ? session.Tuning.searchSightMultiplier : 1);
            rangeForSight *= session.LocalVisibility(state.titan) * (field ? field.VisibilityAt(state.titan) : 1);
            bool atPost = !field || HorizontalDistanceSquared(transform.position, route.post) <= .35f * .35f;
            var sight = atPost || investigating ? sensor.Sample(eyes, target, rangeForSight, reaction.FieldOfView, occlusionMask) : default;
            Memory.Observe(sight, state.clock, reaction);
            if (Memory.ConfirmedIdentity != null && fact.seenAt < 0) session.Witness(witnessId);

            for (int i = receivedClues.Count - 1; i >= 0; --i)
                if (receivedClues[i].expires <= state.clock) receivedClues.RemoveAt(i);
            var signal = FieldStimulus.Strongest(session, field, eyes.position, occlusionMask, acceptsStimulus);
            if (signal == null) return null;
            receivedClues.Add(signal);
            if (state.sandbox != null && atPost && route.Military && fact.seenAt < 0 &&
                (signal.kind == MissionClue.Light || signal.kind == MissionClue.Smoke || signal.kind == MissionClue.Sound))
            {
                Investigate(signal.position, state.clock, ClueOrigin.Perceived);
                Perceived?.Invoke(this, signal);
            }
            else if (!HasLiveInvestigation(state.clock)) Memory.RecordClue(signal.position, state.clock, ClueOrigin.Perceived);
            return $"{route.label} noticed {ClueLabel(signal.kind)}.";
        }

        private void MoveToward(Vector3 destination, double now, float distance)
        {
            if (!field.TrySurface(transform.position, out var support) ||
                !navigator.Advance(support.point, destination, now, distance, out var grounded)) return;
            Vector3 heading = grounded - transform.position;
            heading.y = 0;
            if (heading.sqrMagnitude <= .000001f) return;
            transform.SetPositionAndRotation(grounded + Vector3.up * .86f, Quaternion.LookRotation(heading));
        }

        private bool ReturnToReport(MissionSession session, WitnessFact fact, float pace = 1f)
        {
            if (!field.World.IsReadyAt(transform.position)) return false;
            if (HorizontalDistanceSquared(transform.position, route.home) <= .36f)
            {
                session.Arrived(witnessId);
                session.Report(witnessId);
                return false;
            }
            if (route.Military && HorizontalDistanceSquared(transform.position, route.post) >
                HorizontalDistanceSquared(route.post, route.home) * .3025f)
                session.Escape(witnessId);
            double now = session.Data.clock;
            float speed = Mathf.Clamp(Vector3.Distance(route.post, route.home) / route.transit, 2.7f, 8) * pace;
            MoveToward(route.home, now, speed / 60);
            return true;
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
                if (field.HasThermalCrossing && !field.AllowsPlayer(point)) return false;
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
            MissionClue.IceBridge => "an ice bridge",
            MissionClue.Light => "firelight",
            MissionClue.Smoke => "rising smoke",
            MissionClue.Scent => "cooked food scent",
            MissionClue.Sound => "a loud impact",
            _ => "tracks"
        };
    }
}
