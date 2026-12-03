using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime
{
    /// <summary>Magic owns the Burst quote consumed by effect preparation and ability UI.</summary>
    public readonly struct BurstPlan
    {
        public readonly ActionExecutionId Execution;
        public readonly string ElementId, MethodId, ProfileId, RegionId;
        public readonly Vector3 Origin;
        public readonly long Tick, EndTick;
        public readonly float RadiusMeters, CostMana;
        public BurstPlan(ActionExecutionId execution, string elementId, string methodId,
            string profileId, string regionId, Vector3 origin, long tick, long endTick,
            float radiusMeters, float costMana) =>
            (Execution, ElementId, MethodId, ProfileId, RegionId, Origin, Tick, EndTick, RadiusMeters, CostMana) =
            (execution, elementId, methodId, profileId, regionId, origin, tick, endTick, radiusMeters, costMana);
    }
}
