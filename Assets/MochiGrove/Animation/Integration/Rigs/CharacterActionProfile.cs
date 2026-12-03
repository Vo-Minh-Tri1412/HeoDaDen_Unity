using System;
using System.Collections.Generic;
using MochiGrove.Animation.Runtime.Contracts;
using MochiGrove.Animation.Runtime.Timeline;
using MochiGrove.Gameplay.Runtime.Presentation;
using UnityEngine;

namespace MochiGrove.Animation.Integration.Rigs
{
    [CreateAssetMenu(menuName = "MochiGrove/Animation/Character Action Profile")]
    public sealed class CharacterActionProfile : ScriptableObject
    {
        internal const string Entry = "entry", Active = "active", Recovery = "recovery",
            Interrupt = "interrupt", HitOpen = "hit-open", HitClose = "hit-close",
            Contact = "contact", Release = "release", Punch = "punch", Cast = "cast";
        [SerializeField] private CharacterClipSet clipSet;
        [SerializeField] private string castActionId;
        [SerializeField] private AvatarMask castMask;
        [SerializeField, Range(0, 1)] private float punchOpen, punchClose, castRelease;
        [SerializeField, Min(.01f)] private float contactSpacing = .71f;
        public AvatarMask CastMask => castMask;
        public CharacterClipSet Clips => clipSet;
        public string CastActionId => castActionId;
        public float ContactSpacing => contactSpacing;

        public ActionAnimation CreateTimeline(string meleeId, AnimationRigIdentity[] rigs,
            Action<string> diagnostic = null)
        {
            if (!clipSet || string.IsNullOrWhiteSpace(castActionId) || string.IsNullOrWhiteSpace(meleeId) ||
                !float.IsFinite(punchOpen) || !float.IsFinite(punchClose) ||
                !float.IsFinite(castRelease) || punchOpen < 0f || punchOpen >= punchClose || punchClose > 1f ||
                castRelease < 0f || castRelease >= 1f || !float.IsFinite(contactSpacing) || contactSpacing <= 0)
                throw new InvalidOperationException("Character animation timing/profile is incomplete.");

            clipSet.Validate();
            var punches = new List<AnimationVariant>();
            var casts = new List<AnimationVariant>();
            foreach (var rig in rigs)
            {
                punches.Add(new AnimationVariant(rig, null, true,
                    Segment(Entry, VisualPhase.Entry, Punch, clipSet.Melee, 0, punchOpen),
                    Segment(Active, VisualPhase.Execute, Punch, clipSet.Melee, punchOpen, punchClose),
                    Segment(Recovery, VisualPhase.Recovery, Punch, clipSet.Melee, punchClose, 1)));
                casts.Add(new AnimationVariant(rig, null, true,
                    Segment(Entry, VisualPhase.Entry, Cast, clipSet.Cast, castRelease, castRelease),
                    Segment(Recovery, VisualPhase.Recovery, Cast, clipSet.Cast, castRelease, 1)));
            }
            return new ActionAnimation(new[]
            {
                new AnimationActionDefinition(meleeId, punches.ToArray(),
                    new AnimationMarker(HitOpen, Active, MarkerKind.HitOpen),
                    new AnimationMarker(HitClose, Active, MarkerKind.HitClose),
                    new AnimationMarker(Contact, Active, MarkerKind.Contact)),
                new AnimationActionDefinition(castActionId, casts.ToArray(),
                    new AnimationMarker(Release, Entry, MarkerKind.Release))
            }, rigs, diagnostic);
        }

        private static AnimationSegment Segment(string id, VisualPhase phase, string clipId,
            AnimationClip clip, float from, float to)
        {
            double duration = Math.Max(0, clip.length - .00001);
            return new AnimationSegment(id, phase, new ClipSlice(clipId, duration * from, duration * to));
        }
    }
}
