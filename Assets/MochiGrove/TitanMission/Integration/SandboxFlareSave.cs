using System;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal sealed class SandboxFlareSave
    {
        public string traceId, element, profile;
        public long execution, launched, expires;
        public Vector3 origin;
    }
}
