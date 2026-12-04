using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using MochiGrove.TitanMission.Runtime;
using Unity.Profiling;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed class TitanLure : MonoBehaviour
    {
        [SerializeField] private LayerMask blockers;
        [SerializeField] private Animator sandboxAnimator;
        [SerializeField, Min(0)] private float contactImpulse = 150;
        internal static readonly ProfilerMarker StepMarker = new("MochiGrove.TitanMission.TheBlue.Step");
        private static readonly AgentId TraceSource = new("the-blue");
        private static readonly int Idle = Animator.StringToHash("Idle");
        private static readonly int Walk = Animator.StringToHash("Walk");
        private static readonly int Punch = Animator.StringToHash("Punch");
        private static readonly int Death = Animator.StringToHash("Death");
        private int previousAnimation;
        private double nextTracks;
        private MissionNavigation navigator;
        private ElementalActorState elemental;
        private Vector3 windVelocity;
        internal TimedAction Strike { get; } = new(new ActionCoordinator(), ActionKind.Melee);
        public bool Blocked { get; private set; }
        internal string Activity { get; private set; }

        internal bool BeginTelegraphedStrike(ActionTiming timing)
        {
            if (!Strike.TryBegin(timing)) return false;
            Activity = "Winding up";
            if (sandboxAnimator)
            {
                sandboxAnimator.CrossFadeInFixedTime(Punch, .12f, 0, 0);
                previousAnimation = Punch;
            }
            return true;
        }

        internal void BindCreatureThermal(TitanSandbox sandbox)
        {
            if (!TryGetComponent(out elemental)) elemental = gameObject.AddComponent<ElementalActorState>();
            elemental.Configure(.15f, 3.2f, 1.5f, 2f);
            sandbox.BindCreatureThermal(elemental);
        }

        internal void Step(MissionSession session, Vector3 player, float delta, MissionField field,
            Vector3? destination, bool freshScent, SandboxWind wind)
        {
            using var stepSample = StepMarker.Auto();
            elemental.Step(delta);
            float pace = elemental.SpeedMultiplier;
            float effectiveDelta = delta * pace;
            var state = session.Data;
            var previous = state.titan;
            Blocked = false;
            if (state.titanHp <= 0) Activity = "Defeated";
            else if (session.IsField)
            {
                if (elemental.IsAlerted && !state.sandbox.titanPursuing &&
                    Vector3.Distance(player, state.titan) <= session.Tuning.sandboxPursuitRange * .75f)
                    state.sandbox.titanPursuing = true;
                if (!Pursue(session, player, effectiveDelta, field)) Forage(session, effectiveDelta, field, destination, freshScent);
            }
            transform.position = state.titan;
            if (state.titanHp > 0 && session.IsField &&
                wind.Slide(transform, wind.Tuning.TitanBody, 2, 1, delta, ref windVelocity, out var downwind, heavy: true))
            {
                session.SetTitan(downwind, state.atWall);
                transform.position = downwind;
            }
            if (sandboxAnimator)
            {
                int animation = state.titanHp <= 0 ? Death : Strike.Phase is ActionPhase.Windup or ActionPhase.Active ? Punch :
                    (state.titan - previous).sqrMagnitude > .00001f ? Walk : Idle;
                if (animation != previousAnimation)
                {
                    sandboxAnimator.CrossFadeInFixedTime(animation, .12f, 0);
                    previousAnimation = animation;
                }
            }
        }

        private bool Pursue(MissionSession session, Vector3 player, float dt, MissionField field)
        {
            var state = session.Data;
            var behavior = state.sandbox;
            if (!behavior.titanPursuing) return false;
            float distance = Vector3.Distance(player, state.titan);
            if (distance > session.Tuning.sandboxPursuitRange)
            {
                behavior.titanPursuing = false;
                Strike.Cancel();
                return false;
            }
            if (behavior.titanHasScent) behavior.titanSearchUntil += dt;
            if (Strike.IsRunning)
            {
                Activity = Strike.Phase switch
                {
                    ActionPhase.Windup => "Winding up",
                    ActionPhase.Recovery => "Recovering",
                    _ => "Swinging strike"
                };
                return true;
            }
            Activity = "Pursuing";
            Vector3 offset = Flat(player - state.titan);
            if (offset.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(offset);
            if (distance > session.Tuning.sandboxStrikeRange * .85f)
                Blocked = !AdvanceSeeking(session, player, dt, field);
            return true;
        }

        private void Forage(MissionSession session, float dt, MissionField field, Vector3? destination, bool freshScent)
        {
            var state = session.Data;
            var memory = state.sandbox;
            Vector3 from = state.titan;
            if (memory.eggOwner is SandboxEggOwner.TheBlue or SandboxEggOwner.Nest)
            {
                Vector3 home = destination ?? session.Tuning.sandboxNest;
                bool carrying = memory.eggOwner == SandboxEggOwner.TheBlue;
                Activity = carrying ? "Carrying egg to nest" :
                    session.TitanRestingAtNest ? "Resting at nest" : "Guarding egg";
                if (Flat(home - from).sqrMagnitude <= 1)
                {
                    if (carrying)
                    {
                        session.ReturnEggToNest();
                    }
                }
                else if (carrying) Blocked = !AdvanceSeeking(session, home, dt, field);
                return;
            }

            if (freshScent && session.TryEggPosition(out Vector3 egg))
            {
                memory.titanHasScent = true;
                memory.titanLastScent = egg;
                memory.titanSearchUntil = state.clock + session.Tuning.sandboxSearchSeconds;
                if (Flat(egg - from).sqrMagnitude <= .81f)
                {
                    memory.eggOwner = SandboxEggOwner.TheBlue;
                    memory.titanHasDestination = false;
                    Activity = "Retrieved egg";
                    return;
                }
                Activity = "Tracking egg scent";
                Blocked = !destination.HasValue || !AdvanceSeeking(session, destination.Value, dt, field);
                if (!Blocked) return;
            }
            else if (destination.HasValue && Flat(destination.Value - from).sqrMagnitude > 2.25f)
            {
                Activity = "Checking last scent";
                Blocked = !AdvanceSeeking(session, destination.Value, dt, field);
                if (!Blocked) return;
            }
            else memory.titanHasScent = false;

            Activity = "Searching for egg";
            if (!memory.titanHasDestination || Flat(memory.titanDestination - from).sqrMagnitude < 2.25f)
            {
                memory.titanHasDestination = false;
                for (int i = 0; i < 10; i++)
                {
                    memory.titanSearchLeg = (memory.titanSearchLeg + 1) % 360;
                    float angle = memory.titanSearchLeg * 137.508f;
                    Vector3 direction = Quaternion.Euler(0, angle, 0) * Vector3.forward;
                    Vector3 candidate = from + direction * 12;
                    if (!field.CanTraverseTitan(from, candidate)) continue;
                    memory.titanDestination = candidate;
                    memory.titanHasDestination = true;
                    break;
                }
            }
            if (!memory.titanHasDestination) return;
            Blocked = !TryMove(session, memory.titanDestination, dt, field);
            if (Blocked) memory.titanHasDestination = false;
        }

        private bool AdvanceSeeking(MissionSession session, Vector3 target, float delta, MissionField field)
        {
            Vector3 from = session.Data.titan;
            if (field.HasThermalCrossing)
            {
                if (TryMove(session, target, delta, field, requireTopple: true)) return true;
                navigator ??= field.CreateNavigation(blockers, true, 1.35f);
                if (!navigator.Advance(from, target, session.Data.clock, session.Tuning.titanSpeed * delta, out var next))
                    return false;
                MoveTo(session, from, next);
                return true;
            }
            if (TryMove(session, target, delta, field)) return true;
            Vector3 forward = Flat(target - from).normalized;
            return TryMove(session, from + Quaternion.Euler(0, 50, 0) * forward, delta, field) ||
                TryMove(session, from + Quaternion.Euler(0, -50, 0) * forward, delta, field);
        }

        private bool TryMove(MissionSession session, Vector3 target, float delta, MissionField field, bool requireTopple = false)
        {
            var state = session.Data;
            Vector3 direction = Flat(target - state.titan);
            Vector3 motion = Vector3.ClampMagnitude(direction, session.Tuning.titanSpeed * delta);
            if (motion.sqrMagnitude < .000001f) return false;
            Vector3 destination = state.titan + motion;
            if (!field.TryTitanStep(state.titan, destination, out destination)) return false;
            Vector3 sweepOrigin = state.titan + Vector3.up * 2.5f;
            Vector3 heading = motion.normalized;
            float distance = motion.magnitude + .12f;
            if (Physics.SphereCast(sweepOrigin, 1.5f, heading, out var hit, distance, blockers,
                QueryTriggerInteraction.Ignore))
            {
                if (!hit.collider.TryGetComponent<ToppleableObject>(out var obstacle) ||
                    !obstacle.TryTopple(heading * contactImpulse, field.DryGroundForFall, blockers)) return false;
                field.ObstacleChanged();
                session.Signal(MissionClue.Sound, obstacle.transform.position, 32, 6, TraceSource, continuous: false);
                if (Physics.SphereCast(sweepOrigin, 1.5f, heading, out _, distance, blockers, QueryTriggerInteraction.Ignore))
                    return false;
                if (field.HasThermalCrossing && !field.TryNavigationStep(state.titan, destination, true, 1.35f, blockers, out destination))
                    return false;
            }
            else if (requireTopple) return false;
            MoveTo(session, state.titan, destination);
            return true;
        }

        private void MoveTo(MissionSession session, Vector3 origin, Vector3 destination)
        {
            Vector3 forward = Flat(destination - origin);
            if (forward.sqrMagnitude > .000001f) transform.rotation = Quaternion.LookRotation(forward);
            session.SetTitan(destination, false);
            double now = session.Data.clock;
            if (now >= nextTracks)
            {
                session.Signal(MissionClue.Tracks, destination, 12, 0, TraceSource, continuous: false);
                nextTracks = now + 2;
            }
        }

        private static Vector3 Flat(Vector3 value) => new Vector3(value.x, 0, value.z);
    }
}
