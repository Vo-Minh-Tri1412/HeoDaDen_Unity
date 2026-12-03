using System;

namespace MochiGrove.TitanMission.Runtime.CompanionConfrontation
{
    [Serializable]
    public sealed class ConfrontationSaveSection
    {
        public const int CurrentVersion = 1;
        public int version = CurrentVersion;
        public string attempt, player, companion, titan;
        public int playerGeneration, companionGeneration, lethalBelow;
        public ConfrontationIncidentSave[] incidents;
    }
}
