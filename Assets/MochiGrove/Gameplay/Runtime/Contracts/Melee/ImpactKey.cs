using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Gameplay.Runtime.Contracts.Melee
{
    /// <summary>Melee assigns a hit-window identity for world commits, deduplication, and Information.</summary>
    public readonly struct ImpactKey : IEquatable<ImpactKey>
    {
        public readonly ActionExecutionId Execution;
        public readonly string WindowId;
        public readonly SubjectRef? Recipient;
        public readonly string WorldFeatureId;
        public ImpactKey(ActionExecutionId execution, string windowId, SubjectRef? recipient, string worldFeatureId) =>
            (Execution, WindowId, Recipient, WorldFeatureId) =
            (execution, windowId, recipient, worldFeatureId);

        public bool Equals(ImpactKey other) =>
            Execution.Equals(other.Execution) && StringComparer.Ordinal.Equals(WindowId, other.WindowId) &&
            Nullable.Equals(Recipient, other.Recipient) &&
            StringComparer.Ordinal.Equals(WorldFeatureId, other.WorldFeatureId);

        public override bool Equals(object obj) => obj is ImpactKey other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Execution, WindowId, Recipient, WorldFeatureId);
    }
}
