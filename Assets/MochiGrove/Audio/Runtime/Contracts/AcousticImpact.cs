using MochiGrove.Agents.Runtime;

namespace MochiGrove.Audio.Runtime.Contracts
{
    public readonly struct AcousticImpact
    {
        public readonly string OccurrenceId, ImpactProfileId, FirstMaterialId, SecondMaterialId;
        public readonly AgentWorldPoint Point;
        public readonly AgentId Source;
        public readonly float Severity;
        public readonly long Tick;

        public AcousticImpact(string occurrenceId, string impactProfileId, string firstMaterialId,
            string secondMaterialId, AgentWorldPoint point, AgentId source, float severity, long tick) =>
            (OccurrenceId, ImpactProfileId, FirstMaterialId, SecondMaterialId, Point, Source, Severity, Tick) =
            (occurrenceId, impactProfileId, firstMaterialId, secondMaterialId, point, source, severity, tick);
    }
}
