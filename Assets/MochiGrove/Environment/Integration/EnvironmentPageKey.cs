using System;

namespace MochiGrove.Environment.Integration
{
    internal readonly struct EnvironmentPageKey : IEquatable<EnvironmentPageKey>
    {
        internal int X { get; }
        internal int Y { get; }
        internal int Z { get; }
        internal EnvironmentPageKey(int x, int y, int z) { X = x; Y = y; Z = z; }
        public bool Equals(EnvironmentPageKey other) => X == other.X && Y == other.Y && Z == other.Z;
        public override bool Equals(object obj) => obj is EnvironmentPageKey other && Equals(other);
        public override int GetHashCode() => unchecked((X * 397 ^ Y) * 397 ^ Z);
    }
}
