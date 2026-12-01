using System;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime
{
    [Serializable]
    public sealed class SandboxPropState
    {
        public string id;
        public Vector3 position;
        public Quaternion rotation;
        public double celsius, liquidFraction;
        public bool hasDurability;
        public float health;
    }
}
