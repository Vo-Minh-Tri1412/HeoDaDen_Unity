using UnityEngine;
using UnityEngine.SceneManagement;

namespace MochiGrove.NpcReaction.Runtime
{
    public sealed class ReactionSensor
    {
        // Geometry belonging to the observer or target should be on layers excluded by blockerMask.
        public SightReading Sample(Transform eyes, ReactionTarget target, float range, float fov, LayerMask blockerMask)
        {
            if (!eyes || !target || !target.isActiveAndEnabled) return default;
            float minimumDot = Mathf.Cos(fov * .5f * Mathf.Deg2Rad);
            Vector3 origin = eyes.position;
            var scene = eyes.gameObject.scene.GetPhysicsScene();
            for (int i = 0; i < target.SampleCount; i++)
            {
                var sample = target.Sample(i);
                if (!sample || !sample.gameObject.activeInHierarchy) continue;
                Vector3 offset = sample.position - origin;
                float lengthSquared = offset.sqrMagnitude;
                if (lengthSquared <= .000001f || lengthSquared > range * range) continue;
                float distance = Mathf.Sqrt(lengthSquared);
                Vector3 direction = offset / distance;
                if (Vector3.Dot(eyes.forward, direction) < minimumDot) continue;
                if (!scene.Raycast(origin, direction, distance, blockerMask, QueryTriggerInteraction.Ignore))
                    return new SightReading(target, sample.position);
            }
            return default;
        }
    }
}
