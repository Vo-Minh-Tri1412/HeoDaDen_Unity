using MochiGrove.Environment.Runtime;
using UnityEngine;

namespace MochiGrove.Environment.Tests.EditMode
{
    public sealed class OpenExposure : IEnvironmentExposure
    {
        public bool Exposed(Vector3 source, Vector3 sample, EnvironmentKey target) => true;
    }
}
