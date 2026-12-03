using System;
using MochiGrove.Agents.Runtime.Claims;

namespace MochiGrove.TitanMission.Runtime.CompanionConfrontation
{
    [Serializable]
    public sealed class ConfrontationSaveSection
    {
        public const int CurrentVersion = 2;
        public int version = CurrentVersion;
        public string attempt, player, companion, titan;
        public string deal;
        public EvidenceCriterion discoveryEvidence;
        public int playerGeneration, companionGeneration, lethalBelow, persuadeAt;
        // v1 A4 incidents remain readable. v2 writes only settled legacy history here.
        public ConfrontationIncidentSave[] incidents;
        public bool hasBetrayal;
        public BetrayalConfrontationSave betrayal;
    }
}
