using System;
using System.Collections;
using MochiGrove.Gameplay.Runtime.Actor;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.Gameplay.Runtime.Input;
using UnityEngine;
namespace MochiGrove.Training.Runtime
{
    public sealed class TrainingSession
    {
        private TrainingContext context;
        private TrainingWorldBridge bridge;
        private TrainingAreaView area;
        private GameplayActor actor;
        private TrainingDummy dummy;
        private Transform previousViewTarget;
        private int generation, meleeHits, spellHits;
        private float damage;
        private double beganAt;
        private bool ended;
        public TrainingPhase Phase { get; private set; }
        public GameplayActor Actor => actor;
        public TrainingDummy Dummy => dummy;
        public string Error { get; private set; }
        public bool NeedsReturn { get; private set; }
        public int Generation => generation;
        public int MeleeHits => meleeHits;
        public int SpellHits => spellHits;
        public float Damage => damage;
        public event Action<TrainingResult> Ended;

        public IEnumerator Begin(TrainingContext host)
        {
            if (Phase != TrainingPhase.Idle) throw new InvalidOperationException("Use a new session for each Begin.");
            context = host ?? throw new ArgumentNullException(nameof(host));
            beganAt = context.Clock?.Seconds ?? 0;
            int operation = ++generation;
            Phase = TrainingPhase.Loading;
            if (!CreateArea()) { yield return Stop(TrainingEndReason.Failed); yield break; }
            double deadline = Time.realtimeSinceStartupAsDouble + context.Definition.ReadinessTimeout;
            while (operation == generation && !bridge.TryGround(area.transform.position, out _))
            {
                if (operation != generation) yield break;
                if (context.World.LastError != null || Time.realtimeSinceStartupAsDouble > deadline)
                { Error = context.World.LastError ?? "Terrain collider readiness timed out."; yield return Stop(TrainingEndReason.Failed); yield break; }
                yield return null;
            }
            if (operation != generation) yield break;
            if (!CreateActors()) { yield return Stop(TrainingEndReason.Failed); yield break; }
            beganAt = context.Clock.Seconds;
            Phase = TrainingPhase.Active;
        }

        private bool CreateArea()
        {
            try
            {
                context.Definition.Validate(); context.View.Validate();
                if (context.Clock == null || context.Input == null || context.Time == null || context.ContentRoot == null ||
                    context.World == null || context.ActorId == 0 || context.View.Target == null)
                    throw new InvalidOperationException("Host services and a retained camera target are required.");
                previousViewTarget = context.View.Target;
                var site = context.Definition.SiteXZ;
                area = UnityEngine.Object.Instantiate(context.Definition.Area, new Vector3(site.x, 0, site.y), Quaternion.identity, context.ContentRoot);
                area.gameObject.SetActive(false);
                bridge = new TrainingWorldBridge(context.World, area.transform);
                return true;
            }
            catch (Exception exception) { Error = exception.Message; return false; }
        }

        private bool CreateActors()
        {
            try
            {
                if (!bridge.TryGround(area.transform.position, out var ground)) throw new InvalidOperationException("Terrain readiness was lost.");
                area.transform.position = new Vector3(area.transform.position.x, ground.point.y, area.transform.position.z);
                area.gameObject.SetActive(true); UnityEngine.Physics.SyncTransforms();
                Vector3 playerPoint = FloorPoint(area.PlayerSpawn);
                var collider = context.Definition.Player.Motor.Controller;
                CheckCapsule(playerPoint, collider);
                actor = UnityEngine.Object.Instantiate(context.Definition.Player, playerPoint, area.PlayerSpawn.rotation, area.Actors);
                actor.Bind(new ActorServices(context.ActorId, context.Clock, context.Time, context.Input, context.View, bridge, area.Projectiles, area.Staging, context.ProjectileObservers));
                actor.HitAccepted += OnHit;
                dummy = UnityEngine.Object.Instantiate(context.Definition.Dummy, FloorPoint(area.DummySpawn), area.DummySpawn.rotation, area.Actors);
                dummy.Bind(context.Clock); UnityEngine.Physics.SyncTransforms();
                if (!bridge.Focus(actor.transform)) throw new InvalidOperationException("World focus became busy.");
                return true;
            }
            catch (Exception exception) { Error = exception.Message; return false; }
        }

        private static Vector3 FloorPoint(Transform spawn)
        {
            if (!UnityEngine.Physics.Raycast(spawn.position + Vector3.up * 1.5f, Vector3.down, out var hit, 4, ~0, QueryTriggerInteraction.Ignore))
                throw new InvalidOperationException("Spawn has no collider-supported floor.");
            return new Vector3(spawn.position.x, hit.point.y + 0.03f, spawn.position.z);
        }

        private static void CheckCapsule(Vector3 position, CharacterController controller)
        {
            if (controller == null) throw new InvalidOperationException("Player capsule missing.");
            float radius = controller.radius * 0.95f;
            float half = controller.height * 0.5f - controller.radius;
            Vector3 centre = position + controller.center;
            if (UnityEngine.Physics.CheckCapsule(centre - Vector3.up * half, centre + Vector3.up * half, radius, ~0, QueryTriggerInteraction.Ignore))
                throw new InvalidOperationException("Spawn capsule overlaps the house or environment.");
        }

