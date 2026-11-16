using System;
using MochiGrove.Gameplay.Runtime.Actions;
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
        private PlayableGraph graph;
        private AnimationMixerPlayable mixer;
        private readonly AnimationClipPlayable[] motions = new AnimationClipPlayable[6];
        private double airborneStart;
        private bool wasGrounded = true;
        public Transform CastingSocket => castingSocket;
        public float ActionWeight { get; private set; }
        public bool GraphReady => graph.IsValid();

        public void Validate()
        {
            if (animator == null || clips == null || castingSocket == null) throw new InvalidOperationException("Presentation requires Animator, clip set and casting socket.");
            clips.Validate();
        }

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            Validate();
            animator.applyRootMotion = false; animator.fireEvents = false;
            animator.runtimeAnimatorController = null;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("CharacterPresentation");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, 6);
            Add(0, clips.Idle); Add(1, clips.Walk); Add(2, clips.Run);
            Add(3, clips.Jump); Add(4, clips.Melee); Add(5, clips.Cast);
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
            if (wasGrounded && !pose.Grounded) airborneStart = seconds;
            wasGrounded = pose.Grounded;
            motions[0].SetTime(seconds % clips.Idle.length);
            motions[1].SetTime(seconds % clips.Walk.length);
            motions[2].SetTime(seconds % clips.Run.length);
            motions[3].SetTime(Math.Min(Math.Max(0, seconds - airborneStart), clips.Jump.length - 0.00001));
            motions[4].SetTime(Math.Min(clips.Melee.length - 0.00001, Mathf.Clamp01(pose.MotionProgress) * clips.Melee.length));
            motions[5].SetTime(Math.Min(clips.Cast.length - 0.00001, Mathf.Clamp01(pose.MotionProgress) * clips.Cast.length));
            ActionWeight = pose.Action == ActionKind.None ? 0 : 1 - Mathf.Clamp01(pose.ExitBlend);
            float locomotion = 1 - ActionWeight;
            float movement = Mathf.Clamp01(pose.Movement);
            mixer.SetInputWeight(0, pose.Grounded ? Mathf.Max(0, 1 - movement * 2) * locomotion : 0);
            mixer.SetInputWeight(1, pose.Grounded ? (1 - Mathf.Abs(movement * 2 - 1)) * locomotion : 0);
            mixer.SetInputWeight(2, pose.Grounded ? Mathf.Max(0, movement * 2 - 1) * locomotion : 0);
            mixer.SetInputWeight(3, pose.Grounded ? 0 : locomotion);
            mixer.SetInputWeight(4, pose.Action == ActionKind.Melee ? ActionWeight : 0);
            mixer.SetInputWeight(5, pose.Action == ActionKind.Ability ? ActionWeight : 0);
            // The same tick-derived timeline drives clip position and action ownership.
            graph.Evaluate(0);
        }

        private void OnDisable() { if (graph.IsValid()) graph.Destroy(); }
        private void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }
    }
}
