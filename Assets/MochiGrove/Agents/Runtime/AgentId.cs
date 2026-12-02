using System;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    [Serializable]
    public struct AgentId : IEquatable<AgentId>
    {
        [SerializeField] private string value;

        public string Value => value ?? string.Empty;
        public bool IsValid => !string.IsNullOrWhiteSpace(value);

        public AgentId(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value != value.Trim())
                throw new ArgumentException("Expected a non-empty stable agent ID.", nameof(value));
            this.value = value;
        }

        public bool Equals(AgentId other) => StringComparer.Ordinal.Equals(Value, other.Value);
        public override bool Equals(object obj) => obj is AgentId other && Equals(other);
        public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);
        public override string ToString() => Value;
    }
}
