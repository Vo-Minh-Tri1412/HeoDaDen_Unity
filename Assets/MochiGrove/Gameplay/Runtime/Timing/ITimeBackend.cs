namespace MochiGrove.Gameplay.Runtime.Timing
{
    public interface ITimeBackend
    {
        float Scale { get; set; }
        float FixedStep { get; set; }
    }
}
