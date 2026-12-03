using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.Gameplay.Runtime.View;
using MochiGrove.NpcReaction.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed class TitanScoutOrb : MonoBehaviour
    {
        [SerializeField] private Transform orbView;
        [SerializeField] private ReactionTarget[] watchTargets;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip enterCue, exitCue;
        [SerializeField, Min(1)] private float range = 48, seconds = 15, speed = 12;
        private CameraFreezeLease cameraLease;
        private TitanMissionHost host;
        private Vector3 position, restorePosition;
        private Quaternion restoreRotation;
        private Vector2 move;
        private float yaw, pitch, vertical;
        private double deadline;
        private bool discardDelta;
        internal bool Active => cameraLease != null;
        internal Vector3 Position => position;
        internal float SightRange => range;
        internal ReactionTarget[] WatchTargets => watchTargets;
        internal double RemainingSeconds => Active ? System.Math.Max(0, deadline - host.Session.Data.clock) : 0;
        internal const string SkillId = "tuxedo-scout-orb-v1";

        internal AbilityFailure TryBegin(TitanMissionHost owner, FoundationSpell spell)
        {
            if (Active || owner.Mounted || !owner.Field.HasFootSupport(owner.Actor.transform.position) || owner.View.IsFrozen ||
                owner.Actor.Interaction.IsCapturing || owner.Session.Data.restUntil > owner.Session.Data.clock)
                return AbilityFailure.Busy;
            if (!orbView || !spell || !spell.IsUtility || spell.Id != SkillId) return AbilityFailure.InvalidRequest;
            var camera = owner.View.Camera.transform;
            var spawn = owner.Actor.transform.position + Vector3.up * 1.75f;
            if (Physics.CheckSphere(spawn, .23f, owner.SandboxBlockers, QueryTriggerInteraction.Ignore))
                return AbilityFailure.SpawnBlocked;
            int cooldown = Mathf.CeilToInt(spell.UtilityCooldownSeconds * SimulationClock.TicksPerSecond);
            AbilityFailure ReserveCamera(out CameraFreezeLease cameraControl)
            {
                cameraControl = owner.View.Freeze();
                return AbilityFailure.None;
            }
            var payment = owner.Actor.TryExecuteUtility(spell.Id, spell.UtilityMana, cooldown, ReserveCamera, out CameraFreezeLease lease);
            if (payment != AbilityFailure.None) return payment;
            owner.Actor.SuppressInput();
            host = owner;
            restorePosition = camera.position;
            restoreRotation = camera.rotation;
            cameraLease = lease;
            position = spawn;
            yaw = camera.eulerAngles.y;
            pitch = 0;
            move = default;
            vertical = 0;
            discardDelta = true;
            deadline = host.Session.Data.clock + seconds;
            orbView.gameObject.SetActive(true);
            ApplyPose();
            Cue(enterCue);
            return AbilityFailure.None;
        }

        internal void Input(GameplayInputFrame frame, Vector2 delta, float heightInput)
        {
            move = frame.Move;
            vertical = heightInput;
            if (discardDelta) { discardDelta = false; return; }
            yaw = Mathf.Repeat(yaw + .12f * delta.x, 360);
            pitch = Mathf.Clamp(pitch - .12f * delta.y, -80, 80);
        }

        internal void Tick(float dt)
        {
            if (!Active) return;
            double now = host.Session.Data.clock;
            if (now >= deadline)
            {
                host.SandboxNotice("Scout Orb duration expired. Returning to Tuxedo.");
                End();
                return;
            }
            var horizontal = Quaternion.Euler(0, yaw, 0);
            var offset = Vector3.ClampMagnitude(horizontal * new Vector3(move.x, vertical, move.y), 1) * (speed * dt);
            Vector3 desired = position + offset;
            var player = host.Actor.transform.position;
            if (offset.sqrMagnitude > 0 && Vector3.Distance(player + Vector3.up * 1.75f, desired) <= range &&
                host.Field.Contains(desired) && host.Field.World.IsReadyAt(desired) &&
                !Physics.SphereCast(position, .22f, offset.normalized, out _, offset.magnitude,
                    host.SandboxBlockers, QueryTriggerInteraction.Ignore))
                position = desired;
            ApplyPose();

        }

        private void ApplyPose()
        {
            var rotation = Quaternion.Euler(pitch, yaw, 0);
            orbView.SetPositionAndRotation(position, rotation);
            host.View.Camera.transform.SetPositionAndRotation(position, rotation);
        }

        internal void End()
        {
            if (!Active) return;
            host.View.Camera.transform.SetPositionAndRotation(restorePosition, restoreRotation);
            cameraLease.Dispose();
            cameraLease = null;
            orbView.gameObject.SetActive(false);
            Cue(exitCue);
            host = null;
        }

        private void Cue(AudioClip clip)
        {
            if (host && !host.HasSystemicAudio && audioSource && clip) audioSource.PlayOneShot(clip, .45f);
        }

        private void OnDisable() => End();
    }
}
