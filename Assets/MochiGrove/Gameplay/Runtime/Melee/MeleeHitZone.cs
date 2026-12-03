using System;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    [Serializable]
    public struct MeleeHitZone
    {
        [SerializeField] private string featureId, partId, surfaceId;
        [SerializeField] private HumanBodyBones bone;
        [SerializeField] private Vector3 localCenter;
        [SerializeField, Min(0)] private float radiusMetres;
        [SerializeField] private int priority;

        public string FeatureId => featureId;
        public string PartId => partId;
        public string SurfaceId => surfaceId;
        public HumanBodyBones Bone => bone;
        public Vector3 LocalCenter => localCenter;
        public float RadiusMetres => radiusMetres;
        public int Priority => priority;

        public MeleeHitZone(string featureId, string partId, string surfaceId, HumanBodyBones bone,
            Vector3 localCenter, float radiusMetres, int priority = 0)
        {
            this.featureId = featureId;
            this.partId = partId;
            this.surfaceId = surfaceId;
            this.bone = bone;
            this.localCenter = localCenter;
            this.radiusMetres = radiusMetres;
            this.priority = priority;
        }
    }
}
