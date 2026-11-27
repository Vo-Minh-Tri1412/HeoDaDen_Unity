using UnityEngine;

namespace MochiGrove.Environment.Runtime
{
    // Optional conservative region proof. false means "unknown", never "approximately clear".
    public interface IUniformEnvironmentExposure : IEnvironmentExposure
    {
        bool TryUniformExposure(Vector3 source, Bounds region, EnvironmentKey target, out bool exposed);
    }
}
