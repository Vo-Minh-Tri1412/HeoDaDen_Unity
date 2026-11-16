using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Timing
{
    public sealed class UnityTimeBackend : ITimeBackend
    {
        public float Scale { get => Time.timeScale; set => Time.timeScale = value; }
        public float FixedStep { get => Time.fixedDeltaTime; set => Time.fixedDeltaTime = value; }
    }
}
