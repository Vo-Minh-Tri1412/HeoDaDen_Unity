using System;

namespace MochiGrove.TitanMission.Runtime.CompanionConfrontation
{
    [Serializable]
    public sealed class ConfrontationIncidentSave
    {
        public string incident, soldier, identification, release, meeting, knowledge, outcome;
        public int soldierGeneration, affinity;
        public long releasedAt, openedAt = -1, interruptedAt = -1, decidedAt = -1;
        public DuelDisposition disposition;

        internal ConfrontationIncidentSave Copy() => (ConfrontationIncidentSave)MemberwiseClone();
    }
}
