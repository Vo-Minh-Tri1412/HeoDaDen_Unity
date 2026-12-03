using System;
using UnityEngine;

namespace MochiGrove.Agents.Runtime.Claims
{
    [Serializable]
    public sealed class ClaimDefinition
    {
        [SerializeField] private string id;
        [SerializeField] private EvidenceCriterion contradiction;
        // TODO(author) Choose what proves this statement false and how much trust it costs.
        [SerializeField, Range(1, 100)] private int trustLoss;

        public string Id => id;
        public EvidenceCriterion Contradiction => contradiction;
        public int TrustLoss => trustLoss;
        public bool IsValid => !string.IsNullOrWhiteSpace(id) && contradiction.IsValid && trustLoss > 0 && trustLoss <= 100;

        public ClaimDefinition(string id, in EvidenceCriterion contradiction, int trustLoss)
        {
            (this.id, this.contradiction, this.trustLoss) = (id, contradiction, trustLoss);
            if (!IsValid)
                throw new ArgumentException("Invalid claim definition.");
        }
    }
}
