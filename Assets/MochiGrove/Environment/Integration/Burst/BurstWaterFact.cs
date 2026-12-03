using System;
using System.Collections.Generic;
using MochiGrove.Environment.Runtime.Burst;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Environment.Integration.Burst
{
    public readonly struct BurstWaterFact
    {
        public readonly ActionExecutionId Execution;
        public readonly string SourceId;
        public readonly IReadOnlyList<BurstWaterCredit> Credits;

        internal BurstWaterFact(in ActionExecutionId execution, string sourceId, IReadOnlyList<BurstWaterCredit> credits)
        {
            Execution = execution;
            SourceId = sourceId;
            var copy = new BurstWaterCredit[credits.Count];
            for (int i = 0; i < copy.Length; i++) copy[i] = credits[i];
            Credits = Array.AsReadOnly(copy);
        }
    }
}
