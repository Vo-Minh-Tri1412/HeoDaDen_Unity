using System;

namespace MochiGrove.Environment.Runtime
{
    public readonly struct ThermalContactKey : IEquatable<ThermalContactKey>, IComparable<ThermalContactKey>
    {
        public EnvironmentKey A { get; }
        public EnvironmentKey B { get; }
        public ThermalContactKey(EnvironmentKey a, EnvironmentKey b)
        { if (a.Equals(b)) throw new ArgumentException("Self heat transfer is invalid."); bool order = a.CompareTo(b) < 0; A = order ? a : b; B = order ? b : a; }
        public bool Equals(ThermalContactKey other) => A.Equals(other.A) && B.Equals(other.B);
        public override bool Equals(object obj) => obj is ThermalContactKey other && Equals(other);
        public override int GetHashCode() => unchecked(A.GetHashCode() * 397 ^ B.GetHashCode());
        public int CompareTo(ThermalContactKey other) { int v = A.CompareTo(other.A); return v != 0 ? v : B.CompareTo(other.B); }
    }
}
