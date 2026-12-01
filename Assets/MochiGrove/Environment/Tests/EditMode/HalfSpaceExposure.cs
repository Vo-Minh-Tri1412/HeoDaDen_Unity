using MochiGrove.Environment.Runtime;
using UnityEngine;

namespace MochiGrove.Environment.Tests.EditMode
{
    public sealed class HalfSpaceExposure : IEnvironmentExposure
    {
        public bool Exposed(Vector3 source, Vector3 sample, EnvironmentKey target) => sample.x >= 0;
    }
}
