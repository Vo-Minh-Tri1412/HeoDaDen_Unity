using System;
using MochiGrove.Gameplay.Runtime.Trajectory;
namespace MochiGrove.Gameplay.Runtime.Interaction
{
    public readonly struct DrawingSettings
    {
        public TrajectorySettings Geometry { get; }
        public float Seconds { get; }
        public float SlowFactor { get; }
        public float Sensitivity { get; }
        public DrawingSettings(TrajectorySettings geometry, float seconds, float slow, float sensitivity)
        {
            if (geometry.Range <= 0 || !float.IsFinite(seconds) || seconds <= 0 || !float.IsFinite(slow) || slow < 0.01f || slow > 1 ||
                !float.IsFinite(sensitivity) || sensitivity <= 0) throw new ArgumentException("Invalid drawing profile.");
            Geometry = geometry; Seconds = seconds; SlowFactor = slow; Sensitivity = sensitivity;
        }
    }
}
