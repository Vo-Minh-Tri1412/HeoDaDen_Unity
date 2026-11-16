using System;

namespace MochiGrove.Gameplay.Runtime.Actions
{
    public readonly struct ActionToken : IEquatable<ActionToken>
    {
        private readonly ActionCoordinator owner;
        public long Value { get; }
        internal ActionToken(ActionCoordinator source, long value) { owner = source; Value = value; }
        public bool Equals(ActionToken other) => ReferenceEquals(owner, other.owner) && Value == other.Value;
        public override bool Equals(object obj) => obj is ActionToken other && Equals(other);
        public override int GetHashCode() => (owner == null ? 0 : owner.GetHashCode()) ^ Value.GetHashCode();
    }
}
