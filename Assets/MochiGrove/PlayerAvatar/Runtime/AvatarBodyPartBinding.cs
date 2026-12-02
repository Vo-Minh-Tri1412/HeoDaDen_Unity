using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.PlayerAvatar.Runtime
{
    [Serializable]
    public struct AvatarBodyPartBinding
    {
        [SerializeField] private string partId;
        [SerializeField] private Transform anchor;
        [SerializeField] private Collider[] colliders;

        public string PartId => partId;
        public Transform Anchor => anchor;
        public IReadOnlyList<Collider> Colliders => colliders;
    }
}
