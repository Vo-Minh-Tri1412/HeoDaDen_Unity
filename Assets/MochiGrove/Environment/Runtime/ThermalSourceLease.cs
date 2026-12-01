using System;

namespace MochiGrove.Environment.Runtime
{
    public sealed class ThermalSourceLease : IDisposable
    {
        internal ThermalWorld Owner { get; }
        internal int Index { get; }
        internal long Generation { get; }
        public SourceIdentity Identity { get; }
        public bool IsAlive => Owner != null && Owner.Owns(this);
        internal ThermalSourceLease(ThermalWorld owner, int index, long generation, SourceIdentity identity)
        { Owner = owner; Index = index; Generation = generation; Identity = identity; }
        public void Dispose() => Owner?.Close(this);
    }
}
