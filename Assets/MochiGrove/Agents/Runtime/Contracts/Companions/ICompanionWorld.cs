namespace MochiGrove.Agents.Runtime.Contracts.Companions
{
    /// <summary>Session Integration supplies qualified knowledge and owner-confirmed action results for Companion.</summary>
    public interface ICompanionWorld
    {
        bool TryRead(in CompanionRequest candidate, long tick, out PlanReading reading);
        bool HasEvidence(in KnownChoice choice);
        StepResult TryAdvance(in CompanionRequest accepted, string stepId, long execution,
            long tick, out string reasonId);
    }
}
