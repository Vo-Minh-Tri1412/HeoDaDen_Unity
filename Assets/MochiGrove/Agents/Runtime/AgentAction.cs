using System;
using Unity.Profiling;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    [Serializable]
    public sealed class AgentAction
    {
        private static readonly ProfilerMarker CommitMarker = new("MochiGrove.Agents.Commit");

        [SerializeField] private string intentId;
        [SerializeField] private long execution;
        [SerializeField] private AgentActionPhase phase;
        [NonSerialized] private bool applying;

        public string IntentId => intentId;
        public long Execution => execution;
        public AgentActionPhase Phase => phase;

        public bool TryEnter(string intent)
        {
            if (string.IsNullOrWhiteSpace(intent)) throw new ArgumentException("Expected an intent ID.", nameof(intent));
            if (applying || phase is AgentActionPhase.Entry or AgentActionPhase.Execute) return false;
            execution = checked(execution + 1);
            intentId = intent;
            phase = AgentActionPhase.Entry;
            return true;
        }

        public bool TryExecute()
        {
            if (phase != AgentActionPhase.Entry) return false;
            phase = AgentActionPhase.Execute;
            return true;
        }

        // The target owner validates and commits atomically. False means it made no change.
        public bool TryCommit(Func<bool> apply)
        {
            using var _ = CommitMarker.Auto();
            if (apply == null) throw new ArgumentNullException(nameof(apply));
            if (phase != AgentActionPhase.Execute) return false;
            phase = AgentActionPhase.Commit;
            applying = true;
            try
            {
                if (apply()) return true;
                phase = AgentActionPhase.Execute;
                return false;
            }
            finally { applying = false; }
        }

        public bool TryInterrupt()
        {
            if (phase is not (AgentActionPhase.Entry or AgentActionPhase.Execute)) return false;
            phase = AgentActionPhase.Interrupt;
            return true;
        }
    }
}
