using System.Collections.Generic;
using System.Collections.ObjectModel;
using MochiGrove.Agents.Runtime.Wanted;

namespace MochiGrove.TitanMission.Runtime.Betrayal
{
    // A6 projection. The mission host records this with its existing witness and outcome record.
    public sealed class TensionSummary
    {
        public SubjectKnowledgeLevel Knowledge { get; }
        public long KnowledgeAt { get; }
        public double WarPressure { get; }
        public double PublicSupport { get; }
        public IReadOnlyDictionary<string, int> SoldierDeathsByRank { get; }
        public double TitanDamage { get; }
        public bool TitanOverran { get; }
        public int PublicGroupsSeen { get; }
        public long PublicPeopleSeen { get; }
        public long PublicInterceptionAt { get; }
        public string PublicInterceptionGroup { get; }

        internal TensionSummary(TensionSaveSection state, Dictionary<string, int> deaths, double warPressure,
            double publicSupport, double titanDamage, bool titanOverran, int publicGroupsSeen, long publicPeopleSeen)
        {
            Knowledge = state.knowledge;
            KnowledgeAt = state.knowledgeAt;
            WarPressure = warPressure;
            PublicSupport = publicSupport;
            SoldierDeathsByRank = new ReadOnlyDictionary<string, int>(deaths);
            TitanDamage = titanDamage;
            TitanOverran = titanOverran;
            PublicGroupsSeen = publicGroupsSeen;
            PublicPeopleSeen = publicPeopleSeen;
            PublicInterceptionAt = state.interceptedAt;
            PublicInterceptionGroup = state.interceptionGroup;
        }
    }
}
