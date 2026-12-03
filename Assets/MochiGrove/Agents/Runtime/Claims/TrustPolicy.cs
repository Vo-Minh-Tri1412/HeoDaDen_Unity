using System;
using UnityEngine;

namespace MochiGrove.Agents.Runtime.Claims
{
    [Serializable]
    public sealed class TrustPolicy
    {
        // TODO(author) Tune how this agent trusts this speaker and which hooks apply when trust is low.
        [SerializeField, Range(0, 100)] private int initial, lowAtOrBelow;
        [SerializeField] private TrustBehaviour lowTrustBehaviour;

        public int Initial => initial;
        public int LowAtOrBelow => lowAtOrBelow;
        public TrustBehaviour LowTrustBehaviour => lowTrustBehaviour;
        public bool IsValid => initial >= 0 && initial <= 100 && lowAtOrBelow >= 0 && lowAtOrBelow <= 100 &&
            (lowTrustBehaviour & ~(TrustBehaviour.Verify | TrustBehaviour.StayClose | TrustBehaviour.FewerFarTasks)) == 0;

        public TrustPolicy(int initial, int lowAtOrBelow, TrustBehaviour lowTrustBehaviour)
        {
            (this.initial, this.lowAtOrBelow, this.lowTrustBehaviour) = (initial, lowAtOrBelow, lowTrustBehaviour);
            if (!IsValid)
                throw new ArgumentException("Invalid trust policy.");
        }
    }
}
