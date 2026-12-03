using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.EggCondition
{
    public struct EggConditionState
    {
        public Guid Egg;
        public string DefinitionId;
        public SubjectRef Recipient;
        public long Tick, LossRevision;
        public double Freshness, Integrity;
        public EggLoss Loss;
        public long DecayStartTick;
        public double DecayStartFreshness, DecayPerTick;
    }
}
