using MochiGrove.Gameplay.Runtime.Trajectory;

namespace MochiGrove.Gameplay.Runtime.Abilities
{
    public readonly struct ProjectileRequest
    {
        public int ActorId { get; }
        public long ExecutionId { get; }
        public ProjectileSettings Settings { get; }
        public TrajectorySnapshot Path { get; }
        public ProjectileRequest(int actor, long execution, ProjectileSettings settings, TrajectorySnapshot path)
        { ActorId = actor; ExecutionId = execution; Settings = settings; Path = path; }
    }
}
