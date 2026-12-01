using System;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.WorldObjects
{
    [DisallowMultipleComponent]
    public sealed class WorldObjectIdentity : MonoBehaviour
    {
        [SerializeField] private string instanceGuid;

        public Guid Id => Guid.TryParse(instanceGuid, out var id) && id != Guid.Empty
            ? id
            : throw new InvalidOperationException("A placed world object needs its own GUID: " + name);
    }
}
