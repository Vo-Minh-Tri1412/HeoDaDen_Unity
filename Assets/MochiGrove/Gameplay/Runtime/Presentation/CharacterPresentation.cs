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
        private readonly AnimationClipPlayable[] motions = new AnimationClipPlayable[7];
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
            ActionWeight = pose.Action == ActionKind.None ? 0 : 1 - Mathf.Clamp01(pose.ExitBlend);
            float locomotion = 1 - ActionWeight;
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
            mixer.SetInputWeight(0, pose.Grounded ? Mathf.Max(0, 1 - movement * 2) * locomotion : 0);
            mixer.SetInputWeight(1, pose.Grounded ? walk * locomotion : 0);
            mixer.SetInputWeight(2, pose.Grounded ? run * locomotion : 0);
            mixer.SetInputWeight(3, pose.Grounded ? 0 : locomotion);
            mixer.SetInputWeight(4, pose.Action == ActionKind.Melee ? ActionWeight : 0);
            mixer.SetInputWeight(5, pose.Action == ActionKind.Ability ? ActionWeight : 0);
            mixer.SetInputWeight(6, pose.Action == ActionKind.Dodge ? ActionWeight : 0);
            // The same tick-derived timeline drives clip position and action ownership.
            graph.Evaluate(0);
            if (planted && contactQuery != null)
            {
                Vector3 sole = (side == FootSide.Left ? leftSole : rightSole).position +
                    ModelRoot.TransformVector(footContacts.SupportOffset(contactIndex, sprintBlend));
                var ray = new Ray(sole + Vector3.up * footContacts.ProbeTop, Vector3.down);
                if (contactQuery.Raycast(ray, footContacts.ProbeLength, out var ground) && ground.normal.y >= .55f)
                    FootPlanted?.Invoke(new FootContact(side, ground, sole, seconds, movement, contactIndex));
            }
        }

        private void OnDisable()
        {
            contactQuery = null;
            gait.Reset();
            lastPoseSeconds = 0;
            if (graph.IsValid()) graph.Destroy();
        }
        private void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }
    }
}
