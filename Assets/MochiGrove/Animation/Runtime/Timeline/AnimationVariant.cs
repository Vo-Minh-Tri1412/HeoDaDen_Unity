using System;
using System.Collections.Generic;

namespace MochiGrove.Animation.Runtime.Timeline
{
    public sealed class AnimationVariant
    {
        internal AnimationRigIdentity Driver { get; }
        internal AnimationRigIdentity Partner { get; }
        internal bool Exact { get; }
        private readonly Dictionary<string, AnimationSegment> segments = new(StringComparer.Ordinal);

        public AnimationVariant(AnimationRigIdentity driver, AnimationRigIdentity partner, bool exact,
            params AnimationSegment[] segments)
        {
            Driver = driver ?? throw new ArgumentNullException(nameof(driver));
            Partner = partner;
            Exact = exact;
            if (segments == null || segments.Length == 0)
                throw new ArgumentException("A variant requires at least one segment.");
            foreach (var segment in segments)
                if (segment == null || segment.Partner.HasValue != (partner != null) || !this.segments.TryAdd(segment.Id, segment))
                    throw new ArgumentException("Animation segments must have unique Ids and match the variant roles.");
        }

        private bool Matches(AnimationRigIdentity authored, AnimationRigIdentity actual)
        {
            if (authored == null || actual == null) return authored == actual;
            return authored.FamilyId == actual.FamilyId &&
                (Exact ? authored.ProfileId == actual.ProfileId : authored.BodyPlanId == actual.BodyPlanId);
        }

        internal bool Matches(AnimationRigIdentity driver, AnimationRigIdentity partner, bool exact) =>
            Exact == exact && Matches(Driver, driver) && Matches(Partner, partner);

        internal bool TrySegment(string id, out AnimationSegment segment) => segments.TryGetValue(id, out segment);
    }
}
