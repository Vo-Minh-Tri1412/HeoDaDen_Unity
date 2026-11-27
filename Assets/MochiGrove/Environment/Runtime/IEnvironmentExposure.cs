using UnityEngine;

namespace MochiGrove.Environment.Runtime
{
    public interface IEnvironmentExposure
    {
        bool Exposed(Vector3 source, Vector3 sample, EnvironmentKey target);
    }
}