        public void ProcessInput(GameplayInputFrame frame, double realtime)
        { if (Phase == TrainingPhase.Active && actor != null) actor.ProcessInput(frame, realtime); }
        public void Step()
        {
            if (Phase != TrainingPhase.Active || actor == null || !bridge.CanEnter(actor.transform.position)) return;
            actor.Step(); dummy?.Step();
            if (!area.Contains(actor.transform.position)) NeedsReturn = true;
        }
        public void Present() { if ((Phase == TrainingPhase.Active || Phase == TrainingPhase.Paused) && actor != null) actor.Present(); }

        public void SetPaused(bool paused)
        {
            if (Phase != TrainingPhase.Active && Phase != TrainingPhase.Paused) return;
            if (paused) actor.Interaction.Cancel();
            Phase = paused ? TrainingPhase.Paused : TrainingPhase.Active;
        }

        public IEnumerator Reset(bool clearStatistics = true)
        {
            if ((Phase != TrainingPhase.Active && Phase != TrainingPhase.Paused) || actor == null) yield break;
            bool wasPaused = Phase == TrainingPhase.Paused;
            int operation = ++generation;
            Phase = TrainingPhase.Loading; NeedsReturn = false;
            actor.ResetState(); actor.Motor.Controller.enabled = false;
            double deadline = Time.realtimeSinceStartupAsDouble + context.Definition.ReadinessTimeout;
            while (operation == generation && (!bridge.Focus(area.transform) || !bridge.TryGround(area.transform.position, out _)))
            {
                if (operation != generation) yield break;
                if (Time.realtimeSinceStartupAsDouble > deadline)
                { Error = "Reset cannot acquire ready ground/focus."; Phase = TrainingPhase.Failed; yield break; }
                yield return null;
            }
            if (operation != generation) yield break;
            bool success = PlaceAgain();
            if (!success) { Phase = TrainingPhase.Failed; yield break; }
            if (clearStatistics) { meleeHits = 0; spellHits = 0; damage = 0; }
            Phase = wasPaused ? TrainingPhase.Paused : TrainingPhase.Active;
        }

        private bool PlaceAgain()
        {
            try
            {
                actor.transform.SetPositionAndRotation(FloorPoint(area.PlayerSpawn), area.PlayerSpawn.rotation);
                actor.Motor.ResetVelocity(); actor.Motor.Controller.enabled = true;
                dummy.ResetState(); context.View.BindTarget(actor.CameraAnchor, true);
                if (!bridge.Focus(actor.transform)) throw new InvalidOperationException("Focus still busy after reset.");
                UnityEngine.Physics.SyncTransforms(); return true;
            }
            catch (Exception exception) { Error = exception.Message; return false; }
        }

        public IEnumerator Stop(TrainingEndReason reason)
        {
            if (ended || Phase == TrainingPhase.Stopped) yield break;
            ++generation; Phase = TrainingPhase.Stopping;
            DisableActor();
            double deadline = Time.realtimeSinceStartupAsDouble + (context?.Definition != null ? context.Definition.ReadinessTimeout : 30);
            while (bridge != null && !bridge.ReturnFocus())
            {
                if (Time.realtimeSinceStartupAsDouble > deadline)
                { Error = "Host focus cannot be restored. Inactive focus transform retained; retry Stop after host recovery."; Phase = TrainingPhase.Failed; yield break; }
                yield return null;
            }
            ReturnView(); DestroyOwned();
            yield return null; // Unity processes deferred destruction before publishing normal completion.
            Publish(reason);
        }

        public void Abort()
        {
            if (ended) return;
            ++generation; DisableActor();
            if (bridge != null && !bridge.ReturnFocus())
            { Error = "Host violated focus ownership during abort; inactive anchors retained."; Phase = TrainingPhase.Failed; return; }
            ReturnView(); DestroyOwned(); Publish(TrainingEndReason.Cancelled);
        }

        private void DisableActor()
        {
            if (actor != null) { actor.HitAccepted -= OnHit; actor.Dispose(); actor.gameObject.SetActive(false); }
        }
        private void ReturnView()
        {
            if (context?.View != null && previousViewTarget != null) context.View.BindTarget(previousViewTarget, true);
        }
        private void DestroyOwned()
        {
            if (area != null) UnityEngine.Object.Destroy(area.gameObject);
            actor = null; dummy = null; area = null;
        }
        private void Publish(TrainingEndReason reason)
        {
            if (ended) return;
            ended = true; Phase = TrainingPhase.Stopped;
            Ended?.Invoke(new TrainingResult(reason, meleeHits, spellHits, damage, context?.Clock == null ? 0 : context.Clock.Seconds - beganAt));
        }
        private void OnHit(ActionKind kind, HitRequest request, DamageResult result)
        {
            if (Phase != TrainingPhase.Active) return;
            if (kind == ActionKind.Melee) ++meleeHits; else ++spellHits;
            damage += result.AppliedDamage;
        }
    }
}
