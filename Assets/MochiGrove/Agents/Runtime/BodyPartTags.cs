using System;

namespace MochiGrove.Agents.Runtime
{
    [Flags]
    public enum BodyPartTags
    {
        None = 0,
        HitZone = 1,
        Mobility = 2,
        CarryPoint = 4,
        Sight = 8,
        Hearing = 16,
        Smell = 32
    }
}
