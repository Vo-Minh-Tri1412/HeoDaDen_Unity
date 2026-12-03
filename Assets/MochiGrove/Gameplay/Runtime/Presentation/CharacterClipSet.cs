using System;
using UnityEngine;
namespace MochiGrove.Gameplay.Runtime.Presentation
{
    [CreateAssetMenu(menuName = "MochiGrove/Gameplay/Character Clip Set")]
    public sealed class CharacterClipSet : ScriptableObject
    {
        [SerializeField] private AnimationClip idle;
        [SerializeField] private AnimationClip walk;
        [SerializeField] private AnimationClip run;
        [SerializeField] private AnimationClip jump;
        [SerializeField] private AnimationClip melee;
        [SerializeField] private AnimationClip cast;
        [SerializeField] private AnimationClip dodge;
        [SerializeField] private AnimationClip hurt;
        [SerializeField] private AnimationClip death;
        [SerializeField] private AnimationClip sprint;
        [SerializeField] private AnimationClip fall;
        [SerializeField] private AnimationClip land;
        [SerializeField] private AnimationClip crouchIdle, crouchTravel, carryIdle, carryTravel, mountedIdle;
        public AnimationClip Idle => idle;
        public AnimationClip Walk => walk;
        public AnimationClip Run => run;
        public AnimationClip Jump => jump;
        public AnimationClip Melee => melee;
        public AnimationClip Cast => cast;
        public AnimationClip Dodge => dodge ? dodge : run;
        public bool HasDodge => dodge != null;
        public AnimationClip Hurt => hurt;
        public AnimationClip Death => death;
        public AnimationClip Sprint => sprint;
        public AnimationClip Fall => fall;
        public AnimationClip Land => land;
        internal AnimationClip CrouchIdle => crouchIdle;
        internal AnimationClip CrouchTravel => crouchTravel;
        internal AnimationClip CarryIdle => carryIdle;
        internal AnimationClip CarryTravel => carryTravel;
        internal AnimationClip MountedIdle => mountedIdle;
        public void Validate()
        {
            foreach (var clip in new[] { idle, walk, run, jump, melee, cast })
                if (clip == null || clip.length <= 0 || clip.legacy) throw new InvalidOperationException("Six non-legacy animation clips are required.");
            ValidateOptional(dodge); ValidateOptional(hurt); ValidateOptional(death);
            ValidateOptional(sprint); ValidateOptional(fall); ValidateOptional(land);
            ValidateOptional(crouchIdle); ValidateOptional(crouchTravel); ValidateOptional(carryIdle);
            ValidateOptional(carryTravel); ValidateOptional(mountedIdle);
        }

        private static void ValidateOptional(AnimationClip clip)
        {
            if (clip && (clip.length <= 0 || clip.legacy))
                throw new InvalidOperationException($"The optional clip {clip.name} must be a valid non-legacy animation.");
        }
    }
}
