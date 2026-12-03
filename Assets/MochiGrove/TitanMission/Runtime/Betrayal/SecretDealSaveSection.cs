using System;

namespace MochiGrove.TitanMission.Runtime.Betrayal
{
    [Serializable]
    public sealed class SecretDealSaveSection
    {
        public const int CurrentVersion = 1;
        public int version = CurrentVersion;
        public string transaction, acceptedEncounter, deliveryEncounter;
        public string[] evidenceIds;
        public long acceptedAt = -1, deliveredAt = -1, paidAt = -1;
        public DealReward agreedReward;

        internal SecretDealSaveSection Copy()
        {
            var copy = (SecretDealSaveSection)MemberwiseClone();
            copy.evidenceIds = evidenceIds == null ? null : (string[])evidenceIds.Clone();
            return copy;
        }
    }
}
