using System;

namespace MochiGrove.Environment.Runtime
{
    public interface IThermalInfluence : IDisposable
    {
        bool IsActive { get; }
        ThermalFailure Apply(SweptInfluenceInterval interval);
    }
}
