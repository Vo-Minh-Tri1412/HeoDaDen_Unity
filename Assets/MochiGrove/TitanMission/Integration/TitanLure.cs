using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed class TitanLure : MonoBehaviour
    {
        [SerializeField] private Transform riverPass;
        [SerializeField] private Transform wallBoundary;
        [SerializeField] private LayerMask blockers;
        [SerializeField] private Animator sandboxAnimator;
        [SerializeField, Min(0)] private float contactImpulse = 150;
        private static readonly int Idle = Animator.StringToHash("Idle");
        private static readonly int Walk = Animator.StringToHash("Walk");
        private static readonly int Punch = Animator.StringToHash("Punch");
        private static readonly int Death = Animator.StringToHash("Death");
        private int previousAnimation;
        private double nextTracks;
        private FieldNavigator navigator;
        private ElementalActorState elemental;
        internal TimedAction Strike { get; } = new(new ActionCoordinator(), ActionKind.Melee);
        public bool Blocked { get; private set; }
        internal string Activity { get; private set; }

        internal void Step(MissionSession session, Vector3 player, float delta, TitanV004Field field)
        {
            if (!elemental)
            {
                if (!TryGetComponent(out elemental)) elemental = gameObject.AddComponent<ElementalActorState>();
                elemental.Configure(.15f, 3.2f, 1.5f, 2f);
            }
            elemental.Step(delta);
            float pace = elemental.SpeedMultiplier;
            float effectiveDelta = delta * pace;
            var state = session.Data;
            var previous = state.titan;
            Blocked = false;
            if (session.Tuning.sandbox && state.titanHp <= 0) Activity = "Defeated";
            else if (session.Expedition != null && !session.Tuning.sandbox && state.clock < state.expedition.titanRestUntil)
            {
                session.Expedition.TitanRested(delta);
                Activity = "Resting";
            }
            else if (session.IsField && state.stage is MissionStage.Campaign or MissionStage.ReturnToKingdom)
            {
                if (state.sandbox != null)
                {
                    if (elemental.IsAlerted && !state.sandbox.titanPursuing &&
                        Vector3.Distance(player, state.titan) <= session.Tuning.sandboxPursuitRange * .75f)
                        state.sandbox.titanPursuing = true;
                    if (!Pursue(session, player, effectiveDelta, field)) Forage(session, effectiveDelta, field);
                }
                else if (session.TryEggPosition(out Vector3 bait)) FollowAuthoredBait(session, bait, player, effectiveDelta, field);
            }
            transform.position = state.titan;
            if (sandboxAnimator && state.sandbox != null)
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

        private void FollowAuthoredBait(MissionSession session, Vector3 bait, Vector3 player, float dt, TitanV004Field field)
        {
            Vector3 from = session.Data.titan;
            float distance = Flat(bait - from).sqrMagnitude;
            float range = session.Tuning.lureRange * (session.Expedition?.Attraction ?? 1);
            if (distance <= .64f && session.Expedition?.Scent > .02f) session.EatEgg(true);
            if (distance > .64f && distance <= range * range && Vector3.Distance(player, from) >= session.Tuning.safeDistance)
                Blocked = !TryMove(session, bait, dt, field);
        }

        private bool Pursue(MissionSession session, Vector3 player, float dt, TitanV004Field field)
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
                Activity = Strike.Phase == ActionPhase.Recovery ? "Recovering" : "Swinging strike";
                return true;
            }
            Activity = "Pursuing";
            Vector3 offset = Flat(player - state.titan);
            if (offset.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(offset);
            if (distance > session.Tuning.sandboxStrikeRange * .85f)
                Blocked = !AdvanceSeeking(session, player, dt, field);
            return true;
        }

        private void Forage(MissionSession session, float dt, TitanV004Field field)
        {
            var state = session.Data;
            var memory = state.sandbox;
            Vector3 from = state.titan;
            if (memory.eggOwner is SandboxEggOwner.TheBlue or SandboxEggOwner.Nest)
            {
                Vector3 home = session.Tuning.sandboxNest;
                bool carrying = memory.eggOwner == SandboxEggOwner.TheBlue;
                Activity = carrying ? "Carrying egg to nest" : "Near nest";
                if (Flat(home - from).sqrMagnitude <= 1)
                {
                    if (carrying)
                    {
                        memory.eggOwner = SandboxEggOwner.Nest;
                        memory.eggPosition = home;
                        memory.titanHasScent = memory.titanHasDestination = false;
                    }
                }
                else if (carrying) Blocked = !AdvanceSeeking(session, home, dt, field);
                return;
            }

            float range = session.Tuning.lureRange * session.Expedition.Scent;
            if (session.TryEggPosition(out Vector3 egg) && range > 0 && Flat(egg - from).sqrMagnitude <= range * range)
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
                Blocked = !AdvanceSeeking(session, egg, dt, field);
                if (!Blocked) return;
            }
            else if (memory.titanHasScent && state.clock < memory.titanSearchUntil &&
                Flat(memory.titanLastScent - from).sqrMagnitude > 2.25f)
            {
                Activity = "Checking last scent";
                Blocked = !AdvanceSeeking(session, memory.titanLastScent, dt, field);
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
                    if (!field.CanTraverse(from, candidate)) continue;
                    memory.titanDestination = candidate;
                    memory.titanHasDestination = true;
                    break;
                }
            }
            if (!memory.titanHasDestination) return;
            Blocked = !TryMove(session, memory.titanDestination, dt, field);
            if (Blocked) memory.titanHasDestination = false;
        }

        private bool AdvanceSeeking(MissionSession session, Vector3 target, float delta, TitanV004Field field)
        {
            Vector3 from = session.Data.titan;
            if (field.HasThermalCrossing)
            {
                if (TryMove(session, target, delta, field, requireTopple: true)) return true;
                navigator ??= new FieldNavigator(field, blockers, true, 1.35f);
                if (!navigator.Advance(from, target, session.Data.clock, session.Tuning.titanSpeed * delta, out var next))
                    return false;
                MoveTo(session, from, next, delta, field);
                return true;
            }
            if (TryMove(session, target, delta, field)) return true;
            Vector3 forward = Flat(target - from).normalized;
            return TryMove(session, from + Quaternion.Euler(0, 50, 0) * forward, delta, field) ||
                TryMove(session, from + Quaternion.Euler(0, -50, 0) * forward, delta, field);
        }

        private bool TryMove(MissionSession session, Vector3 target, float delta, TitanV004Field field, bool requireTopple = false)
        {
            var state = session.Data;
            Vector3 direction = Flat(target - state.titan);
            Vector3 motion = Vector3.ClampMagnitude(direction, session.Tuning.titanSpeed * delta);
            if (motion.sqrMagnitude < .000001f) return false;
            Vector3 destination = state.titan + motion;
            bool riverBlocked = field ? !field.TryTitanStep(state.titan, destination, out destination) :
                !state.riverFrozen && destination.z >= riverPass.position.z && state.titan.z < riverPass.position.z + .5f;
            if (riverBlocked) return false;
            Vector3 sweepOrigin = state.titan + Vector3.up * 2.5f;
            Vector3 heading = motion.normalized;
            float distance = motion.magnitude + .12f;
            if (Physics.SphereCast(sweepOrigin, 1.5f, heading, out var hit, distance, blockers,
                QueryTriggerInteraction.Ignore))
            {
                if (!field || !hit.collider.TryGetComponent<ToppleableObject>(out var obstacle) ||
                    !obstacle.TryTopple(heading * contactImpulse, field.DryGroundForFall, blockers)) return false;
                field.ObstacleChanged();
                session.Signal(MissionClue.Sound, obstacle.transform.position, 32, 6);
                if (Physics.SphereCast(sweepOrigin, 1.5f, heading, out _, distance, blockers, QueryTriggerInteraction.Ignore))
                    return false;
                if (field.HasThermalCrossing && !field.TryNavigationStep(state.titan, destination, true, 1.35f, blockers, out destination))
                    return false;
            }
            else if (requireTopple) return false;
            MoveTo(session, state.titan, destination, delta, field);
            return true;
        }

        private void MoveTo(MissionSession session, Vector3 origin, Vector3 destination, float delta, TitanV004Field field)
        {
            Vector3 forward = Flat(destination - origin);
            if (forward.sqrMagnitude > .000001f) transform.rotation = Quaternion.LookRotation(forward);
            session.SetTitan(destination, !field && destination.z >= wallBoundary.position.z);
            double now = session.Data.clock;
            if (!session.Tuning.sandbox) session.Expedition?.TitanMoved(delta, now);
            if (now >= nextTracks)
            {
                session.Signal(MissionClue.Tracks, destination, 12);
                nextTracks = now + 2;
            }
        }

        private static Vector3 Flat(Vector3 value) => new Vector3(value.x, 0, value.z);
    }
}
