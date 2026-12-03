using MochiGrove.Gameplay.Runtime.Physics;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Presentation
{
    internal sealed class GroundedLeg
    {
        private readonly Transform thigh, knee, ankle, sole, root;
        private readonly Quaternion flatAnkle;
        private readonly Vector3 ankleToSole;
        private readonly float upperLength, lowerLength;
        private Collider support;
        private Vector3 supportPoint, supportNormal;
        private Vector3 target;
        private Quaternion rotation;
        private float weight;
        private double plantedAt;

        internal GroundedLeg(Animator animator, Transform sole, FootSide side)
        {
            bool left = side == FootSide.Left;
            root = animator.transform;
            this.sole = sole;
            thigh = animator.GetBoneTransform(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
            knee = animator.GetBoneTransform(left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
            ankle = animator.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
            flatAnkle = Quaternion.Inverse(root.rotation) * ankle.rotation;
            ankleToSole = Quaternion.Inverse(ankle.rotation) * (sole.position - ankle.position);
            upperLength = Vector3.Distance(thigh.position, knee.position);
            lowerLength = Vector3.Distance(knee.position, ankle.position);
        }

        internal void Reset()
        {
            support = null;
            weight = 0f;
        }

        internal float SetTarget(ActorPhysicsQuery query, FootContactProfile profile, bool moving,
            bool plant, double phase, float poseWeight)
        {
            weight = 0f;
            if (!moving || plant)
            {
                support = null;
                var ray = new Ray(sole.position + Vector3.up * profile.ProbeTop, Vector3.down);
                if (query.Raycast(ray, profile.ProbeLength, out var hit) && hit.normal.y >= .55f)
                {
                    support = hit.collider;
                    supportPoint = support.transform.InverseTransformPoint(hit.point);
                    supportNormal = support.transform.InverseTransformDirection(hit.normal);
                    plantedAt = phase;
                }
            }

            // The planted foot stays on the same patch until push-off. Fade the
            // constraint during the remainder of the step to let the clip swing.
            float stance = moving ? Mathf.Clamp01((float)(1.05 - (phase - plantedAt)) / .35f) : 1f;
            if (!support || stance <= 0f) return 0f;
            Vector3 contact = support.transform.TransformPoint(supportPoint);
            if ((contact - sole.position).sqrMagnitude > .45f * .45f)
            {
                Reset();
                return 0f;
            }

            Vector3 normal = support.transform.TransformDirection(supportNormal);
            Quaternion slope = Quaternion.FromToRotation(Vector3.up, normal);
            weight = poseWeight * stance;
            rotation = Quaternion.Slerp(ankle.rotation, slope * root.rotation * flatAnkle, weight);
            target = Vector3.Lerp(ankle.position, contact - rotation * ankleToSole, weight);

            Vector3 offset = target - thigh.position;
            float reach = upperLength + lowerLength - .002f;
            float verticalReach = Mathf.Sqrt(Mathf.Max(0f, reach * reach - offset.x * offset.x - offset.z * offset.z));
            return Mathf.Max(0f, -offset.y - verticalReach);
        }

        internal void Solve()
        {
            if (weight <= 0f) return;
            Vector3 hip = thigh.position;
            Vector3 direction = target - hip;
            float distance = direction.magnitude;
            if (distance < .001f) return;
            direction /= distance;
            distance = Mathf.Clamp(distance, Mathf.Abs(upperLength - lowerLength) + .002f, upperLength + lowerLength - .002f);

            Vector3 bend = Vector3.ProjectOnPlane(knee.position - hip, direction);
            if (bend.sqrMagnitude < .00001f) bend = Vector3.ProjectOnPlane(root.forward, direction);
            float along = (upperLength * upperLength + distance * distance - lowerLength * lowerLength) / (2f * distance);
            float outward = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
            Vector3 wantedKnee = hip + direction * along + bend.normalized * outward;
            thigh.rotation = Quaternion.FromToRotation(knee.position - hip, wantedKnee - hip) * thigh.rotation;
            knee.rotation = Quaternion.FromToRotation(ankle.position - knee.position,
                hip + direction * distance - knee.position) * knee.rotation;
            ankle.rotation = rotation;
        }
    }
}
