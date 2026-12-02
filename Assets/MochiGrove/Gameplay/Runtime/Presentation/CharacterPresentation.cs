using System;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Physics;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
namespace MochiGrove.Gameplay.Runtime.Presentation
{
    public sealed class CharacterPresentation : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private CharacterClipSet clips;
        [SerializeField] private Transform castingSocket;
        [SerializeField] private FootContactProfile footContacts;
        [SerializeField] private Transform leftSole, rightSole;
        private PlayableGraph graph;
        private AnimationMixerPlayable mixer;
        private readonly AnimationClipPlayable[] motions = new AnimationClipPlayable[9];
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
        private double airborneStart;
        private bool wasGrounded = true;
        private ActorPhysicsQuery contactQuery;
        private GaitPhase gait;
        private double lastPoseSeconds;
        public event Action<FootContact> FootPlanted;
        public Transform CastingSocket => castingSocket;
        public Transform ModelRoot => animator.transform;
        public float ActionWeight { get; private set; }
        public bool GraphReady => graph.IsValid();

        public void Validate()
        {
            if (animator == null || clips == null || castingSocket == null) throw new InvalidOperationException("Presentation requires Animator, clip set and casting socket.");
            clips.Validate();
            if (footContacts && (!footContacts.Matches(clips) || !leftSole || !rightSole ||
                leftSole == rightSole || !leftSole.IsChildOf(ModelRoot) || !rightSole.IsChildOf(ModelRoot)))
                throw new InvalidOperationException("Foot contact profile must match the clip set and have two rig sole bindings.");
        }

        internal void BindFootContactQuery(ActorPhysicsQuery query) => contactQuery = query;
        internal void ResetFootContacts() => gait.Reset();

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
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
            reactionBone = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Spine) : ModelRoot;
            if (!reactionBone) reactionBone = ModelRoot;
            var output = AnimationPlayableOutput.Create(graph, "Character", animator);
            output.SetSourcePlayable(mixer);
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
            if (!graph.IsValid()) return;
            RestoreReactionRotation();
            if (seconds < lastPoseSeconds) gait.Reset();
            double elapsed = Math.Max(0, seconds - lastPoseSeconds);
            lastPoseSeconds = seconds;
            if (wasGrounded && !pose.Grounded) airborneStart = seconds;
            wasGrounded = pose.Grounded;
            motions[0].SetTime(seconds % clips.Idle.length);
            motions[3].SetTime(Math.Min(Math.Max(0, seconds - airborneStart), clips.Jump.length - 0.00001));
            motions[4].SetTime(Math.Min(clips.Melee.length - 0.00001, Mathf.Clamp01(pose.MotionProgress) * clips.Melee.length));
            motions[5].SetTime(Math.Min(clips.Cast.length - 0.00001, Mathf.Clamp01(pose.MotionProgress) * clips.Cast.length));
            motions[6].SetTime(Math.Min(clips.Dodge.length - 0.00001, Mathf.Clamp01(pose.MotionProgress) * clips.Dodge.length));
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
            float locomotion = (1 - ActionWeight) * (1 - clipWeight);
            float movement = Mathf.Clamp01(pose.Movement);
            float walk = 1 - Mathf.Abs(movement * 2 - 1);
            float run = Mathf.Max(0, movement * 2 - 1);
            FootSide side = default;
            bool planted = false;
            long contactIndex = 0;
            float sprintBlend = 0;
            if (footContacts)
            {
                bool moving = pose.Grounded && pose.Action == ActionKind.None && footContacts.IsMoving(pose.HorizontalSpeed);
                sprintBlend = walk + run > 0 ? run / (walk + run) : 0;
                planted = gait.Advance(moving, moving ? footContacts.Advance(pose.HorizontalSpeed, sprintBlend, elapsed) : 0,
                    out side);
                contactIndex = (long)Math.Floor(gait.Steps);
                // A delayed frame presents the newest plant pose. The next frame resumes from the gait clock.
                double visualPhase = planted ? contactIndex : gait.Steps;
                motions[1].SetTime(footContacts.WalkSeconds(visualPhase));
                motions[2].SetTime(footContacts.RunSeconds(visualPhase));
            }
            else
            {
                motions[1].SetTime(seconds % clips.Walk.length);
                motions[2].SetTime(seconds % clips.Run.length);
            }
            float groundWeight = (1 - airWeight) * locomotion;
            mixer.SetInputWeight(0, Mathf.Max(0, 1 - movement * 2) * groundWeight);
            mixer.SetInputWeight(1, walk * groundWeight);
            mixer.SetInputWeight(2, run * groundWeight);
            mixer.SetInputWeight(3, airWeight * locomotion);
            for (int i = 0; i < actionWeights.Length; i++)
                mixer.SetInputWeight(i + 4, actionWeights[i] * (1 - clipWeight));
            // The same tick-derived timeline drives clip position and action ownership.
            graph.Evaluate(0);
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
                    ModelRoot.TransformVector(footContacts.SupportOffset(contactIndex, sprintBlend));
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
            ClearReaction();
            Array.Clear(actionWeights, 0, actionWeights.Length);
            airWeight = 0;
            wasGrounded = true;
            gait.Reset();
            lastPoseSeconds = 0;
            if (graph.IsValid()) graph.Destroy();
        }
        private void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }
    }
}
