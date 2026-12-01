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
        public AnimationClip Idle => idle;
        public AnimationClip Walk => walk;
        public AnimationClip Run => run;
        public AnimationClip Jump => jump;
        public AnimationClip Melee => melee;
        public AnimationClip Cast => cast;
        public AnimationClip Dodge => dodge ? dodge : run;
        public void Validate()
        {
            foreach (var clip in new[] { idle, walk, run, jump, melee, cast })
                if (clip == null || clip.length <= 0 || clip.legacy) throw new InvalidOperationException("Six non-legacy animation clips are required.");
            if (dodge && (dodge.length <= 0 || dodge.legacy))
                throw new InvalidOperationException("The optional dodge clip must be a valid non-legacy animation.");
        }
    }
}
