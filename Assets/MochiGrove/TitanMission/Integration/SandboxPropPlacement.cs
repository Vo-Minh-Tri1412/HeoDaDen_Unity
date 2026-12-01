using System;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal sealed class SandboxPropPlacement
    {
        [SerializeField] private string id;
        [SerializeField] private MovableWorldObject prefab;
        [SerializeField] private Vector3 offset;
        internal Guid Id => Guid.ParseExact(id, "N");
        internal MovableWorldObject Prefab => prefab;
        internal Vector3 Offset => offset;
    }
}
