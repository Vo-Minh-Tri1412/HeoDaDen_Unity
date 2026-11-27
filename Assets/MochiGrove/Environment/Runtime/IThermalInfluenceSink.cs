using UnityEngine;

namespace MochiGrove.Environment.Runtime
{
    public interface IThermalInfluenceSink
    {
        ThermalFailure TryOpen(SourceIdentity identity, ThermalSourceSnapshot profile, Bounds preparedFootprint, out IThermalInfluence influence);
    }
}
