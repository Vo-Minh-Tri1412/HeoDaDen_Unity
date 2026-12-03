using System;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Physics;
using MochiGrove.Gameplay.Runtime.Timing;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
namespace MochiGrove.Gameplay.Runtime.Presentation
{
    public sealed partial class CharacterPresentation : MonoBehaviour
    {
        private const int SprintSlot = 9, FallSlot = 10, LandSlot = 11;
        private const int CrouchIdleSlot = 12, CrouchTravelSlot = 13, CarryIdleSlot = 14,
            CarryTravelSlot = 15, MountedIdleSlot = 16;
        private static readonly ProfilerMarker NearMarker = new("MochiGrove.Animation.Pose.Near");
        private static readonly ProfilerMarker FarMarker = new("MochiGrove.Animation.Pose.Far");
        [SerializeField] private Animator animator;
        [SerializeField] private CharacterClipSet clips;
        [SerializeField] private Transform castingSocket;
        [SerializeField, Tooltip("Optional fixed origin for simulation and targeting when the effects socket follows a bone.")]
        private Transform castOrigin;
        [SerializeField] private FootContactProfile footContacts;
        [SerializeField] private Transform leftSole, rightSole;
        private PlayableGraph graph;
        private AnimationMixerPlayable mixer;
        private AnimationLayerMixerPlayable layers;
        private AvatarMask upperMask;
        private ICharacterActionView actionView;
        private bool near = true;
        private bool upperCast;
        private readonly AnimationClipPlayable[] motions = new AnimationClipPlayable[17];
        private readonly float[] actionWeights = new float[3];
        private float airWeight;
        private Transform reactionBone;
        private Quaternion lastReactionRotation;
        private Quaternion originalReactionRotation;
        private bool appliedReaction;
        private float reactionStart = float.NegativeInfinity, reactionDuration;
        private Vector3 reactionDirection;
        private bool killed;
        private AnimationClip hurtOverride;
        private AnimationClip HurtClip => hurtOverride ? hurtOverride : clips.Hurt;
        private double airborneStart, landingStart = double.NegativeInfinity;
        private bool wasGrounded = true;
        private ActorPhysicsQuery contactQuery;
        private GaitPhase gait;
        private GroundedLeg leftLeg, rightLeg;
        private Transform hips;
        private double lastPoseSeconds;
        public event Action<FootContact> FootPlanted;
        public Transform CastingSocket => castingSocket;
        internal Transform CastOrigin => castOrigin ? castOrigin : castingSocket;
        public Transform ModelRoot => animator.transform;
        public Animator Animator => animator;
        public CharacterClipSet ClipSet => clips;
        public float ActionWeight { get; private set; }
        public bool GraphReady => graph.IsValid();

        public void Validate()
        {
            if (animator == null || clips == null || castingSocket == null) throw new InvalidOperationException("Presentation requires Animator, clip set and casting socket.");
            clips.Validate();
            if (footContacts && (!footContacts.Matches(clips) || !leftSole || !rightSole ||
                leftSole == rightSole || !leftSole.IsChildOf(ModelRoot) || !rightSole.IsChildOf(ModelRoot) ||
                (footContacts.GroundFeet && !animator.isHuman)))
                throw new InvalidOperationException("Foot contact profile must match the clip set and have two rig sole bindings.");
        }

        internal void BindFootContactQuery(ActorPhysicsQuery query) => contactQuery = query;
        internal void ResetFootContacts()
        {
            gait.Reset();
            fixedGait?.Reset();
            plantMask = 0;
            leftLeg?.Reset();
            rightLeg?.Reset();
            airborneStart = 0;
            landingStart = double.NegativeInfinity;
            airWeight = 0;
            wasGrounded = true;
        }

        private void OnEnable()
        {
            if (Application.isPlaying && animator) CreateGraph();
        }

