using System;
using MochiGrove.TitanMission.Runtime.Betrayal;

namespace MochiGrove.TitanMission.Runtime.CompanionConfrontation
{
    [Serializable]
    public sealed class BetrayalConfrontationSave
    {
        public string discovery, meeting, outcome, downedResolution;
        public long discoveredAt, openedAt = -1, interruptedAt = -1, decidedAt = -1, downedResolvedAt = -1;
        public int affinity, persuasionAffinity = -1;
        public DuelDisposition disposition;
        public DownedCompanionOutcome downedOutcome;

        internal BetrayalConfrontationSave Copy() => (BetrayalConfrontationSave)MemberwiseClone();
    }
}
