using System;
using MochiGrove.Gameplay.Runtime.Contracts.Movement;
using MochiGrove.Gameplay.Runtime.Movement;
using MochiGrove.Gameplay.Runtime.Physics;
using MochiGrove.Gameplay.Runtime.Timing;
using UnityEngine;
using UnityEngine.Playables;

namespace MochiGrove.Gameplay.Runtime.Presentation
{
    public sealed partial class CharacterPresentation
    {
        [SerializeField, Min(0)] private float crouchLowering;
        [SerializeField] private Vector3 contactOffset = new(.13f, 0, .16f);
        private LocomotionStream locomotion;
        private GaitClock fixedGait;
        private float fallbackSpacing;
        private long movementTick = -1;
        private int plantMask;
        private double Cycle => fixedGait.Steps * .5 - Math.Floor(fixedGait.Steps * .5);
        public CharacterStance Stance { get; set; }
        public ILocomotionRead Locomotion => locomotion;

        public void ConfigureRig(Animator target, CharacterClipSet source, Transform effectsOrigin,
            ActorPhysicsQuery support, bool useRestPoseSoles = false)
        {
            if (animator || graph.IsValid()) throw new InvalidOperationException("Rig is already configured.");
            if (!target || !source || !effectsOrigin) throw new ArgumentException("Rig, clips and origin are required.");
            animator = target;
            clips = source;
            castingSocket = effectsOrigin;
            contactQuery = support;
            if (useRestPoseSoles && animator.isHuman)
            {
                hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                leftSole = MakeRestSole(HumanBodyBones.LeftFoot);
                rightSole = MakeRestSole(HumanBodyBones.RightFoot);
                if (hips && leftSole && rightSole)
                {
                    leftLeg = new GroundedLeg(animator, leftSole, FootSide.Left);
                    rightLeg = new GroundedLeg(animator, rightSole, FootSide.Right);
                }
            }
            if (Application.isPlaying && isActiveAndEnabled) CreateGraph();
        }

        private Transform MakeRestSole(HumanBodyBones bone)
        {
            var ankle = animator.GetBoneTransform(bone);
            if (!ankle) return null;
            var sole = new GameObject(bone.ToString() + "Sole").transform;
            sole.SetParent(ankle, false);
            Vector3 local = animator.transform.InverseTransformPoint(ankle.position);
            local.y = 0;
            sole.position = animator.transform.TransformPoint(local);
            return sole;
        }

        public void BindLocomotion(LocomotionStream stream, float metresPerContact)
        {
            if (stream == null || !float.IsFinite(metresPerContact) || metresPerContact <= 0)
                throw new ArgumentException("A locomotion stream and positive contact spacing are required.");
            locomotion = stream;
            fallbackSpacing = metresPerContact;
            fixedGait = new GaitClock();
            movementTick = -1;
        }

        public void StepLocomotion(Vector3 feet, Vector3 localVelocity, bool supported, bool canPlant,
            long tick, float movementBlend)
        {
            if (fixedGait == null || tick <= movementTick) return;
            movementTick = tick;
            ReadGroundPose(supported, tick * SimulationClock.StepSeconds);
            float speed = localVelocity.magnitude;
            bool moving = supported && canPlant && Stance != CharacterStance.Mounted &&
                (footContacts ? footContacts.IsMoving(speed) : speed > .05f);
            double distance = speed * SimulationClock.StepSeconds;
            double stepDistance = distance / fallbackSpacing;
            float run = 0f, sprint = 0f;
            if (moving && footContacts && footContacts.GroundFeet)
            {
                footContacts.BlendBySpeed(speed, clips.Sprint, out _, out float walk, out float running, out sprint);
                run = walk + running > 0 ? running / (walk + running) : 0;
                stepDistance = footContacts.Advance(speed, run, sprint, SimulationClock.StepSeconds);
            }
            else if (moving)
            {
                run = Mathf.InverseLerp(.5f, .75f, movementBlend);
                sprint = clips.Sprint ? Mathf.InverseLerp(.75f, 1, movementBlend) : 0;
            }
            fixedGait.Advance(moving, stepDistance, out long first, out long last);
            if (!moving) plantMask = 0;
            string stance = Stance switch
            {
                CharacterStance.CrouchSneak => "crouch-sneak",
                CharacterStance.Carry => "carry",
                CharacterStance.Mounted => "mounted",
                _ => "stand"
            };
            string gaitId = !supported ? "air" : !moving ? "idle" : sprint > .5f ? "sprint" : run > .5f ? "run" : "walk";
            if (!locomotion.Publish(tick, stance, gaitId, localVelocity, supported, Mathf.Min((float)Cycle, .99999994f)) ||
                !moving || contactQuery == null) return;
            for (long index = first; index <= last; index++)
            {
                bool left = index % 2 == 0;
                FootSide side = left ? FootSide.Left : FootSide.Right;
                Vector3 offset = contactOffset;
                if (left) offset.x = -offset.x;
                if (footContacts) offset += footContacts.SupportOffset(index, run, sprint);
                Vector3 sole = feet + transform.rotation * offset;
                float above = footContacts ? footContacts.ProbeTop : .25f;
                float length = footContacts ? footContacts.ProbeLength : .55f;
                if (!contactQuery.Raycast(new Ray(sole + Vector3.up * above, Vector3.down), length, out var ground) ||
                    ground.normal.y < .55f) continue;
                plantMask |= left ? 1 : 2;
                FootPlanted?.Invoke(new FootContact(side, ground, sole, tick * SimulationClock.StepSeconds, movementBlend, index));
            }
        }

        private bool TakePlant(FootSide side)
        {
            int bit = side == FootSide.Left ? 1 : 2;
            bool pending = (plantMask & bit) != 0;
            plantMask &= ~bit;
            return pending;
        }

        private void ApplyStance(double seconds, ref float idle, ref float walk, ref float run,
            ref float sprint, float groundWeight)
        {
            for (int i = CrouchIdleSlot; i <= MountedIdleSlot; i++) mixer.SetInputWeight(i, 0);
            if (Stance == CharacterStance.Stand) return;
            if (Stance == CharacterStance.Mounted)
            {
                if (motions[MountedIdleSlot].IsValid())
                {
                    SetStanceClip(MountedIdleSlot, seconds % clips.MountedIdle.length, groundWeight);
                    idle = 0;
                }
                else idle = 1;
                walk = run = sprint = 0;
                return;
            }
            walk += run + sprint;
            run = sprint = 0;
            int idleSlot = Stance == CharacterStance.CrouchSneak ? CrouchIdleSlot : CarryIdleSlot;
            AnimationClip travelClip = Stance == CharacterStance.CrouchSneak ? clips.CrouchTravel : clips.CarryTravel;
            AnimationClip idleClip = Stance == CharacterStance.CrouchSneak ? clips.CrouchIdle : clips.CarryIdle;
            if (idleClip)
            {
                SetStanceClip(idleSlot, seconds % idleClip.length, idle * groundWeight);
                idle = 0;
            }
            if (travelClip)
            {
                double time = fixedGait != null ? Cycle * travelClip.length : seconds % travelClip.length;
                SetStanceClip(idleSlot + 1, time, walk * groundWeight);
                walk = 0;
            }
        }

        private void SetStanceClip(int slot, double seconds, float weight)
        {
            motions[slot].SetTime(seconds);
            mixer.SetInputWeight(slot, weight);
        }
    }
}
