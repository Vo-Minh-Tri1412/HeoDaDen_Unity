using System;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime
{
    [Serializable]
    public sealed class SandboxObservation
    {
        public string id;
        public SandboxObservationKind kind;
        public Vector3 position;
        public float heading;
        public bool hasHeading;
        public string detail;
        public double observedAt;
    }
}
