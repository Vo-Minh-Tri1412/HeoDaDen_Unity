namespace MochiGrove.Agents.Runtime.Companions
{
    public static class CompanionScoutReport
    {
        public static bool TryCreate(string reportId, in AgentEvidence observation, long tick, int lifetimeTicks,
            out AgentReport report)
        {
            var expires = InformationReadings.AddTicks(observation.ObservedTick, lifetimeTicks);
            report = default;
            if (!InformationReadings.HasId(reportId) || !InformationReadings.IsObservation(observation) ||
                lifetimeTicks <= 0 || tick < observation.ObservedTick || tick >= expires)
                return false;
            report = new AgentReport(reportId, observation.Observer, observation, null, null, tick, expires);
            return true;
        }
    }
}
