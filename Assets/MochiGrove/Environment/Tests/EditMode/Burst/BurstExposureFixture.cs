using MochiGrove.Environment.Runtime;
using UnityEngine;

namespace MochiGrove.Environment.Tests.EditMode.Burst
{
    internal sealed class BurstExposureFixture : IEnvironmentExposure
    {
        internal bool HalfCovered;
        public bool Exposed(Vector3 source, Vector3 sample, EnvironmentKey target) => !HalfCovered || sample.x > 0;
    }
}
