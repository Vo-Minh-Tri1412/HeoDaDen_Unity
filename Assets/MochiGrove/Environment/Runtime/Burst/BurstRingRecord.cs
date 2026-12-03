namespace MochiGrove.Environment.Runtime.Burst
{
    public readonly struct BurstRingRecord
    {
        public readonly BurstRingSpec Spec;
        public readonly BurstRingArc Arc;
        public readonly long Revision;
        public readonly bool Removed;

        public BurstRingRecord(in BurstRingSpec spec, in BurstRingArc arc, long revision, bool removed) =>
            (Spec, Arc, Revision, Removed) = (spec, arc, revision, removed);
    }
}
