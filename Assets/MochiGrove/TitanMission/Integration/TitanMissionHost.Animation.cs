using System;
using System.Collections.Generic;
using MochiGrove.Animation.Integration.Rigs;
using MochiGrove.Animation.Runtime.Contracts;
using MochiGrove.Animation.Runtime.Timeline;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.Gameplay.Runtime.Movement;
using MochiGrove.Gameplay.Runtime.Physics;
using MochiGrove.Gameplay.Runtime.Presentation;
using MochiGrove.Gameplay.Runtime.Timing;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost
    {
        [SerializeField] private CharacterActionProfile animationProfile;
        [SerializeField] private MissionWitnessView animationScout;
        [SerializeField] private GameObject animationScoutModel;
        [SerializeField, Min(1)] private float animationNearDistance = 32;
        private ActionAnimation animationTimeline;
        private readonly List<AnimationFact> animationFacts = new();
        private LocomotionStream playerLocomotion;
        private AnimationRigView scoutRigLease, playerRigLease;
        private CharacterPresentation scoutRig;
        private GameObject scoutModel;
        private SkinnedMeshRenderer[] scoutSkins;
        private Renderer scoutProxy;
        private CharacterActionFeed scoutActions;
        private Vector3 scoutPosition;
        private Vector3 scoutFacing;
        private bool scoutGrounded;
        private float scoutSpeed;
        private long scoutHitTick = -1, scoutHitNumber;
        public event Action<AnimationFact> AnimationProjected;

        private void BindSandboxAnimation()
        {
            if (!animationProfile || useLegacyPlayerAvatar || actor.Presentation.ClipSet != animationProfile.Clips) return;
            var playerRig = new AnimationRigIdentity("tuxedo", "biped", "humanoid");
            var scoutIdentity = new AnimationRigIdentity("route-scout", "biped", "humanoid");
            animationTimeline = animationProfile.CreateTimeline(actor.MeleeId, new[] { playerRig, scoutIdentity },
                warning => Debug.LogWarning(warning, this));
            var player = TravellerSubject;
            animationTimeline.Register(player);
            playerLocomotion = new LocomotionStream(player, ++sessionExecution);
            playerLocomotion.GroundContactCommitted += CommitAuthoredFootfall;
            actor.Presentation.BindLocomotion(playerLocomotion, animationProfile.ContactSpacing);
            actor.Presentation.BindUpperBodyMask(animationProfile.CastMask);
            actor.BindActionView(new CharacterActionFeed(animationTimeline,
                new AnimationRoleRead(player, playerRig.ProfileId), animationProfile.CastActionId));
            playerRigLease = new AnimationRigView(animationTimeline, player, actor.Presentation);
            playerRigLease.SetNear(true, clock.Tick);
            ReadAnimationStance();
            BindScoutAnimation(scoutIdentity);
        }

        private void BindScoutAnimation(AnimationRigIdentity profile)
        {
            if (!animationScout || !animationScoutModel) return;
            scoutModel = Instantiate(animationScoutModel, animationScout.transform, false);
            var animator = scoutModel.GetComponent<Animator>();
            if (!animator || !animator.isHuman || !animator.avatar || !animator.avatar.isValid ||
                !scoutModel.GetComponentInChildren<SkinnedMeshRenderer>())
            {
                Debug.LogWarning("Scout animation requires a staged Humanoid model with skin.", this);
                Destroy(scoutModel);
                scoutModel = null;
                return;
            }
            scoutProxy = animationScout.GetComponent<MeshRenderer>();
            scoutSkins = scoutModel.GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach (var skin in scoutSkins)
            {
                skin.forceRenderingOff = true;
                if (scoutProxy && scoutProxy.sharedMaterial) skin.sharedMaterial = scoutProxy.sharedMaterial;
            }
            foreach (var extra in scoutModel.GetComponentsInChildren<MeshRenderer>(true)) extra.enabled = false;
            var subject = WitnessSubject(animationScout);
            animationTimeline.Register(subject);
            scoutModel.transform.localScale = new Vector3(1 / animationScout.transform.localScale.x,
                1 / animationScout.transform.localScale.y, 1 / animationScout.transform.localScale.z);
            scoutModel.transform.position = animationScout.transform.position - Vector3.up * .86f;
            scoutRig = scoutModel.AddComponent<CharacterPresentation>();
            scoutRig.ConfigureRig(animator, animationProfile.Clips, animationScout.Eyes,
                new ActorPhysicsQuery(animationScout.transform, animationScout.OcclusionMask), useRestPoseSoles: true);
            scoutRig.BindUpperBodyMask(animationProfile.CastMask);
            scoutRig.BindLocomotion(new LocomotionStream(subject, long.MaxValue), animationProfile.ContactSpacing);
            scoutActions = new CharacterActionFeed(animationTimeline, new AnimationRoleRead(subject, profile.ProfileId),
                animationProfile.CastActionId);
            scoutRig.BindActionView(scoutActions);
            scoutRigLease = new AnimationRigView(animationTimeline, subject, scoutRig);
            scoutRig.SetDetail(false);
            scoutPosition = animationScout.transform.position;
            scoutFacing = animationScout.transform.forward;
        }

        private void ReadAnimationStance()
        {
            if (playerLocomotion == null) return;
            actor.Presentation.Stance = Mounted ? CharacterStance.Mounted :
                CarriesAgent ? CharacterStance.Carry : sneaking ? CharacterStance.CrouchSneak : CharacterStance.Stand;
        }

        private void PresentPlayerAnimationTargets()
        {
            if (playerLocomotion == null) return;
            Vector3? aim = view.IsAiming ? actor.CameraAnchor.position + view.Forward * 8 : null;
            actor.Presentation.ReadTargets(aim, null, null);
        }

        private void CommitAnimationContact(FootContact contact, string surface)
        {
            playerLocomotion?.CommitContact(clock.Tick, Session.TraceRegion,
                contact.Side == FootSide.Left ? "left-foot" : "right-foot", surface, contact.Position);
        }

        private void StartScoutPunch(MissionWitnessView witness, long execution)
        {
            if (scoutActions == null || witness != animationScout) return;
            scoutHitTick = clock.Tick;
            scoutHitNumber = execution;
            scoutFacing = Vector3.ProjectOnPlane(witness.transform.forward, Vector3.up);
            scoutActions.ReadMelee(actor.MeleeId, scoutHitNumber, actor.MeleeTiming, 0, clock.Tick);
        }

        private void StepScoutAnimation()
        {
            if (!scoutRig) return;
            var origin = animationScout.transform.position;
            var delta = Vector3.ProjectOnPlane(origin - scoutPosition, Vector3.up);
            scoutPosition = origin;
            scoutSpeed = delta.magnitude < .5f ? delta.magnitude / (float)SimulationClock.StepSeconds : 0;
            var timing = actor.MeleeTiming;
            int elapsed = scoutHitTick < 0 ? timing.Duration : (int)(clock.Tick - scoutHitTick);
            bool attacking = elapsed < timing.Duration;
            if (attacking)
                scoutActions.ReadMelee(actor.MeleeId, scoutHitNumber, timing, elapsed, clock.Tick);
            else
            {
                scoutActions.End(clock.Tick);
                scoutHitTick = -1;
                if (scoutSpeed > .1f) scoutFacing = delta;
            }

            scoutGrounded = animationScout.CanObserve(Session);
            var model = scoutModel.transform;
            var feet = origin - Vector3.up * .86f;
            if (scoutGrounded && ((MissionField)field).TrySurface(origin, out var support)) feet.y = support.point.y;
            else scoutGrounded = false;
            if (scoutGrounded && scoutFacing.sqrMagnitude > .001f) model.rotation = Quaternion.LookRotation(scoutFacing);
            model.position = feet;
            scoutRig.StepLocomotion(feet, model.InverseTransformDirection(delta.normalized * scoutSpeed),
                scoutGrounded, !attacking, clock.Tick, Mathf.Clamp01(scoutSpeed / actor.BaseWalkSpeed * .5f));
        }

        private void PresentScoutAnimation()
        {
            if (!scoutRig) return;
            bool visible = scoutGrounded && animationScout.Presence &&
                (actor.transform.position - scoutPosition).sqrMagnitude <= animationNearDistance * animationNearDistance;
            foreach (var skin in scoutSkins) skin.forceRenderingOff = !visible;
            if (scoutProxy) scoutProxy.enabled = animationScout.Presence && !visible;
            scoutRigLease.SetNear(visible, clock.Tick);
            if (!visible) return;
            var timing = actor.MeleeTiming;
            bool striking = scoutHitTick >= 0;
            float elapsed = striking ? clock.Tick - scoutHitTick + timing.ActiveStart : 0;
            float exit = timing.ExitBlend > 0 ? Mathf.Clamp01((elapsed - timing.MotionEnd) / timing.ExitBlend) : 0;
            scoutRigLease.Present(new CharacterPose(Mathf.Clamp01(scoutSpeed / actor.BaseWalkSpeed * .5f), true,
                striking ? ActionKind.Melee : ActionKind.None, elapsed / timing.MotionEnd, exit, scoutSpeed), clock.Seconds);
        }

        private void AdvanceAnimation()
        {
            if (animationTimeline == null) return;
            animationFacts.Clear();
            animationTimeline.Advance(clock.Tick, actor.IsActive && !recovering, animationFacts);
            foreach (var fact in animationFacts) AnimationProjected?.Invoke(fact);
        }

        private void UnbindSandboxAnimation()
        {
            if (animationTimeline == null) return;
            scoutRigLease?.Detach(clock.Tick);
            playerRigLease?.Detach(clock.Tick);
            if (scoutProxy && animationScout) scoutProxy.enabled = animationScout.Presence;
            if (scoutModel) Destroy(scoutModel);
            scoutModel = null;
            scoutRig = null;
            scoutActions = null;
            if (playerLocomotion != null) playerLocomotion.GroundContactCommitted -= CommitAuthoredFootfall;
            playerLocomotion = null;
            animationTimeline = null;
        }
    }
}
