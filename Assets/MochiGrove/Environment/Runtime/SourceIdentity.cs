using System;

namespace MochiGrove.Environment.Runtime
{
    public readonly struct SourceIdentity : IEquatable<SourceIdentity>, IComparable<SourceIdentity>
    {
        public Guid Owner { get; }
        public long Execution { get; }
        public SourceIdentity(Guid owner, long execution)
        { if (owner == Guid.Empty || execution <= 0) throw new ArgumentException("Source requires owner and positive execution."); Owner = owner; Execution = execution; }
        public bool Equals(SourceIdentity other) => Owner == other.Owner && Execution == other.Execution;
        public override bool Equals(object obj) => obj is SourceIdentity other && Equals(other);
        public override int GetHashCode() => unchecked(Owner.GetHashCode() * 397 ^ Execution.GetHashCode());
        public int CompareTo(SourceIdentity other) { int v = Owner.CompareTo(other.Owner); return v != 0 ? v : Execution.CompareTo(other.Execution); }
        public bool IsValid => Owner != Guid.Empty && Execution > 0;
    }
}
