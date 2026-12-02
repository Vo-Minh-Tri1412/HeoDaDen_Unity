namespace MochiGrove.Agents.Runtime
{
    public sealed class BodyEvidenceSnapshot
    {
        public const int CurrentVersion = 1;
        public int Version { get; set; } = CurrentVersion;
        public (CasualtyFact Death, BodyEvidence Body)[] Bodies { get; set; }
    }
}
