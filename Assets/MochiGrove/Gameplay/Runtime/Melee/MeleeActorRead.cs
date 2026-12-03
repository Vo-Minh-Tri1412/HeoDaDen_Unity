namespace MochiGrove.Gameplay.Runtime.Melee
{
    internal readonly struct MeleeActorRead
    {
        internal readonly long Revision;
        internal readonly string PoseId;
        internal readonly float Hp, Mass, Support, Load, FunctionalSupport;
        internal readonly bool CanAct, Grounded;
        internal readonly MeleePose Pose;

        internal MeleeActorRead(long revision, string poseId, float hp, float mass, float support,
            float load, float functionalSupport, bool canAct, bool grounded, in MeleePose pose) =>
            (Revision, PoseId, Hp, Mass, Support, Load, FunctionalSupport, CanAct, Grounded, Pose) =
            (revision, poseId, hp, mass, support, load, functionalSupport, canAct, grounded, pose);
    }
}
