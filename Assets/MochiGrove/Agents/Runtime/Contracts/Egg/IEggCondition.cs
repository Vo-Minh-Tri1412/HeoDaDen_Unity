using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>EggCondition owns vitality and integrity for MissionFlow, custody, and egg presentation.</summary>
    public interface IEggCondition
    {
        bool TryRead(Guid egg, out (float fresh01, float integrity01, EggLoss loss) state);
        void Step(Guid egg, long throughTick);
        bool TryImpact(Guid egg, in ActionEffectKey impact, long tick, float joules);
        event Action<EggLost> Lost;
    }
}
