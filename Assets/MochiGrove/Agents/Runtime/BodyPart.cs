using System;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    [Serializable]
    public struct BodyPart
    {
        [SerializeField] private string id, parentId;
        [SerializeField] private BodyPartTags tags;
        [SerializeField, Min(0)] private float hitMultiplier, mass, exposedArea, baseInsulation;
        [SerializeField] private bool canCoverWithArmor;

        public string Id => id;
        public string ParentId => parentId;
        public BodyPartTags Tags => tags;
        public float HitMultiplier => hitMultiplier;
        public float Mass => mass;
        public float ExposedArea => exposedArea;
        public float BaseInsulation => baseInsulation;
        public bool CanCoverWithArmor => canCoverWithArmor;
    }
}
