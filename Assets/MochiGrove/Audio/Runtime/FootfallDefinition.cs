using System;

namespace MochiGrove.Audio.Runtime
{
    public sealed class FootfallDefinition
    {
        public string ContactKindId { get; }
        public string SurfaceId { get; }
        public string GaitId { get; }
        public string StanceId { get; }
        public string ProfileId { get; }
        public int Priority { get; }
        public float GaitBase { get; }
        public float SurfaceGain { get; }
        public float MaxLoadGain { get; }
        public AcousticCurve SpeedGain { get; }
        public AcousticCurve LoadGain { get; }

        public FootfallDefinition(string contactKindId, string surfaceId, string gaitId, string stanceId,
            int priority, string profileId, float gaitBase, float surfaceGain, AcousticCurve speedGain,
            AcousticCurve loadGain, float maxLoadGain)
        {
            if (!AcousticValue.OptionalId(contactKindId) || !AcousticValue.OptionalId(surfaceId) ||
                !AcousticValue.OptionalId(gaitId) || !AcousticValue.OptionalId(stanceId) ||
                !AcousticValue.Id(profileId) || !AcousticValue.InRange(gaitBase, 1) ||
                !AcousticValue.InRange(surfaceGain, 2) || !AcousticValue.InRange(maxLoadGain, 2) ||
                maxLoadGain < 1 || speedGain == null || speedGain.GainAtZero != 0 ||
                loadGain == null || loadGain.GainAtZero != 1)
                throw new ArgumentException("Invalid footfall definition.");

            (ContactKindId, SurfaceId, GaitId, StanceId, Priority, ProfileId, GaitBase, SurfaceGain,
                SpeedGain, LoadGain, MaxLoadGain) = (contactKindId, surfaceId, gaitId, stanceId, priority,
                profileId, gaitBase, surfaceGain, speedGain, loadGain, maxLoadGain);
        }

        internal int Specificity =>
            (ContactKindId != null ? 1 : 0) + (SurfaceId != null ? 1 : 0) +
            (GaitId != null ? 1 : 0) + (StanceId != null ? 1 : 0);

        internal bool Matches(string contact, string surface, string gait, string stance) =>
            AcousticValue.Match(ContactKindId, contact) && AcousticValue.Match(SurfaceId, surface) &&
            AcousticValue.Match(GaitId, gait) && AcousticValue.Match(StanceId, stance);

        internal bool Overlaps(FootfallDefinition other) =>
            AcousticValue.Overlap(ContactKindId, other.ContactKindId) &&
            AcousticValue.Overlap(SurfaceId, other.SurfaceId) && AcousticValue.Overlap(GaitId, other.GaitId) &&
            AcousticValue.Overlap(StanceId, other.StanceId);
    }
}
