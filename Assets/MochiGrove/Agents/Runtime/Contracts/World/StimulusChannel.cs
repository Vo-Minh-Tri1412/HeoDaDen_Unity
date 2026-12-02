using System;

namespace MochiGrove.Agents.Runtime
{
    [Flags]
    public enum StimulusChannel
    {
        None = 0,
        Sight = 1,
        Hearing = 2,
        Scent = 4
    }
}
