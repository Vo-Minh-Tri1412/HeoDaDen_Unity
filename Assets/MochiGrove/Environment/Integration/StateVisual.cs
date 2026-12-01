using System;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    /// <summary>Data entry binding a physical MatterState to its shader tint and pooled VFX.</summary>
    [Serializable]
    public struct StateVisual
    {
        public MatterState state;
        public Color tint;
        [Min(0.1f)] public float transitionSpeed;
        public GameObject vfxPrefab;
        public bool persistentVfx;
        public Vector3 vfxScale;
    }
}