        private void CreateGraph()
        {
            Validate();
            animator.applyRootMotion = false; animator.fireEvents = false;
            animator.runtimeAnimatorController = null;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("CharacterPresentation");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, motions.Length);
            Add(0, clips.Idle); Add(1, clips.Walk); Add(2, clips.Run);
            Add(3, clips.Jump); Add(4, clips.Melee); Add(5, clips.Cast);
            Add(6, clips.Dodge);
            if (HurtClip) Add(7, HurtClip);
            if (clips.Death) Add(8, clips.Death);
            if (clips.Sprint) Add(SprintSlot, clips.Sprint);
            if (clips.Fall) Add(FallSlot, clips.Fall);
            if (clips.Land) Add(LandSlot, clips.Land);
            if (clips.CrouchIdle) Add(CrouchIdleSlot, clips.CrouchIdle);
            if (clips.CrouchTravel) Add(CrouchTravelSlot, clips.CrouchTravel);
            if (clips.CarryIdle) Add(CarryIdleSlot, clips.CarryIdle);
            if (clips.CarryTravel) Add(CarryTravelSlot, clips.CarryTravel);
            if (clips.MountedIdle) Add(MountedIdleSlot, clips.MountedIdle);
            reactionBone = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Spine) : ModelRoot;
            if (!reactionBone) reactionBone = ModelRoot;
            if (footContacts && footContacts.GroundFeet && leftLeg == null)
            {
                hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                leftLeg = new GroundedLeg(animator, leftSole, FootSide.Left);
                rightLeg = new GroundedLeg(animator, rightSole, FootSide.Right);
            }
            CacheTargets();
            layers = AnimationLayerMixerPlayable.Create(graph, 2);
            graph.Connect(mixer, 0, layers, 0);
            layers.SetInputWeight(0, 1);
            if (upperMask) ConfigureUpperCast();
            var output = AnimationPlayableOutput.Create(graph, "Character", animator);
            output.SetSourcePlayable(layers);
            graph.Play();
            Evaluate(new CharacterPose(0, true, ActionKind.None, 0, 0), 0);
        }

        private void Add(int index, AnimationClip clip)
        {
            motions[index] = AnimationClipPlayable.Create(graph, clip);
            motions[index].SetSpeed(0);
            motions[index].SetApplyFootIK(false);
            motions[index].SetApplyPlayableIK(false);
            graph.Connect(motions[index], 0, mixer, index);
        }

        public void Evaluate(CharacterPose pose, double seconds)
        {
            if (!near)
            {
                using var far = FarMarker.Auto();
                return;
            }
            if (!graph.IsValid()) return;
            using var sample = NearMarker.Auto();
            RestoreReactionRotation();
            if (seconds < lastPoseSeconds && fixedGait == null) ResetFootContacts();
            double elapsed = Math.Max(0, seconds - lastPoseSeconds);
            lastPoseSeconds = seconds;
            if (fixedGait == null) ReadGroundPose(pose.Grounded, seconds);
            double airborneSeconds = Math.Max(0, seconds - airborneStart);
            double landingSeconds = seconds - landingStart;
            bool falling = clips.Fall && (!pose.Rising || airborneSeconds >= clips.Jump.length);
            motions[0].SetTime(seconds % clips.Idle.length);
            motions[3].SetTime(Math.Min(airborneSeconds, clips.Jump.length - 0.00001));
            if (falling) motions[FallSlot].SetTime(airborneSeconds % clips.Fall.length);
            motions[4].SetTime(Math.Min(clips.Melee.length - 0.00001, Mathf.Clamp01(pose.MotionProgress) * clips.Melee.length));
            motions[5].SetTime(Math.Min(clips.Cast.length - 0.00001, Mathf.Clamp01(pose.MotionProgress) * clips.Cast.length));
            motions[6].SetTime(Math.Min(clips.Dodge.length - 0.00001, Mathf.Clamp01(pose.MotionProgress) * clips.Dodge.length));
            if (actionView != null && actionView.TrySample((long)Math.Round(seconds * SimulationClock.TicksPerSecond),
                out var projected, out double clipTime))
            {
                if (projected == ActionKind.Melee) motions[4].SetTime(clipTime);
                if (projected == ActionKind.Ability) motions[5].SetTime(clipTime);
            }
            float wantedAction = pose.Action == ActionKind.None ? 0 : 1 - Mathf.Clamp01(pose.ExitBlend);
            float actionMix = Mathf.Clamp01((float)elapsed / .075f);
            ActionWeight = 0;
            for (int i = 0; i < actionWeights.Length; i++)
            {
                var kind = i == 0 ? ActionKind.Melee : i == 1 ? ActionKind.Ability : ActionKind.Dodge;
                actionWeights[i] = Mathf.Lerp(actionWeights[i], pose.Action == kind ? wantedAction : 0, actionMix);
                ActionWeight += actionWeights[i];
            }
            airWeight = Mathf.MoveTowards(airWeight, pose.Grounded ? 0 : 1, (float)elapsed / .10f);
            float reactionTime = Time.unscaledTime - reactionStart;
            float progress = reactionDuration > 0 ? Mathf.Clamp01(reactionTime / reactionDuration) : 1;
            float reactionWeight = killed ? Mathf.SmoothStep(0, 1, progress) :
                Mathf.Clamp01(reactionTime / .055f) * (1 - progress);
            int reactionSlot = killed ? 8 : 7;
            var reactionClip = killed ? clips.Death : HurtClip;
            float clipWeight = reactionClip ? reactionWeight : 0;
            if (reactionClip)
                motions[reactionSlot].SetTime(Mathf.Clamp(reactionTime, 0, reactionClip.length - .00001f));
            mixer.SetInputWeight(7, killed ? 0 : clipWeight);
            mixer.SetInputWeight(8, killed ? clipWeight : 0);
            float locomotion = (1 - ActionWeight + (upperCast ? actionWeights[1] : 0)) * (1 - clipWeight);
            float movement = Mathf.Clamp01(pose.Movement);
            float idle = Mathf.Max(0, 1 - movement * 2);
            float fast = Mathf.Max(0, movement * 2 - 1);
            float walk = Mathf.Max(0, 1 - idle - fast * (clips.Sprint ? 2 : 1));
            float sprint = clips.Sprint ? Mathf.Max(0, fast * 2 - 1) : 0;
            float run = clips.Sprint ? 1 - idle - walk - sprint : fast;
            if (footContacts && footContacts.GroundFeet)
                footContacts.BlendBySpeed(pose.HorizontalSpeed, clips.Sprint, out idle, out walk, out run, out sprint);
            FootSide side = default;
            bool planted = false;
            bool moving = false;
            long contactIndex = 0;
            float runBlend = 0;
            float sprintBlend = 0;
            if (footContacts)
            {
                moving = pose.Grounded && Stance != CharacterStance.Mounted &&
                    pose.Action == ActionKind.None && footContacts.IsMoving(pose.HorizontalSpeed);
                runBlend = walk + run > 0 ? run / (walk + run) : 0;
                sprintBlend = walk + run + sprint > 0 ? sprint / (walk + run + sprint) : 0;
                if (fixedGait == null)
                    planted = gait.Advance(moving, moving ? footContacts.Advance(pose.HorizontalSpeed, runBlend, sprintBlend, elapsed) : 0,
                        out side);
                double phase = fixedGait?.Steps ?? gait.Steps;
                contactIndex = (long)Math.Floor(phase);
                // A delayed frame presents the newest plant pose. The next frame resumes from the gait clock.
                double visualPhase = planted && leftLeg == null ? contactIndex : phase;
                motions[1].SetTime(footContacts.WalkSeconds(visualPhase));
                motions[2].SetTime(footContacts.RunSeconds(visualPhase));
                if (clips.Sprint) motions[SprintSlot].SetTime(footContacts.SprintSeconds(visualPhase));
            }
            else if (fixedGait != null)
            {
                moving = pose.Grounded && pose.Action == ActionKind.None && pose.HorizontalSpeed > .05f;
                double cycle = Cycle;
                motions[1].SetTime(cycle * clips.Walk.length);
                motions[2].SetTime(cycle * clips.Run.length);
                if (clips.Sprint) motions[SprintSlot].SetTime(cycle * clips.Sprint.length);
            }
            else
            {
                motions[1].SetTime(seconds % clips.Walk.length);
                motions[2].SetTime(seconds % clips.Run.length);
                if (clips.Sprint) motions[SprintSlot].SetTime(seconds % clips.Sprint.length);
            }
            float groundWeight = (1 - airWeight) * locomotion;
            if (clips.Land)
            {
                float land = pose.Grounded && landingSeconds < clips.Land.length
                    ? 1 - Mathf.Clamp01((float)(landingSeconds / clips.Land.length))
                    : 0;
                if (land > 0) motions[LandSlot].SetTime(landingSeconds);
                mixer.SetInputWeight(LandSlot, land * groundWeight);
                groundWeight *= 1 - land;
            }
            ApplyStance(seconds, ref idle, ref walk, ref run, ref sprint, groundWeight);
            mixer.SetInputWeight(0, idle * groundWeight);
            mixer.SetInputWeight(1, walk * groundWeight);
            mixer.SetInputWeight(2, run * groundWeight);
            mixer.SetInputWeight(3, falling ? 0 : airWeight * locomotion);
            mixer.SetInputWeight(SprintSlot, sprint * groundWeight);
            mixer.SetInputWeight(FallSlot, falling ? airWeight * locomotion : 0);
            for (int i = 0; i < actionWeights.Length; i++)
                mixer.SetInputWeight(i + 4, upperCast && i == 1 ? 0 : actionWeights[i] * (1 - clipWeight));
            layers.SetInputWeight(1, upperCast ? actionWeights[1] * (1 - clipWeight) *
                (1 - Mathf.Clamp01(actionWeights[0] + actionWeights[2])) : 0);
            // The same tick-derived timeline drives clip position and action ownership.
            graph.Evaluate(0);
            if (leftLeg != null)
            {
                bool allowGroundSolve = pose.Action == ActionKind.None || (upperCast && pose.Action == ActionKind.Ability);
                if (pose.Grounded && Stance != CharacterStance.Mounted && allowGroundSolve && contactQuery != null && !killed)
                {
                    double phase = fixedGait?.Steps ?? gait.Steps;
                    float crouchDrop = Stance == CharacterStance.CrouchSneak && !clips.CrouchTravel ? crouchLowering : 0f;
                    float above = footContacts ? footContacts.ProbeTop : .25f;
                    float length = footContacts ? footContacts.ProbeLength : .55f;
                    float leftDrop = leftLeg.SetTarget(contactQuery, above, length, moving,
                        fixedGait == null ? planted && side == FootSide.Left : TakePlant(FootSide.Left),
                        phase, (1 - airWeight) * locomotion);
                    float rightDrop = rightLeg.SetTarget(contactQuery, above, length, moving,
                        fixedGait == null ? planted && side == FootSide.Right : TakePlant(FootSide.Right),
                        phase, (1 - airWeight) * locomotion);
                    hips.position -= Vector3.up * Mathf.Max(crouchDrop, Mathf.Min(.16f, Mathf.Max(leftDrop, rightDrop)));
                    leftLeg.Solve();
                    rightLeg.Solve();
                }
                else
                {
                    leftLeg.Reset();
                    rightLeg.Reset();
                }
            }
            ApplyTargets();
            float recoil = reactionClip ? 0 : reactionWeight;
            float dodgeLean = !clips.HasDodge && pose.Action == ActionKind.Dodge
                ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(pose.MotionProgress)) * actionWeights[2] : 0;
            if (reactionBone && (recoil > 0 || dodgeLean > 0))
            {
                originalReactionRotation = reactionBone.localRotation;
                float pitch = killed ? 72 * recoil : (-18 * reactionDirection.z * recoil + 25 * dodgeLean);
                lastReactionRotation = originalReactionRotation * Quaternion.Euler(pitch, 0, -22 * reactionDirection.x * recoil);
                reactionBone.localRotation = lastReactionRotation;
                appliedReaction = true;
            }
            if (planted && contactQuery != null)
            {
                Vector3 sole = (side == FootSide.Left ? leftSole : rightSole).position +
                    ModelRoot.TransformVector(footContacts.SupportOffset(contactIndex, runBlend, sprintBlend));
                var ray = new Ray(sole + Vector3.up * footContacts.ProbeTop, Vector3.down);
                if (contactQuery.Raycast(ray, footContacts.ProbeLength, out var ground) && ground.normal.y >= .55f)
                    FootPlanted?.Invoke(new FootContact(side, ground, sole, seconds, movement, contactIndex));
            }
        }

        public void ReactToHit(Vector3 direction, bool heavy, bool lethal)
        {
            killed = lethal;
            reactionDirection = transform.InverseTransformDirection(direction);
            reactionStart = Time.unscaledTime;
            reactionDuration = lethal ? (clips.Death ? Mathf.Min(.22f, clips.Death.length) : .35f) : heavy ? .42f : .24f;
        }

        private void ReadGroundPose(bool grounded, double seconds)
        {
            if (wasGrounded && !grounded) airborneStart = seconds;
            if (!wasGrounded && grounded) landingStart = seconds;
            wasGrounded = grounded;
        }

        public void BindHurtOverride(AnimationClip clip)
        {
            if (!clip || clip == hurtOverride || clips.Hurt) return;
            if (clip.legacy || clip.length <= 0) throw new ArgumentException("A non-legacy hurt clip is required.", nameof(clip));
            hurtOverride = clip;
            if (!graph.IsValid()) return;
            if (motions[7].IsValid())
            {
                mixer.DisconnectInput(7);
                graph.DestroyPlayable(motions[7]);
            }
            Add(7, clip);
        }

        public void ClearReaction()
        {
            killed = false;
            reactionStart = float.NegativeInfinity;
            RestoreReactionRotation();
        }

        private void RestoreReactionRotation()
        {
            if (appliedReaction && reactionBone && reactionBone.localRotation == lastReactionRotation)
                reactionBone.localRotation = originalReactionRotation;
            appliedReaction = false;
        }

        private void OnDisable()
        {
            contactQuery = null;
            ReadTargets(null, null, null);
            ClearReaction();
            Array.Clear(actionWeights, 0, actionWeights.Length);
            ResetFootContacts();
            lastPoseSeconds = 0;
            if (graph.IsValid()) graph.Destroy();
        }
        private void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }
    }
}
