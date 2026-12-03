using System;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.PlayerFoundation.Runtime
{
    /// <summary>Magic owns Burst admission and release for input, Agent decisions, and animation.</summary>
    public interface IBurstCasting
    {
        AbilityFailure TryStart(in ActionExecutionId execution, string elementId, string methodId,
            long tick, float minimumManaAfterRelease);
        event Action<BurstRelease> Released;
    }
}
