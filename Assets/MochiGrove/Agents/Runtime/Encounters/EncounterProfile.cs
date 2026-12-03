using System;

namespace MochiGrove.Agents.Runtime.Encounters
{
    public sealed class EncounterProfile
    {
        public string Id { get; }
        public string RulesRevision { get; }
        public int ExchangeLimit { get; }
        public int PhaseIntervalTicks { get; }
        public int RetryTicks { get; }
        public int Variance { get; }
        public int Edge { get; }
        public int EscapeMargin { get; }

        public EncounterProfile(string id, string rulesRevision, int exchangeLimit, int phaseIntervalTicks, int retryTicks,
            int escapeMargin, int edge = 15, int variance = 10)
        {
            if (!InformationReadings.HasId(id) || !InformationReadings.HasId(rulesRevision) || exchangeLimit <= 0 ||
                phaseIntervalTicks <= 0 || retryTicks <= 0 || variance < 0 || variance > 100 ||
                edge <= 0 || edge > 100 || escapeMargin < 0 || escapeMargin > 100)
                throw new ArgumentException("Invalid Far encounter profile.");
            (Id, RulesRevision, ExchangeLimit, PhaseIntervalTicks, RetryTicks, EscapeMargin, Edge, Variance) =
                (id, rulesRevision, exchangeLimit, phaseIntervalTicks, retryTicks, escapeMargin, edge, variance);
        }
    }
}
