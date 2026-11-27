using System;

namespace MochiGrove.Environment.Runtime
{
    // A world instance supplies island identity; this key never uses Unity instance IDs.
    public readonly struct EnvironmentKey : IEquatable<EnvironmentKey>, IComparable<EnvironmentKey>
    {
        public EnvironmentKind Kind { get; }
        public int X { get; }
        public int Y { get; }
        public int Z { get; }
        public Guid BodyId { get; }
        private EnvironmentKey(EnvironmentKind kind, int x, int y, int z, Guid id)
        { Kind = kind; X = x; Y = y; Z = z; BodyId = id; }
        public static EnvironmentKey Surface(int x, int z) => new EnvironmentKey(EnvironmentKind.Surface, x, 0, z, Guid.Empty);
        public static EnvironmentKey Air(int x, int y, int z) => new EnvironmentKey(EnvironmentKind.Air, x, y, z, Guid.Empty);
        public static EnvironmentKey Body(Guid id)
        { if (id == Guid.Empty) throw new ArgumentException("Body requires a persistent instance/spawn GUID."); return new EnvironmentKey(EnvironmentKind.Body, 0, 0, 0, id); }
        public bool Equals(EnvironmentKey other) => Kind == other.Kind && X == other.X && Y == other.Y && Z == other.Z && BodyId == other.BodyId;
        public override bool Equals(object obj) => obj is EnvironmentKey other && Equals(other);
        public override int GetHashCode() => unchecked(((((int)Kind * 397 ^ X) * 397 ^ Y) * 397 ^ Z) * 397 ^ BodyId.GetHashCode());
        public int CompareTo(EnvironmentKey other)
        {
            int v = Kind.CompareTo(other.Kind); if (v != 0) return v;
            v = X.CompareTo(other.X); if (v != 0) return v;
            v = Y.CompareTo(other.Y); if (v != 0) return v;
            v = Z.CompareTo(other.Z); return v != 0 ? v : BodyId.CompareTo(other.BodyId);
        }
        public override string ToString() => Kind == EnvironmentKind.Body ? "Body:" + BodyId : Kind + ":" + X + "," + Y + "," + Z;
    }
}
