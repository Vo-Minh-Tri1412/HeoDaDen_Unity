using System;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    [Serializable]
    public struct AgentCadence
    {
        [Min(0)] public int scanTicks, evaluateTicks;

        internal bool IsValid => scanTicks >= 0 && evaluateTicks >= 0;

        public AgentCadence(int scanTicks, int evaluateTicks)
        {
            if (scanTicks < 0) throw new ArgumentOutOfRangeException(nameof(scanTicks));
            if (evaluateTicks < 0) throw new ArgumentOutOfRangeException(nameof(evaluateTicks));
            this.scanTicks = scanTicks;
            this.evaluateTicks = evaluateTicks;
        }
    }
}
