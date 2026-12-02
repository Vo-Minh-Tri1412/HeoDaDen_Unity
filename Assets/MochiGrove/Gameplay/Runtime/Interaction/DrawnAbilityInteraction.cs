using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.Gameplay.Runtime.Trajectory;
using MochiGrove.Gameplay.Runtime.View;
using UnityEngine;
namespace MochiGrove.Gameplay.Runtime.Interaction
{
    public sealed class DrawnAbilityInteraction : AbilityInteraction
    {
        [SerializeField] private DrawingProfile profile;
        [SerializeField] private LineRenderer clearLine;
        [SerializeField] private LineRenderer blockedLine;
        private AbilityInteractionContext context;
        private readonly StrokeSampler sampler = new StrokeSampler();
        private readonly TrajectoryProcessor processor = new TrajectoryProcessor();
        private DrawingSettings settings;
        private ProjectileSettings projectile;
        private AbilityHandle handle;
        private CameraFreezeLease cameraLease;
        private InputModeLease inputLease;
        private Vector3 origin;
        private Vector2 cursor;
        private double deadline, currentRealtime, nextPreview;
        private bool capturing, bound;
        private AbilityFailure failure;
        private TrajectoryError trajectoryError;
        public override bool IsCapturing => capturing;
        public override Vector2 Cursor => cursor;
        public override float RemainingSeconds => capturing ? (float)Math.Max(0, deadline - currentRealtime) : 0;
        public override AbilityFailure LastFailure => failure;
        public override TrajectoryError LastTrajectoryError => trajectoryError;
        public IReadOnlyList<Vector2> Stroke => sampler;
        public float RemainingFraction => capturing ? Mathf.Clamp01(RemainingSeconds / settings.Seconds) : 0;
        public bool PreviewHasContact => capturing && blockedLine.enabled;
        public uint FeedbackVersion { get; private set; }

        public override void Bind(AbilityInteractionContext next)
        {
            Cancel(AbilityFailure.Cancelled);
            if (profile == null || clearLine == null || blockedLine == null || !clearLine.useWorldSpace || !blockedLine.useWorldSpace ||
                next.Executor == null || next.Input == null || next.View == null || next.Query == null || next.Muzzle == null)
                throw new InvalidOperationException("Drawing interaction bindings are incomplete.");
            profile.Snapshot(); context = next; bound = true;
            failure = AbilityFailure.None; trajectoryError = TrajectoryError.None; Hide();
        }

        public override void Begin(ProjectileSettings shot, double realtime)
        {
            if (!bound || capturing) return;
            FeedbackVersion++;
            trajectoryError = TrajectoryError.None;
            settings = profile.Snapshot(); projectile = shot;
            failure = context.Executor.TryBegin(new AbilityRequest(shot, settings.SlowFactor), out handle);
            if (failure != AbilityFailure.None) return;
            try
            {
                cameraLease = context.View.Freeze();
                inputLease = context.Input.Acquire(InputMode.Drawing);
                origin = context.Muzzle.position; cursor = Vector2.one * 0.5f;
                sampler.Begin(cursor, cameraLease.Snapshot.Aspect, settings.Geometry);
                currentRealtime = realtime; deadline = realtime + settings.Seconds; nextPreview = realtime;
                capturing = true; trajectoryError = TrajectoryError.StrokeTooShort; Hide();
            }
            catch { context.Executor.Cancel(handle); ReleaseScopes(); throw; }
        }

        public override AbilityFailure CastAimed(ProjectileSettings shot)
        {
            if (!bound || capturing) return AbilityFailure.Busy;
            FeedbackVersion++;
            trajectoryError = TrajectoryError.None;
            Vector3 start = context.Muzzle.position;
            var ray = context.View.Camera.ViewportPointToRay(new Vector3(.5f, .5f));
            float range = shot.Speed * shot.LifetimeTicks * (float)SimulationClock.StepSeconds;
            float sightRange = range + Vector3.Distance(ray.origin, start);
            Vector3 aim = context.Query.Raycast(ray, sightRange, out var hit) ? hit.point : ray.GetPoint(sightRange);
            var travel = Vector3.ClampMagnitude(aim - start, range);
            if (travel.sqrMagnitude < .0001f)
            {
                trajectoryError = TrajectoryError.StrokeTooShort;
                return failure = AbilityFailure.InvalidTrajectory;
            }

            failure = context.Executor.TryBegin(new AbilityRequest(shot, 1), out var aimed);
            if (failure != AbilityFailure.None) return failure;
            bool committed = false;
            try
            {
                // Give a surface hit a small continuation so the flight's sphere sweep owns contact.
                var end = start + Vector3.ClampMagnitude(travel + travel.normalized * shot.Radius, range);
                var path = new TrajectorySnapshot(new[] { start, end }, 2, Vector3.Distance(start, end));
                failure = context.Executor.Commit(aimed, path);
                committed = failure == AbilityFailure.None;
                return failure;
            }
            finally
            {
                if (!committed) context.Executor.Cancel(aimed);
            }
        }

