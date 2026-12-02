using System.Collections.Generic;

namespace MochiGrove.PlayerFoundation.Contracts
{
    public sealed class OutcomeRecord
    {
        public IReadOnlyList<OutcomeWitness> Witnesses { get; }
        public int SoldiersKilled { get; }
        public int SoldiersEscaped { get; }
        public int CivilianGroupsSeen { get; }
        public int CivilianGroupsReported { get; }
        public int CiviliansKilled { get; }
        public int BodiesFound { get; }
        public string SearchCause { get; }
        public string SearchSource { get; }
        public double SearchAt { get; }
        public string PublicCause { get; }
        public string PublicSource { get; }
        public double PublicAt { get; }
        public int PlayerDeaths { get; }
        public double RecordedAt { get; }
        public double DurationSeconds { get; }

        public OutcomeRecord(IReadOnlyList<OutcomeWitness> witnesses, int soldiersKilled, int soldiersEscaped,
            int civilianGroupsSeen, int civilianGroupsReported, int civiliansKilled, int bodiesFound,
            string searchCause, string searchSource, double searchAt, string publicCause, string publicSource,
            double publicAt, int playerDeaths, double recordedAt, double durationSeconds)
        {
            Witnesses = witnesses;
            SoldiersKilled = soldiersKilled;
            SoldiersEscaped = soldiersEscaped;
            CivilianGroupsSeen = civilianGroupsSeen;
            CivilianGroupsReported = civilianGroupsReported;
            CiviliansKilled = civiliansKilled;
            BodiesFound = bodiesFound;
            SearchCause = searchCause;
            SearchSource = searchSource;
            SearchAt = searchAt;
            PublicCause = publicCause;
            PublicSource = publicSource;
            PublicAt = publicAt;
            PlayerDeaths = playerDeaths;
            RecordedAt = recordedAt;
            DurationSeconds = durationSeconds;
        }
    }
}
