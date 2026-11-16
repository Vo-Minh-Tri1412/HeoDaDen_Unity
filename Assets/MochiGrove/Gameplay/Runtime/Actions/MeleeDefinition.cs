using System;
using MochiGrove.Gameplay.Runtime.Timing;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Actions
{
    [CreateAssetMenu(menuName = "MochiGrove/Gameplay/Melee Definition")]
    public sealed class MeleeDefinition : ScriptableObject
    {
        [SerializeField, Min(0)] private float activeStartSeconds = 0.2f;
        [SerializeField, Min(0)] private float activeEndSeconds = 0.4f;
        [SerializeField, Min(0)] private float motionSeconds = 0.8f;
        [SerializeField, Min(0)] private float exitBlendSeconds = 0.1f;
        [SerializeField, Min(0)] private float damage = 10;
        [SerializeField, Min(0.01f)] private float reach = 1.7f;
        [SerializeField, Min(0.01f)] private float radius = 0.45f;

        public MeleeSettings Snapshot() => new MeleeSettings(ToTicks(activeStartSeconds), ToTicks(activeEndSeconds),
            ToTicks(motionSeconds), ToTicks(exitBlendSeconds), damage, reach, radius);

        private static int ToTicks(float seconds)
        {
            if (!float.IsFinite(seconds) || seconds < 0 || seconds > 60)
                throw new ArgumentOutOfRangeException(nameof(seconds));
            return Mathf.RoundToInt(seconds * SimulationClock.TicksPerSecond);
        }
    }
}
