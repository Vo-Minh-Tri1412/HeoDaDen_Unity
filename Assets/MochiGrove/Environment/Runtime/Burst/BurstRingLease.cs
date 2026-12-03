using System;

namespace MochiGrove.Environment.Runtime.Burst
{
    public sealed class BurstRingLease : IDisposable
    {
        private BurstRingStore store;
        private readonly BurstRingSpec spec;
        private readonly BurstRingArc[] arcs;
        private readonly long revision;

        internal BurstRingLease(BurstRingStore store, in BurstRingSpec spec, BurstRingArc[] arcs)
        {
            this.store = store;
            this.spec = spec;
            this.arcs = arcs;
            revision = store.Revision;
        }

        public bool CanCommit => store != null && store.Revision == revision;

        public void Activate()
        {
            if (!CanCommit) throw new InvalidOperationException("Stale environment ring lease.");
            var owner = store;
            owner.Commit(spec, arcs);
            store = null;
        }

        public void Dispose()
        {
            store?.Return(spec.Id, arcs.Length);
            store = null;
        }
    }
}
