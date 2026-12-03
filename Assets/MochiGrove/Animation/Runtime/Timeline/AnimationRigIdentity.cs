using System;

namespace MochiGrove.Animation.Runtime.Timeline
{
    public sealed class AnimationRigIdentity
    {
        public string ProfileId { get; }
        public string BodyPlanId { get; }
        // Generic rigs use their own compatibility family, not a shared Generic family.
        public string FamilyId { get; }

        public AnimationRigIdentity(string profileId, string bodyPlanId, string familyId)
        {
            if (string.IsNullOrWhiteSpace(profileId) || string.IsNullOrWhiteSpace(bodyPlanId) || string.IsNullOrWhiteSpace(familyId))
                throw new ArgumentException("A rig profile, body-plan kind and rig family are required.");
            (ProfileId, BodyPlanId, FamilyId) = (profileId, bodyPlanId, familyId);
        }
    }
}
