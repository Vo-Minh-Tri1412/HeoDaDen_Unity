using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Animation.Runtime.Contracts
{
    public readonly struct AnimationRoleRead
    {
        public readonly SubjectRef Subject;
        public readonly string RigProfileId;
        public AnimationRoleRead(SubjectRef subject, string rigProfileId) =>
            (Subject, RigProfileId) = (subject, rigProfileId);
    }
}
