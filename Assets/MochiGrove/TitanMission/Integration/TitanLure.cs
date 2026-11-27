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
        private static readonly int Idle = Animator.StringToHash("Idle");
        private static readonly int Walk = Animator.StringToHash("Walk");
        private static readonly int Punch = Animator.StringToHash("Punch");
        private static readonly int Death = Animator.StringToHash("Death");
        private int previousAnimation;
        private double nextTracks;
        private ForestPilotContent forest;
        private Vector3 detourGoal;
        private Vector3 detourPoint;
        private bool hasDetour;
        private double nextDetour;
        public bool Blocked { get; private set; }
        internal string Activity { get; private set; }

        internal void Step(MissionSession session, Vector3 player, float delta, TitanV004Field field, ForestPilotContent pilot = null)
        {
            var state = session.Data;
            forest = pilot;
            var previous = state.titan;
            Blocked = false;
            if (session.Tuning.sandbox && state.titanHp <= 0) Activity = "Đã gục";
            else if (session.Expedition != null && !session.Tuning.sandbox && state.clock < state.expedition.titanRestUntil)
            {
                session.Expedition.TitanRested(delta);
                Activity = "Đang nghỉ";
            }
            else if (session.IsField && state.stage is MissionStage.Campaign or MissionStage.ReturnToKingdom)
            {
                if (state.sandbox != null)
                {
                    if (!Pursue(session, player, delta, field)) Forage(session, delta, field);
                }
                else if (session.TryEggPosition(out Vector3 bait)) FollowAuthoredBait(session, bait, player, delta, field);
            }
            transform.position = state.titan;
            if (sandboxAnimator && state.sandbox != null)
            {
                int animation = state.titanHp <= 0 ? Death : state.sandbox.titanStrikeAt >= 0 ? Punch :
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
                behavior.titanStrikeAt = -1;
                return false;
            }
            if (behavior.titanHasScent) behavior.titanSearchUntil += dt;
            Activity = behavior.titanStrikeAt >= 0 ? "Đang vung đòn" : "Đang truy đuổi";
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
                Activity = carrying ? "Mang trứng về ổ" : "Ở gần ổ";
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
                    Activity = "Đã lấy trứng";
                    return;
                }
                Activity = "Đang lần theo dấu trứng";
                Blocked = !AdvanceSeeking(session, egg, dt, field);
                if (!Blocked) return;
            }
            else if (memory.titanHasScent && state.clock < memory.titanSearchUntil &&
                Flat(memory.titanLastScent - from).sqrMagnitude > 2.25f)
            {
                Activity = "Kiểm tra dấu cuối";
                Blocked = !AdvanceSeeking(session, memory.titanLastScent, dt, field);
                if (!Blocked) return;
            }
            else memory.titanHasScent = false;

            Activity = "Đang tìm trứng";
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
            if (forest && forest.Active)
            {
                if (hasDetour)
                {
                    if (Flat(target - detourGoal).sqrMagnitude > 16 || Flat(detourPoint - from).sqrMagnitude < 1)
                        hasDetour = false;
                    else if (TryMove(session, detourPoint, delta, field)) return true;
                    else hasDetour = false;
                }
                if (TryMove(session, target, delta, field)) return true;
                if (session.Data.clock < nextDetour) return false;
                nextDetour = session.Data.clock + .3;
                Vector3 ahead = Flat(target - from).normalized;
                for (int i = 0; i < 8; ++i)
                {
                    float angle = (35 + (i / 2) * 24) * (i % 2 == 0 ? 1 : -1);
                    Vector3 tangent = Quaternion.Euler(0, angle, 0) * ahead;
                    var point = from + tangent * (i < 4 ? 5 : 8);
                    if (!field.CanTraverse(from, point) || Physics.SphereCast(from + Vector3.up * 2.5f, 1.5f,
                        tangent, out _, Vector3.Distance(from, point), blockers, QueryTriggerInteraction.Ignore)) continue;
                    detourPoint = point;
                    detourGoal = target;
                    hasDetour = true;
                    return TryMove(session, point, delta, field);
                }
                return false;
            }
            if (TryMove(session, target, delta, field)) return true;
            Vector3 forward = Flat(target - from).normalized;
            return TryMove(session, from + Quaternion.Euler(0, 50, 0) * forward, delta, field) ||
                TryMove(session, from + Quaternion.Euler(0, -50, 0) * forward, delta, field);
        }

        private bool TryMove(MissionSession session, Vector3 target, float delta, TitanV004Field field)
        {
            var state = session.Data;
            Vector3 direction = Flat(target - state.titan);
            Vector3 motion = Vector3.ClampMagnitude(direction, session.Tuning.titanSpeed * delta);
            if (motion.sqrMagnitude < .000001f) return false;
            Vector3 destination = state.titan + motion;
            bool riverBlocked = field ? !field.TryTitanStep(state.titan, destination, out destination) :
                !state.riverFrozen && destination.z >= riverPass.position.z && state.titan.z < riverPass.position.z + .5f;
            if (riverBlocked) return false;
            var source = state.titan + Vector3.up * 2.5f;
            if (Physics.SphereCast(source, 1.5f, motion.normalized, out var hit, motion.magnitude + .12f,
                    blockers, QueryTriggerInteraction.Ignore))
            {
                if (!forest || !forest.Active ||
                    !hit.collider.TryGetComponent<ForestPilotTree>(out var tree) || !tree.TryFall(motion, field) ||
                    Physics.SphereCast(source, 1.5f, motion.normalized, out _, motion.magnitude + .12f,
                        blockers, QueryTriggerInteraction.Ignore)) return false;
            }
            transform.rotation = Quaternion.LookRotation(direction);
            session.SetTitan(destination, !field && destination.z >= wallBoundary.position.z);
            if (!session.Tuning.sandbox) session.Expedition?.TitanMoved(delta, state.clock);
            if (state.clock >= nextTracks)
            {
                session.Signal(MissionClue.Tracks, destination, 12);
                nextTracks = state.clock + 2;
            }
            return true;
        }

        private static Vector3 Flat(Vector3 value) => new Vector3(value.x, 0, value.z);
    }
}
