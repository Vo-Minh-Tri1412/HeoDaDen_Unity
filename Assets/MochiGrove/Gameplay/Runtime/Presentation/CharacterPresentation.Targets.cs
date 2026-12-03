using UnityEngine;
using UnityEngine.Playables;

namespace MochiGrove.Gameplay.Runtime.Presentation
{
    public sealed partial class CharacterPresentation
    {
        private Transform head, leftUpper, leftLower, leftHand, rightUpper, rightLower, rightHand;
        private Vector3? lookPoint;
        private Pose? leftHandTarget, rightHandTarget;

        public void BindActionView(ICharacterActionView source) => actionView = source;

        public void SetDetail(bool evaluate)
        {
            if (near == evaluate) return;
            near = evaluate;
            if (graph.IsValid())
            {
                if (evaluate) graph.Play();
                else graph.Stop();
            }
            if (animator) animator.enabled = evaluate;
            plantMask = 0;
            leftLeg?.Reset();
            rightLeg?.Reset();
        }

        public void BindUpperBodyMask(AvatarMask mask)
        {
            upperMask = mask;
            if (graph.IsValid()) ConfigureUpperCast();
        }

        public void ReadTargets(Vector3? look, Pose? left, Pose? right) =>
            (lookPoint, leftHandTarget, rightHandTarget) = (look, left, right);

        private void ConfigureUpperCast()
        {
            if (layers.GetInput(1).IsValid()) layers.DisconnectInput(1);
            upperCast = upperMask && animator.isHuman;
            if (upperCast)
            {
                if (mixer.GetInput(5).IsValid()) mixer.DisconnectInput(5);
                graph.Connect(motions[5], 0, layers, 1);
                layers.SetLayerMaskFromAvatarMask(1, upperMask);
            }
            else if (!mixer.GetInput(5).IsValid())
            {
                graph.Connect(motions[5], 0, mixer, 5);
            }
        }

        private void CacheTargets()
        {
            if (!animator.isHuman) return;
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            leftUpper = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            leftLower = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            rightUpper = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            rightLower = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        }

        private void ApplyTargets()
        {
            if (!animator.isHuman || killed) return;
            if (lookPoint.HasValue && head && ActionWeight < .5f)
            {
                Vector3 direction = lookPoint.Value - head.position;
                if (direction.sqrMagnitude > .01f)
                {
                    Quaternion swing = Quaternion.FromToRotation(animator.transform.forward, direction);
                    head.rotation = Quaternion.RotateTowards(Quaternion.identity, swing, 30) * head.rotation;
                }
            }
            ApplyHand(leftHandTarget, leftUpper, leftLower, leftHand);
            ApplyHand(rightHandTarget, rightUpper, rightLower, rightHand);
        }

        private void ApplyHand(Pose? target, Transform upper, Transform lower, Transform hand)
        {
            if (!target.HasValue || !upper || !lower || !hand) return;
            var pose = target.Value;
            float upperLength = Vector3.Distance(upper.position, lower.position);
            float lowerLength = Vector3.Distance(lower.position, hand.position);
            if ((pose.position - upper.position).sqrMagnitude > Mathf.Pow(upperLength + lowerLength + .025f, 2)) return;
            GroundedLeg.SolveChain(upper, lower, hand, pose.position, pose.rotation, -animator.transform.up,
                upperLength, lowerLength);
        }
    }
}
