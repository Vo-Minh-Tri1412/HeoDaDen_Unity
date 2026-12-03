using System;

namespace MochiGrove.Gameplay.Runtime.Contracts.Actions
{
    /// <summary>The subject registry issues an instance and incarnation for action owners, perception, and presentation.</summary>
    public readonly struct SubjectRef : IEquatable<SubjectRef>
    {
        public readonly SubjectKind Kind;
        public readonly string InstanceId;
        public readonly int Generation;
        public SubjectRef(SubjectKind kind, string instanceId, int generation) =>
            (Kind, InstanceId, Generation) = (kind, instanceId, generation);

        public bool Equals(SubjectRef other) =>
            Kind == other.Kind && StringComparer.Ordinal.Equals(InstanceId, other.InstanceId) && Generation == other.Generation;

        public override bool Equals(object obj) => obj is SubjectRef other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Kind, InstanceId, Generation);
    }
}
