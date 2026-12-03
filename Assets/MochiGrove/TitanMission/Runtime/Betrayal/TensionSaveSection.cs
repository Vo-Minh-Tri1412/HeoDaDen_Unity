using System;
using MochiGrove.Agents.Runtime.Wanted;

namespace MochiGrove.TitanMission.Runtime.Betrayal
{
    [Serializable]
    public sealed class TensionSaveSection
    {
        public const int CurrentVersion = 1;
        public int version = CurrentVersion;
        public string attempt, titan, interceptionId, interceptionGroup;
        public SubjectKnowledgeLevel knowledge;
        public long knowledgeAt = -1, interceptedAt = -1, interceptionWitnessedAt = -1;
        public TensionFactSave[] facts;

        internal TensionSaveSection CopyProgress()
        {
            var copy = (TensionSaveSection)MemberwiseClone();
            copy.facts = null;
            return copy;
        }
    }
}
