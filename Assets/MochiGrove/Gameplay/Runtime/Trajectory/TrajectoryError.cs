namespace MochiGrove.Gameplay.Runtime.Trajectory
{
    public enum TrajectoryError
    {
        None, InvalidInput, StrokeTooShort, RawPointLimit, BehindCamera,
        OutsideRange, PathTooLong, WorldPointLimit, ExcessiveCurvature
    }
}