        public override void Pointer(Vector2 delta)
        {
            if (!capturing || delta.sqrMagnitude == 0) return;
            float aspect = cameraLease.Snapshot.Aspect;
            cursor += new Vector2(delta.x / aspect, delta.y) * (settings.Sensitivity / 1080f);
            cursor.x = Mathf.Clamp(cursor.x, settings.Geometry.Margin / aspect, 1 - settings.Geometry.Margin / aspect);
            cursor.y = Mathf.Clamp(cursor.y, settings.Geometry.Margin, 1 - settings.Geometry.Margin);
            sampler.Append(cursor); BuildPreview();
        }

        public override void AdvanceRealtime(double realtime)
        {
            currentRealtime = realtime;
            if (!capturing) return;
            if (!context.Executor.IsCollectingInput) { Cancel(AbilityFailure.Cancelled); return; }
            if (realtime >= deadline) { Cancel(AbilityFailure.TimedOut); return; }
            if (context.View.Camera.pixelWidth != cameraLease.Width || context.View.Camera.pixelHeight != cameraLease.Height)
            { Cancel(AbilityFailure.InvalidRequest); return; }
            if (realtime >= nextPreview) { nextPreview = realtime + 0.05; BuildPreview(); }
        }

        public override void Release()
        {
            if (!capturing) return;
            FeedbackVersion++;
            BuildPreview();
            if (trajectoryError != TrajectoryError.None || Vector3.Distance(origin, context.Muzzle.position) > 0.05f)
                failure = AbilityFailure.InvalidTrajectory;
            else failure = context.Executor.Commit(handle, processor.Freeze());
            if (failure != AbilityFailure.None) context.Executor.Cancel(handle);
            ReleaseScopes();
        }

        public override void Cancel(AbilityFailure reason)
        {
            if (capturing)
            {
                FeedbackVersion++;
                if (bound) context.Executor.Cancel(handle);
            }
            failure = reason; ReleaseScopes();
        }

        private void BuildPreview()
        {
            if (sampler.Count < 2) { trajectoryError = TrajectoryError.StrokeTooShort; Hide(); return; }
            var camera = cameraLease.Snapshot;
            var ray = camera.ViewportRay(cursor);
            Vector3 offset = ray.origin - origin;
            float b = Vector3.Dot(offset, ray.direction);
            float discriminant = b * b - (offset.sqrMagnitude - settings.Geometry.Range * settings.Geometry.Range);
            if (discriminant < 0) { trajectoryError = TrajectoryError.OutsideRange; Hide(); return; }
            float distance = -b + Mathf.Sqrt(discriminant);
            if (distance <= 0) { trajectoryError = TrajectoryError.BehindCamera; Hide(); return; }
            Vector3 endpoint = context.Query.Raycast(ray, distance, out var target) ? target.point : ray.GetPoint(distance);
            trajectoryError = processor.Build(sampler, camera, origin, endpoint, settings.Geometry);
            if (trajectoryError != TrajectoryError.None) { Hide(); return; }
            int blocked = -1; Vector3 contact = default;
            if (!projectile.PassesThrough && context.Query.OverlapsWorld(origin, projectile.Radius + projectile.Skin)) { blocked = 0; contact = origin; }
            for (int i = 1; !projectile.PassesThrough && blocked < 0 && i < processor.Count; ++i)
            {
                Vector3 segment = processor[i] - processor[i - 1];
                if (!context.Query.SphereCast(new Ray(processor[i - 1], segment.normalized), projectile.Radius, segment.magnitude, out var hit)) continue;
                blocked = i; contact = processor[i - 1] + segment.normalized * Mathf.Max(0, hit.distance - projectile.Skin); break;
            }
            clearLine.enabled = true; clearLine.positionCount = blocked < 0 ? processor.Count : blocked + 1;
            for (int i = 0; i < clearLine.positionCount; ++i) clearLine.SetPosition(i, blocked >= 0 && i == blocked ? contact : processor[i]);
            blockedLine.enabled = blocked >= 0; blockedLine.positionCount = blocked < 0 ? 0 : processor.Count - blocked + 1;
            if (blocked >= 0)
            {
                blockedLine.SetPosition(0, contact);
                for (int i = blocked; i < processor.Count; ++i) blockedLine.SetPosition(i - blocked + 1, processor[i]);
            }
        }

        private void ReleaseScopes()
        {
            capturing = false;
            cameraLease?.Dispose(); cameraLease = null;
            inputLease?.Dispose(); inputLease = null;
            Hide();
        }
        private void Hide()
        {
            if (clearLine != null) { clearLine.enabled = false; clearLine.positionCount = 0; }
            if (blockedLine != null) { blockedLine.enabled = false; blockedLine.positionCount = 0; }
        }
        private void OnDisable() => Cancel(AbilityFailure.Cancelled);
    }
}
