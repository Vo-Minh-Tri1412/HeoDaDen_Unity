using System;

namespace MochiGrove.Agents.Runtime.Companions
{
    [Serializable]
    public sealed class CompanionSaveSection
    {
        public const int CurrentVersion = 1;
        public int version = CurrentVersion;
        public string attempt, definition, observer, partner, horse, saddle;
        public int affinity, step;
        public long execution, lastStep;
        public CompanionPhase phase;
        public string reason;
        public bool hasActive, hasCounteroffer;
        public CompanionRequestSave active, counteroffer;
        public CompanionReplySave[] replies;
        public string[] choices, evidence, traces;
        public CompanionSignalAgreement signal;
    }
}
