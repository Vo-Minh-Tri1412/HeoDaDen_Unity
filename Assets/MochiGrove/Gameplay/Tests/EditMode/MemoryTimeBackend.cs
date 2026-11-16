using MochiGrove.Gameplay.Runtime.Timing;

namespace MochiGrove.Gameplay.Tests.EditMode
{
    public sealed class MemoryTimeBackend : ITimeBackend
    {
        public float Scale { get; set; } = 0.8f;
        public float FixedStep { get; set; } = 0.02f;
    }
}
