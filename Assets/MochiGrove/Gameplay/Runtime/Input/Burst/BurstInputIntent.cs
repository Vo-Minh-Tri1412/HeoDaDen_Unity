namespace MochiGrove.Gameplay.Runtime.Input.Burst
{
    public readonly struct BurstInputIntent
    {
        public readonly BurstInputCommand Command;
        public readonly long EdgeTimeMicroseconds;
        public readonly string ElementId;

        public BurstInputIntent(BurstInputCommand command, long edgeTimeMicroseconds, string elementId = null) =>
            (Command, EdgeTimeMicroseconds, ElementId) = (command, edgeTimeMicroseconds, elementId);
    }
}
