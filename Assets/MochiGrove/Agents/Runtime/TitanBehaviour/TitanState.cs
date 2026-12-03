using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;

namespace MochiGrove.Agents.Runtime.TitanBehaviour
{
    public struct TitanState
    {
        public SubjectRef Mother;
        public int Version;
        public Guid Egg;
        public string DefinitionId, IntentId, PriorIntentId, ThreatObservationId;
        public long Tick, ThreatExpires, StrikeReadyTick;
        public float Curiosity;
        public SubjectRef? Threat;
        public ActionExecutionId? Strike;
        public bool RoutineInterrupted;
        public TitanMemory[] Memory;
        public ImpactKey[] Impacts;
    }
}
