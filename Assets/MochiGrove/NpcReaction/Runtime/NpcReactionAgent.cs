using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.NpcReaction.Runtime
{
    [DisallowMultipleComponent, RequireComponent(typeof(CharacterController))]
    public sealed class NpcReactionAgent : MonoBehaviour
    {
        [SerializeField] private ReactionProfile profile;
        [SerializeField] private Transform eyes, refuge;
        [SerializeField] private Transform[] patrol;
        [SerializeField] private ReactionTarget watchedTarget;
        [SerializeField] private LayerMask blockerMask;
        [SerializeField] private bool automatic = true;
        private readonly ReactionSensor sensor = new ReactionSensor();
        private readonly HashSet<string> publiclyReported = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> internallyReported = new HashSet<string>(StringComparer.Ordinal);
        private CharacterController motor;
        private ReactionNode tree;
        private Vector3 origin, destination;
        private Quaternion startingRotation;
        private bool moves, initialized;
        private int patrolIndex;
        private double nextScan, lastScan;
        public ReactionMemory Memory { get; private set; } = new ReactionMemory();
        public ReactionAction CurrentAction { get; private set; } = ReactionAction.Stand;
        public double TimeSeconds { get; private set; }
        public event Action<ReactionNotice> Notice;

        private void Awake() => motor = GetComponent<CharacterController>();

        private void Start() => Initialize();

        public void Initialize()
        {
            if (initialized) return;
            if (!profile || !eyes || !eyes.IsChildOf(transform) || !watchedTarget || !watchedTarget.IsValid() ||
                blockerMask.value == 0)
                throw new InvalidOperationException("Configure a profile, observer eyes, target and blocker mask.");
            profile.Validate();
            if (patrol != null)
                foreach (var point in patrol)
                    if (!point) throw new InvalidOperationException("Patrol contains an empty point.");
            motor = GetComponent<CharacterController>();
            origin = transform.position;
            startingRotation = transform.rotation;
            var branches = new ReactionNode[profile.Rules.Length];
            for (int i = 0; i < branches.Length; ++i)
            {
                var rule = profile.Rules[i];
                var nodes = new ReactionNode[rule.All.Length + 1];
                for (int j = 0; j < rule.All.Length; ++j)
                    nodes[j] = new ReactionConditionNode(rule.All[j]);
                nodes[nodes.Length - 1] = new ReactionActionNode(rule.Action);
                branches[i] = new ReactionSequence(nodes);
            }
            tree = new ReactionSelector(branches);
            initialized = true;
        }

        public void Watch(ReactionTarget target)
        {
            if (target && !target.IsValid()) throw new ArgumentException("Target lacks an identity or sight samples.", nameof(target));
            watchedTarget = target;
        }

        public bool Hear(ReactionClue clue, double at)
        {
            if (!initialized || !isActiveAndEnabled || !clue.IsValid || !double.IsFinite(at) || at < TimeSeconds ||
                (clue.Position - eyes.position).sqrMagnitude > clue.AudibleRange * clue.AudibleRange)
                return false;
            return Memory.RecordClue(clue.Position, at, ClueOrigin.Perceived);
        }

        public void ResetSession()
        {
            Initialize();
            Memory = new ReactionMemory();
            publiclyReported.Clear();
            internallyReported.Clear();
            TimeSeconds = nextScan = lastScan = 0;
            moves = false;
            patrolIndex = 0;
            CurrentAction = ReactionAction.Stand;
            motor.enabled = false;
            transform.SetPositionAndRotation(origin, startingRotation);
            motor.enabled = true;
        }

        private void Update() { if (automatic) Tick(Time.timeAsDouble, Time.deltaTime); }

        private void OnDisable()
        {
            moves = false;
            if (initialized)
                Memory.Observe(default, TimeSeconds, profile.RecognitionSeconds,
                    profile.SightMemorySeconds, profile.ClueMemorySeconds);
        }

        // All observers in one mission must receive the same monotonic simulation clock.
        public void Tick(double now, float delta)
        {
            if (!isActiveAndEnabled || !float.IsFinite(delta) || delta <= 0) return;
            if (!double.IsFinite(now) || now < TimeSeconds)
                throw new ArgumentOutOfRangeException(nameof(now), "Reaction time must be finite and monotonic.");
            Initialize();
            TimeSeconds = now;
            if (TimeSeconds >= nextScan)
            {
                double maxGap = Math.Max(profile.ScanInterval * 2.1, .15);
                if (TimeSeconds - lastScan > maxGap)
                    Memory.Observe(default, TimeSeconds, profile.RecognitionSeconds,
                        profile.SightMemorySeconds, profile.ClueMemorySeconds);
                nextScan = TimeSeconds + profile.ScanInterval;
                lastScan = TimeSeconds;
                Memory.Observe(sensor.Sample(eyes, watchedTarget, profile.SightRange, profile.FieldOfView, blockerMask),
                    TimeSeconds, profile.RecognitionSeconds, profile.SightMemorySeconds, profile.ClueMemorySeconds);
                if (Memory.ConfirmationThisTick) Emit(ReactionNoticeKind.VisuallyConfirmed);
                if (!isActiveAndEnabled) return;
                tree.Tick(this);
            }

            if (moves && motor.enabled)
            {
                Vector3 offset = Flat(destination - transform.position);
                Vector3 motion = Vector3.ClampMagnitude(offset, profile.MoveSpeed * delta);
                motor.Move(motion - Vector3.up * delta);
            }
        }

        internal void Choose(ReactionAction action)
        {
            CurrentAction = action;
            moves = false;
            switch (action)
            {
                case ReactionAction.PublicWarning:
                    Report(ReactionNoticeKind.PublicWarning, publiclyReported);
                    Withdraw();
                    break;
                case ReactionAction.Withdraw:
                    Withdraw();
                    break;
                case ReactionAction.InternalReport:
                    Report(ReactionNoticeKind.InternalReport, internallyReported);
                    Face(Memory.LastSeen);
                    break;
                case ReactionAction.Watch:
                    Face(Memory.LastSeen);
                    break;
                case ReactionAction.Track:
                    if (Memory.HasLastSeen) MoveTo(Memory.LastSeen, .75f);
                    break;
                case ReactionAction.Investigate:
                    if (Memory.HasClue && MoveTo(Memory.CluePosition, .35f)) Memory.ClearClue();
                    break;
                case ReactionAction.Patrol:
                    if (patrol != null && patrol.Length > 0 && MoveTo(patrol[patrolIndex].position, .2f))
                        patrolIndex = (patrolIndex + 1) % patrol.Length;
                    break;
            }
        }

        private void Withdraw()
        {
            if (!Memory.HasLastSeen && !Memory.HasClue) return;
            Vector3 threat = Memory.HasLastSeen ? Memory.LastSeen : Memory.CluePosition;
            Vector3 away = Flat(origin - threat).normalized;
            Vector3 safe = refuge ? refuge.position : origin + away * profile.WithdrawalDistance;
            MoveTo(safe, .2f);
            Face(threat);
        }

        private bool MoveTo(Vector3 point, float radius)
        {
            destination = point;
            Face(point);
            moves = Flat(point - transform.position).sqrMagnitude > radius * radius;
            return !moves;
        }

        private void Face(Vector3 point)
        {
            Vector3 direction = Flat(point - transform.position);
            if (direction.sqrMagnitude > .0001f) transform.rotation = Quaternion.LookRotation(direction);
        }

        private void Report(ReactionNoticeKind kind, HashSet<string> reported)
        {
            if (Memory.ConfirmedIdentity != null && reported.Add(Memory.ConfirmedIdentity)) Emit(kind);
        }

        private void Emit(ReactionNoticeKind kind)
        {
            string identity = Memory.ConfirmedIdentity;
            if (identity != null && Memory.TryFirstWitnessedAt(identity, out var first))
                Notice?.Invoke(new ReactionNotice(this, kind, identity, Memory.LastSeen, TimeSeconds, first));
        }

        private static Vector3 Flat(Vector3 value) { value.y = 0; return value; }
    }
}
