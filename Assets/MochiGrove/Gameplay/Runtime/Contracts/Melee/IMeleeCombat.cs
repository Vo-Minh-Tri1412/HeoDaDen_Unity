using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Gameplay.Runtime.Contracts.Melee
{
    /// <summary>Melee owns strike progression, guard resources, and hit deduplication for action adapters and projection.</summary>
    public interface IMeleeCombat
    {
        MeleeAdmission Submit(in MeleeIntent intent);
        bool QueueLanding(in LandingRead landing);
        void Step(long tick, List<HitResolved> impacts,
            List<(ActionExecutionId execution, string definitionId, int sequence,
                MeleePhase phase, long startTick, long? endTick)> phases);
        bool TryReadResources(in SubjectRef agent, out (float stamina, float staminaCap,
            float balance, float balanceCap, long reactionUntil) resources);
    }
}
