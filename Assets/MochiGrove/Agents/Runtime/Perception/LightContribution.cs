using System;

namespace MochiGrove.Agents.Runtime
{
    public readonly struct LightContribution
    {
        public float Amount { get; }
        public long StartTick { get; }
        public long ExpiresTick { get; }

        public LightContribution(float amount, long startTick, long expiresTick)
        {
            if (!float.IsFinite(amount) || startTick < 0 || expiresTick <= startTick)
                throw new ArgumentException("Invalid light contribution.");
            (Amount, StartTick, ExpiresTick) = (amount, startTick, expiresTick);
        }
    }
}
