using System;

namespace MochiGrove.Gameplay.Runtime.Contracts.Actions
{
    /// <summary>The committing action owner assigns an effect identity for Information, persistence, and downstream effect owners.</summary>
    public readonly struct ActionEffectKey : IEquatable<ActionEffectKey>
    {
        public readonly ActionExecutionId Execution;
        public readonly string EffectId;
        public readonly int Ordinal;
        public readonly SubjectRef? Recipient;
        public ActionEffectKey(ActionExecutionId execution, string effectId, int ordinal, SubjectRef? recipient) =>
            (Execution, EffectId, Ordinal, Recipient) = (execution, effectId, ordinal, recipient);

        public bool Equals(ActionEffectKey other) =>
            Execution.Equals(other.Execution) && StringComparer.Ordinal.Equals(EffectId, other.EffectId) &&
            Ordinal == other.Ordinal && Nullable.Equals(Recipient, other.Recipient);

        public override bool Equals(object obj) => obj is ActionEffectKey other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Execution, EffectId, Ordinal, Recipient);
    }
}
