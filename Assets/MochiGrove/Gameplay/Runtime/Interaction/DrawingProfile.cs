using System;
using MochiGrove.Gameplay.Runtime.Trajectory;
using UnityEngine;
namespace MochiGrove.Gameplay.Runtime.Interaction
{
    [CreateAssetMenu(menuName = "MochiGrove/Gameplay/Drawing Profile")]
    public sealed class DrawingProfile : ScriptableObject
    {
        [SerializeField] private TrajectoryProfile trajectory;
        [SerializeField, Min(0.1f)] private float realtimeLimit = 3;
        [SerializeField, Range(0.01f, 1)] private float slowFactor = 0.25f;
        [SerializeField, Min(0.01f)] private float pointerSensitivity = 1;
        public DrawingSettings Snapshot()
        {
            if (trajectory == null) throw new InvalidOperationException("Trajectory profile required.");
            return new DrawingSettings(trajectory.Snapshot(), realtimeLimit, slowFactor, pointerSensitivity);
        }
    }
}
