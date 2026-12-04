using System;
using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.NpcReaction.Runtime;
using MochiGrove.TitanMission.Runtime;
using Unity.Profiling;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed class MissionWitnessView : MonoBehaviour
    {
        [SerializeField] private Transform eyes;
        [SerializeField] private ReactionProfile reaction;
        [SerializeField] private LayerMask occlusionMask;
        [SerializeField] private string witnessId;
        internal static readonly ProfilerMarker StepMarker = new("MochiGrove.TitanMission.Witness.Step");
        internal static readonly ProfilerMarker ScanMarker = new("MochiGrove.TitanMission.Witness.Scan");
        private MissionCombatTarget combat;
        private WitnessSchedule route;
        private MissionField field;
        private SandboxInformation information;
        private Func<MissionWitnessView, bool, bool> stepRoutine;
        private double nextScan;
        private AgentAppraisal appraisal;
        private AgentId observer;
        private string region;
        private Quaternion postRotation;
        private MissionNavigation navigator;
        internal GuardObjective Objective { get; private set; }
        internal bool HasLiveInvestigation(double now) => appraisal.TryGetInvestigation(observer, ToTick(now), out _);
        private Renderer[] visuals;
        private Collider[] colliders;
        private ElementalActorState elemental;
        private SandboxWind wind;
        private Vector3 windVelocity;
        private Vector3 windRouteOffset;
        private bool visible = true;

        public string Identity => witnessId;
        public bool Presence => visible;
        internal WitnessRole Role => route.role;
        internal WitnessSchedule Route => route;
        internal Transform Eyes => eyes;
        internal ReactionProfile ReactionProfile => reaction;
        internal LayerMask OcclusionMask => occlusionMask;
        internal bool AtPost => HorizontalDistanceSquared(transform.position, route.post) <= .35f * .35f;
        internal int ScanIntervalTicks => Mathf.CeilToInt(reaction.ScanInterval * SimulationClock.TicksPerSecond);
        internal long NextPlayerAttack { get; set; }
        internal ActionCoordinator ActionGate { get; } = new();
        internal bool SpokenToPlayer { get; set; }
        internal AppraisalDecision PlayerDecision { get; set; }
        internal string PlayerSightTrack { get; set; }
        internal AgentPhysicalState Physical { get; set; }
        private bool Incapacitated => Physical != null &&
            (Physical.wakeAt >= 0 || Physical.bound || !string.IsNullOrEmpty(Physical.carrier));
        internal bool CanInvestigate(MissionSession session) => visible && field != null && route != null &&
            route.Military && session.Fact(witnessId).seenAt < 0 && session.Fact(witnessId).diedAt < 0;
        internal bool CanReactToPlayer(MissionSession session) => !Incapacitated && CanReactPhysically(session);

        internal bool CanReactPhysically(MissionSession session) => visible && route.role != WitnessRole.WallPublic &&
            session.IsField && session.Fact(witnessId).diedAt < 0 && field != null;

        internal Vector3 ContactPoint(string part) => part switch
        {
            "head" => eyes.position,
            "neck" => eyes.position - transform.up * .25f,
            "hand" => transform.TransformPoint(new Vector3(.32f, .05f, .05f)),
            _ => transform.position
        };
        internal Vector3 PostFacing => postRotation * Vector3.forward;

        internal bool CanObserve(MissionSession session) =>
            visible && !Incapacitated && session.IsField && session.Fact(witnessId).diedAt < 0;

        internal bool TryBeginScan(MissionSession session)
        {
            if (!CanObserve(session) || session.Data.clock < nextScan) return false;
            nextScan = session.Data.clock + reaction.ScanInterval;
            return true;
        }

        internal void ReactToPlayer(Vector3 destination, double now, float speed)
        {
            if (Objective != GuardObjective.Report && field.StreamAt(transform.position) == FieldReadiness.Ready)
                MoveToward(destination, now, speed * (float)MochiGrove.Gameplay.Runtime.Timing.SimulationClock.StepSeconds);
        }
        internal void Investigate(Vector3 point, double now, string reporter = null)
        {
            long tick = ToTick(now);
            var source = reporter == null ? observer : new AgentId(reporter);
            appraisal.Investigate(observer, new AgentEvidence($"clue:{source}:{tick}", AgentEvidenceKind.IndirectClue,
                "local-disturbance", source, default, new AgentWorldPoint(region, point), 0,
                reporter == null ? StimulusChannel.Sight : StimulusChannel.Hearing, 1, tick,
                tick + 6L * SimulationClock.TicksPerSecond));
        }

        private static long ToTick(double seconds) => (long)Math.Round(seconds * SimulationClock.TicksPerSecond);

        internal void Bind(MissionSession session, WitnessSchedule plan, MissionField missionField, AgentAppraisal agentAppraisal, TitanSandbox sandbox)
        {
            if (!eyes || !reaction || plan.id != witnessId) throw new InvalidOperationException("Invalid witness binding.");
            route = plan;
            appraisal = agentAppraisal;
            observer = new AgentId(witnessId);
            region = session.TraceRegion;
            nextScan = 0;
            field = missionField;
            navigator = field?.CreateNavigation(occlusionMask, false, .28f);
            postRotation = transform.rotation;
            combat = GetComponent<MissionCombatTarget>();
            if (combat) combat.Bind(session);
            if (!TryGetComponent(out elemental)) elemental = gameObject.AddComponent<ElementalActorState>();
            elemental.Configure(.65f, .9f, .6f, 4f);
            sandbox.BindCreatureThermal(elemental);
            visuals = GetComponentsInChildren<Renderer>(true);
            colliders = GetComponentsInChildren<Collider>(true);
        }

        internal void BindInformation(SandboxInformation value) => information = value;
        internal void BindRoutine(Func<MissionWitnessView, bool, bool> value) => stepRoutine = value;
        internal void BindWind(SandboxWind value) => wind = value;

        internal void Step(MissionSession session)
        {
            using var stepSample = StepMarker.Auto();
            var state = session.Data;
            var fact = session.Fact(witnessId);
            if (fact.diedAt >= 0)
            {
                stepRoutine?.Invoke(this, true);
                PresentBody(fact);
                return;
            }
            bool present = session.ShowingField && fact.reportedAt < 0;
            if (Incapacitated)
            {
                stepRoutine?.Invoke(this, true);
                SetPresence(present && field.StreamAt(transform.position) == FieldReadiness.Ready);
                transform.rotation = postRotation * Quaternion.Euler(0, 0, 82);
                return;
            }
            if (present && elemental != null)
            {
                elemental.Step((float)MochiGrove.Gameplay.Runtime.Timing.SimulationClock.StepSeconds);
                if (elemental.IsAlerted && field != null && route.Military && fact.seenAt < 0)
                    Investigate(elemental.LastStimulusPoint, state.clock);
                Vector3 push = elemental.ConsumeDisplacement((float)MochiGrove.Gameplay.Runtime.Timing.SimulationClock.StepSeconds);
                if (push.sqrMagnitude > .0001f && field != null &&
                    field.TryNavigationStep(transform.position, transform.position + push, false, .28f, occlusionMask, out var pushed))
                    transform.position = pushed + Vector3.up * .86f;
            }
            float pace = elemental != null ? elemental.SpeedMultiplier : 1f;
            bool reportingTitan = fact.seenAt >= 0 && state.clock >= fact.seenAt + route.reactionDelay;
            bool reporting = session.IsField && present && state.sandbox != null && field != null &&
                (reportingTitan || information?.HasBodyReport(witnessId) == true) && route.role != WitnessRole.WallPublic;
            bool hasClue = appraisal.TryGetInvestigation(observer, ToTick(state.clock), out var clue);
            bool investigating = present && !reporting && state.sandbox != null && field != null && route.Military &&
                fact.seenAt < 0 && hasClue && field.StreamAt(transform.position) == FieldReadiness.Ready;
            Objective = reporting ? GuardObjective.Report : investigating ? GuardObjective.Investigate : GuardObjective.Patrol;
            bool? onRoute = stepRoutine?.Invoke(this, !present || reporting || investigating || followingPlayerIntent);
            if (reporting) present = ReturnToReport(session, reportingTitan, pace);
            else if (investigating) MoveToward(clue.Location.Position, state.clock, .045f * pace);
            else if (present && route.role != WitnessRole.WallPublic && !followingPlayerIntent)
            {
                present = onRoute ?? MoveAlongSchedule(session, fact);
                transform.rotation = postRotation;
            }
            if (present && state.sandbox != null && field != null) present = field.StreamAt(transform.position) == FieldReadiness.Ready;
            if (present && wind != null)
            {
                // Routine positions are absolute each tick. Carry the supported displacement over that route.
                bool onSchedule = !reporting && !investigating && route.role != WitnessRole.WallPublic && !followingPlayerIntent;
                float dt = (float)SimulationClock.StepSeconds;
                var offset = onSchedule ? Vector3.MoveTowards(windRouteOffset, Vector3.zero, .6f * dt) : Vector3.zero;
                windRouteOffset = Vector3.zero;
                Vector3 routePose = transform.position;
                if (wind.Slide(transform, wind.Tuning.PersonBody, 0, .28f, dt, ref windVelocity,
                        out var downwind, routeOffset: offset))
                {
                    transform.position = downwind + Vector3.up * .86f;
                    if (onSchedule)
                        windRouteOffset = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(transform.position - routePose, Vector3.up), 1.5f);
                }
            }
            else windRouteOffset = windVelocity = Vector3.zero;
            SetPresence(present);
        }

        private bool followingPlayerIntent;

        internal void SetPlayerIntentMovement(bool value) => followingPlayerIntent = value;

        private void MoveToward(Vector3 destination, double now, float distance)
        {
            if (!field.TrySurface(transform.position, out var support) ||
                !navigator.Advance(support.point, destination, now, distance, out var grounded)) return;
            Vector3 heading = grounded - transform.position;
            heading.y = 0;
            if (heading.sqrMagnitude <= .000001f) return;
            transform.SetPositionAndRotation(grounded + Vector3.up * .86f, Quaternion.LookRotation(heading));
        }

        private bool ReturnToReport(MissionSession session, bool titan, float pace)
        {
            if (field.StreamAt(transform.position) != FieldReadiness.Ready) return false;
            if (HorizontalDistanceSquared(transform.position, route.home) <= .36f)
            {
                if (information != null)
                    return !information.DeliverAtHome(witnessId, titan) || !titan;
                session.Arrived(witnessId);
                session.Report(witnessId);
                return false;
            }
            if (titan && route.Military && HorizontalDistanceSquared(transform.position, route.post) >
                HorizontalDistanceSquared(route.post, route.home) * .3025f)
            {
                if (information == null) session.Escape(witnessId);
                else information.SecureEscape(witnessId);
            }
            double now = session.Data.clock;
            float speed = Mathf.Clamp(Vector3.Distance(route.post, route.home) / route.transit, 2.7f, 8) * pace;
            MoveToward(route.home, now, speed / 60);
            return true;
        }

        private bool MoveAlongSchedule(MissionSession session, WitnessFact fact)
        {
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
            return ProjectCampaignRoute(session);
        }

        internal bool ProjectCampaignRoute(MissionSession session)
        {
            double cycle = session.Data.clock - session.Data.campaignStarted - route.departure;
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
            if (field != null)
            {
                if (field.HasThermalCrossing && field.SupportAt(point, heavy: false) != FieldReadiness.Ready) return false;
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

        private bool lyingDown;

        /// <summary>A dead witness stays in the world as a body others can find; it no longer blocks or takes hits.</summary>
        internal void PresentBody(WitnessFact fact)
        {
            if (information != null && information.Bodies.TryGetBody(SandboxInformation.BodyId(fact.id), out var record))
            {
                bool present = record.Disposition != BodyDisposition.Destroyed;
                if (!lyingDown || visible != present)
                    foreach (var renderer in visuals) renderer.enabled = present;
                visible = present;
                if (!lyingDown)
                {
                    lyingDown = true;
                    foreach (var collider in colliders) collider.enabled = false;
                }
                if (!present) return;
                var location = record.Location.Position;
                if (record.Disposition == BodyDisposition.AtRest && field.TrySurface(location, out var surface))
                    location = surface.point + Vector3.up * .25f;
                transform.SetPositionAndRotation(location, record.Rotation);
                return;
            }
            if (lyingDown) return;
            lyingDown = true;
            visible = true;
            foreach (var renderer in visuals) renderer.enabled = true;
            foreach (var collider in colliders) collider.enabled = false;
            Vector3 point = fact.bodyPosition;
            if (field != null && field.TrySurface(point, out var ground)) point = ground.point + Vector3.up * .25f;
            transform.SetPositionAndRotation(point, Quaternion.Euler(0, transform.eulerAngles.y, 0) * Quaternion.Euler(0, 0, 90));
        }

        private void SetPresence(bool active)
        {
            if (visible == active) return;
            visible = active;
            foreach (var renderer in visuals) renderer.enabled = active;
            foreach (var collider in colliders) collider.enabled = active;
        }

        internal static string ClueLabel(MissionClue kind) => MochiGrove.Gameplay.Runtime.Localization.GameStrings.Get(kind switch
        {
            MissionClue.IceBridge => "clue.ice_bridge",
            MissionClue.Light => "clue.light",
            MissionClue.Smoke => "clue.smoke",
            MissionClue.Scent => "clue.scent",
            MissionClue.Sound => "clue.sound",
            MissionClue.Darkness => "clue.darkness",
            _ => "clue.tracks"
        });
    }
}
