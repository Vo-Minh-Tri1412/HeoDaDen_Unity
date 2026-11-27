using System;

namespace MochiGrove.Environment.Runtime
{
    public readonly struct EnvironmentRegion : IEquatable<EnvironmentRegion>, IComparable<EnvironmentRegion>
    {
        public int X { get; }
        public int Z { get; }
        public EnvironmentRegion(int x, int z) { X = x; Z = z; }
        public bool Equals(EnvironmentRegion other) => X == other.X && Z == other.Z;
        public override bool Equals(object obj) => obj is EnvironmentRegion other && Equals(other);
        public override int GetHashCode() => unchecked(X * 397 ^ Z);
        public int CompareTo(EnvironmentRegion other) { int x = X.CompareTo(other.X); return x != 0 ? x : Z.CompareTo(other.Z); }
        public override string ToString() => X + "," + Z;
    }
}
