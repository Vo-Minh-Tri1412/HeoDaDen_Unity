using System;
using System.Collections.Generic;
using System.IO;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Information.Burst;
using MochiGrove.Environment.Integration;
using MochiGrove.Environment.Integration.Burst;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Feedback;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Input.Burst;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using MochiGrove.Gameplay.Runtime.WorldObjects.Burst;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.PlayerFoundation.Runtime.Burst;
using Unity.Profiling;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost
    {
        internal static readonly ProfilerMarker BurstMarker = new("MochiGrove.Sandbox.Burst");
        [SerializeField] private AgentTraceDefinition burstTraceDefinition;
        private readonly Dictionary<string, BurstOutcomeProfile> burstProfiles = new(StringComparer.Ordinal);
        private readonly Dictionary<string, MagicElement> burstElements = new(StringComparer.Ordinal);
        private readonly List<BurstInputIntent> burstInputIntents = new();
        private readonly List<BurstFlareState> burstFlares = new();
        private readonly Dictionary<string, Light> flareLights = new(StringComparer.Ordinal);
        private readonly List<string> retiredFlareLights = new();
        private readonly Collider[] burstColliders = new Collider[128];
        private readonly BurstWaterPreparation burstWater = new();
        private WaterFlowProfile burstWaterProfile;
        private MatterVolume riverBurstWater, bankBurstWater;
        private BurstInputArbiter burstInput;
        private CastMethod burstMethod;
        private BurstCasting burstCasting;
        private BurstEffects burstEffects;
        private BurstFlareTrace burstFlareTrace;
        private Renderer[] cloakRenderers;
        private Material flareSurface;
        private string queuedBurst;
        internal Vector2 BurstWaterAtBanks => riverBurstWater && bankBurstWater
            ? new Vector2(riverBurstWater.Amount, bankBurstWater.Amount) : Vector2.zero;
        internal int ActiveBurstFlares => burstFlares.Count;

        private void BindSandboxBurst()
        {
            burstMethod = FirstMethod(CastDelivery.Burst);
            if (!burstMethod) return;
            Session.TraceField.RegisterDefinition(burstTraceDefinition);
            burstFlareTrace = new BurstFlareTrace(Session.TraceField, burstTraceDefinition);
            for (int slot = 1; slot <= elements.Count; slot++)
            {
                var element = elements.Get(slot);
                burstElements.Add(element.Id, element);
                foreach (var influence in element.Influences)
                    if (influence is WaterFlowProfile water) burstWaterProfile = water;
                if (SpellComposer.ResolveBurst(element, burstMethod, HasProgressFlag, out var profile) == AbilityFailure.None)
                    burstProfiles[profile.Id] = profile;
            }
            var world = new BurstWorldPreparation(FindBurstProfile, FindBurstElement, PrepareBurstInfluence, PrepareBurstRing);
            var flare = new BurstFlarePreparation(ValidateFlareCorridor, _ =>
                (AbilityFailure.None, new BurstEffectLease(() => { })));
            burstEffects = new BurstEffects(Session.TraceRegion, FindBurstProfile, world, flare.Prepare);
            burstCasting = new BurstCasting(TravellerSubject, actor.Budget, sessionActions, FindBurstElement,
                id => id == burstMethod.Id ? burstMethod : null, CanReleaseBurst, HasProgressFlag, burstEffects);
            burstCasting.Released += OnBurstReleased;
            burstEffects.Changed += OnCloakChanged;
            burstInput = new BurstInputArbiter(burstMethod.BurstSettings.ChordMilliseconds);
            cloakRenderers = actor.ModelRoot.GetComponentsInChildren<Renderer>(true);
            RestoreBurstEffects();
        }

        private void RestoreBurstEffects()
        {
            long tick = clock.Tick;
            long remaining = (agentCheckpoint?.cloakUntil ?? 0) - AgentTick;
            var cloaks = remaining > 0 ? new[] { new BurstCloakState(TravellerSubject, tick, tick + remaining) } :
                Array.Empty<BurstCloakState>();
            var lights = new List<BurstFlareState>();
            if (agentCheckpoint?.flares != null)
                foreach (var saved in agentCheckpoint.flares)
                {
                    if (saved.expires <= AgentTick) continue;
                    if (FindBurstProfile(saved.profile) is not BurstFlareProfile profile)
                        throw new InvalidDataException("Unknown saved Burst flare profile.");
                    var plan = new BurstPlan(new ActionExecutionId(TravellerSubject, saved.execution), saved.element,
                        burstMethod.Id, saved.profile, Session.TraceRegion, saved.origin, tick, tick + saved.expires - AgentTick,
                        0, profile.FixedMana.GetValueOrDefault());
                    lights.Add(new BurstFlareState(plan, saved.traceId, profile.TraceKindId, profile.Height, profile.Speed,
                        profile.Range, profile.Intensity, AgentTick - saved.launched));
                }
            if (!burstEffects.TryRestore(tick, new BurstEffectSnapshot(cloaks, lights.ToArray())))
                throw new InvalidDataException("Invalid Burst effects checkpoint.");
            if (remaining > 0) OnCloakChanged(TravellerSubject, tick);
            ProjectBurstFlares(tick);
        }

        private SandboxFlareSave[] CaptureBurstFlares()
        {
            if (burstEffects == null) return null;
            var active = new List<BurstFlareState>();
            burstEffects.CollectFlares(clock.Tick, active);
            var saved = new SandboxFlareSave[active.Count];
            long offset = AgentTick - clock.Tick;
            for (int i = 0; i < active.Count; i++)
            {
                var flare = active[i];
                saved[i] = new SandboxFlareSave
                {
                    traceId = flare.TraceId, element = flare.Plan.ElementId, profile = flare.Plan.ProfileId,
                    execution = flare.Plan.Execution.Number, launched = offset + flare.Plan.Tick - flare.ElapsedBeforeRestore,
                    expires = offset + flare.Plan.EndTick, origin = flare.Plan.Origin
                };
            }
            return saved;
        }

        private MagicElement FindBurstElement(string id) => burstElements.TryGetValue(id, out var element) ? element : null;
        private BurstOutcomeProfile FindBurstProfile(string id) => burstProfiles.TryGetValue(id, out var profile) ? profile : null;

        private bool CanReleaseBurst(string elementId, string methodId)
        {
            var element = FindBurstElement(elementId);
            return !recovering && Session.IsField && !sneaking && !sandbox.Orb.Active && !PairingMount &&
                !CarriesAgent && heldPhysicalExecution == 0 &&
                panel == PlayerPanel.None && !TradeOpen && !ShellPaused && !actor.Interaction.IsCapturing &&
                Session.Data.restUntil <= Session.Data.clock && element && element.Drawing && inventory.Unlocked(element.Drawing.Id);
        }

        private bool ReadBurstInput(ref GameplayInputFrame frame, bool enabled)
        {
            bool interact = commands.Pressed(MissionAction.Interact);
            if (burstInput == null) return interact;
            if (!enabled) queuedBurst = null;
            burstInputIntents.Clear();
            burstInput.Step(new BurstInputFrame((long)(Time.unscaledTimeAsDouble * 1000000), 0,
                CurrentElement ? CurrentElement.Id : null, enabled, frame.Sprint, controls.DrawHeld,
                commands.Held(MissionAction.Interact), frame.DrawPressed, controls.DrawReleased, interact), burstInputIntents);
            if (!enabled) return interact;
            bool draw = false, release = false;
            interact = false;
            foreach (var intent in burstInputIntents)
                switch (intent.Command)
                {
                    case BurstInputCommand.DrawPressed: draw = true; break;
                    case BurstInputCommand.DrawReleased: release = true; break;
                    case BurstInputCommand.Interact: interact = true; break;
                    case BurstInputCommand.Burst: queuedBurst = intent.ElementId; break;
                }
            bool startDraw = draw && (!release || controls.DrawHeld);
            frame = new GameplayInputFrame(frame.Move, frame.Pointer, frame.Attack, frame.Aim, startDraw,
                release, frame.Jump, frame.Sprint, frame.Pause, frame.Dodge);
            return interact;
        }

        private void StepSandboxBurst()
        {
            if (burstCasting == null) return;
            using var sample = BurstMarker.Auto();
            long tick = clock.Tick;
            EnsureBurstWater();
            if (queuedBurst != null)
            {
                var status = RequestBurst(queuedBurst);
                queuedBurst = null;
                if (status != AbilityFailure.None) OnAimedCastRejected(status);
            }
            var failure = burstCasting.Step(tick, Session.TraceRegion, actor.transform.position + Vector3.up * 1.1f);
            if (failure is not (AbilityFailure.None or AbilityFailure.Cancelled)) OnAimedCastRejected(failure);
            if (recovering || actor.CurrentAction == ActionKind.Melee) burstEffects.BreakCloak(TravellerSubject, tick);
            burstEffects.Advance(tick);
            ProjectBurstFlares(tick);
            StepBurstRings(tick);
        }

        internal AbilityFailure RequestBurst(string elementId) => burstCasting?.TryStart(
            new ActionExecutionId(TravellerSubject, ++sessionExecution), elementId, burstMethod.Id, clock.Tick, 0)
            ?? AbilityFailure.InvalidRequest;

        private void OnBurstReleased(BurstRelease release)
        {
            var plan = release.Plan;
            if (FindBurstProfile(plan.ProfileId) is not BurstCloakProfile)
            {
                burstEffects.BreakCloak(TravellerSubject, clock.Tick);
                RecordAgentCast(plan.ElementId, CastDelivery.Burst);
                if (FindBurstProfile(plan.ProfileId) is BurstRadialProfile)
                    EmitTraces(FindBurstElement(plan.ElementId), plan.Origin, (float)((plan.EndTick - plan.Tick) * SimulationClock.StepSeconds));
            }
            Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.CastCommitted, plan.Origin, Vector3.up,
                elementId: plan.ElementId, heavy: true));
            if (featureLab)
            {
                labManaSpent = plan.CostMana;
                labBurst = plan;
                labBurstReleaseTick = clock.Tick;
            }
        }

        internal bool BurstConcealsTraveller => burstEffects?.ConcealsBody(TravellerSubject, clock.Tick) == true;

        private long CloakUntil()
        {
            if (!BurstConcealsTraveller) return 0;
            foreach (var cloak in burstEffects.Capture().Cloaks)
                if (cloak.Subject.Equals(TravellerSubject)) return AgentTick + (cloak.EndTick - clock.Tick);
            return 0;
        }

        private void OnCloakChanged(SubjectRef subject, long tick)
        {
            if (!subject.Equals(TravellerSubject)) return;
            missionPerception.OnSightMaskChanged(subject, AgentTick);
            bool hidden = burstEffects.ConcealsBody(subject, tick);
            foreach (var renderer in cloakRenderers)
                if (renderer) renderer.forceRenderingOff = hidden;
        }

        private AbilityFailure ValidateFlareCorridor(string region, Vector3 from, Vector3 to) =>
            region == Session.TraceRegion && ((MissionField)field).IsUnoccluded(from, to, blockers)
                ? AbilityFailure.None : AbilityFailure.InvalidTrajectory;

        private void ProjectBurstFlares(long tick)
        {
            burstFlares.Clear();
            burstEffects.CollectFlares(tick, burstFlares);
            retiredFlareLights.Clear();
            foreach (var pair in flareLights)
                if (!burstFlares.Exists(flare => flare.TraceId == pair.Key)) retiredFlareLights.Add(pair.Key);
            foreach (var id in retiredFlareLights)
            {
                Destroy(flareLights[id].gameObject);
                flareLights.Remove(id);
            }
            long offset = AgentTick - tick;
            foreach (var flare in burstFlares)
            {
                var point = flare.PositionAt(tick);
                burstFlareTrace.TryProject(flare.TraceId, AgentPoint(point), offset + flare.Plan.Tick - flare.ElapsedBeforeRestore, AgentTick,
                    offset + flare.Plan.EndTick, flare.Range, flare.Intensity, 0);
                if (!flareLights.TryGetValue(flare.TraceId, out var light))
                {
                    // TODO(author): replace the provisional signal light with authored flare VFX.
                    var marker = new GameObject("Burst flare");
                    marker.transform.SetParent(transform, false);
                    light = marker.AddComponent<Light>();
                    light.color = new Color(1, .85f, .45f);
                    light.range = 15;
                    light.intensity = 5;
                    var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    glow.GetComponent<Collider>().enabled = false;
                    glow.transform.SetParent(marker.transform, false);
                    glow.transform.localScale = Vector3.one * .32f;
                    flareSurface ??= new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = light.color };
                    glow.GetComponent<Renderer>().sharedMaterial = flareSurface;
                    flareLights.Add(flare.TraceId, light);
                }
                light.transform.position = point;
            }
        }

        private (AbilityFailure, IBurstReservation) PrepareBurstInfluence(BurstPlan plan, BurstRadialProfile profile,
            WorldInfluenceProfile influence)
        {
            if (((MissionField)field).StreamAt(plan.Origin, true) != FieldReadiness.Ready)
                return (AbilityFailure.InvalidTrajectory, null);
            if (influence is WaterFlowProfile water) return PrepareWaterBurst(plan, profile, water);
            if (influence is WindImpulseProfile wind) return PrepareWindBurst(plan, profile, wind);
            var effect = PlacedInfluence.Open(new[] { influence }, sandbox.InfluenceWorld, blockers, actor.ActorId,
                ++castSequence, plan.Origin, actor.transform.forward, plan.RadiusMeters,
                (plan.EndTick - plan.Tick) * SimulationClock.StepSeconds);
            bool owned = false;
            return (AbilityFailure.None, new BurstEffectLease(() => { placed.Add(effect); owned = true; },
                () => { if (!owned) effect.Dispose(); }));
        }

        private AbilityFailure ReadBurstTargets<T>(in BurstPlan plan, BurstRadialProfile profile, LayerMask layers,
            Dictionary<string, T> targets, List<BurstHit> hits) where T : class
        {
            int count = Physics.OverlapSphereNonAlloc(plan.Origin, plan.RadiusMeters, burstColliders, layers,
                QueryTriggerInteraction.Collide);
            var contacts = new List<BurstContact>(count);
            for (int i = 0; i < count; i++)
            {
                var collider = burstColliders[i];
                if (!collider || collider.transform.IsChildOf(actor.transform) ||
                    collider.GetComponentInParent<T>() is not Component target || !target) continue;
                string id = target.GetEntityId().ToString();
                targets[id] = (T)(object)target;
                var point = collider.ClosestPoint(plan.Origin);
                bool exposed = !Physics.Linecast(plan.Origin, point, out var wall, blockers, QueryTriggerInteraction.Ignore) ||
                    wall.collider.transform.IsChildOf(target.transform);
                contacts.Add(new BurstContact(id, null, point, collider.bounds.center - plan.Origin, true, exposed));
            }
            return BurstRadial.Collect(plan.Execution.Driver, plan.Origin, plan.RadiusMeters, profile.FalloffExponent,
                contacts, true, count == burstColliders.Length, hits);
        }

        private (AbilityFailure, IBurstReservation) PrepareWaterBurst(BurstPlan plan, BurstRadialProfile profile, WaterFlowProfile water)
        {
            var volumes = new Dictionary<string, MatterVolume>(StringComparer.Ordinal);
            var hits = new List<BurstHit>();
            var status = ReadBurstTargets(plan, profile, ~0, volumes, hits);
            if (status != AbilityFailure.None) return (status, null);
            status = burstWater.TryPrepare(hits, water.WaterMaterial, water.VolumePerCast, id => volumes[id], out var batch);
            if (status != AbilityFailure.None) return (status, null);
            return (AbilityFailure.None, new BurstEffectLease(() =>
            {
                var waterFact = batch.Commit(plan.Execution);
                if (waterFact.Credits.Count == 0) Say(MochiGrove.Gameplay.Runtime.Localization.GameStrings.Get("notice.burst_water_empty"));
            }, batch.Dispose, () => batch.CanCommit ? AbilityFailure.None : AbilityFailure.InvalidTrajectory));
        }

        private void EnsureBurstWater()
        {
            if (riverBurstWater || !burstWaterProfile) return;
            if (featureLab && featureLab.Index == 5)
            {
                // A full source and empty receiver exercise the game's existing water-transfer reservation.
                riverBurstWater = CreateBurstBasin("Water source", FieldStart + new Vector3(-1.25f, 0, 2), 4);
                bankBurstWater = CreateBurstBasin("Water receiver", FieldStart + new Vector3(1.25f, 0, 2.4f), 0);
                return;
            }
            if (!field.HasChannel) return;
            Vector3 bank = field.RiverBank(1);
            Vector3 upstream = Vector3.ProjectOnPlane(field.RiverBank(-1) - bank, Vector3.up).normalized;
            Vector3 source = bank + upstream * 1.3f;
            Vector3 receiver = bank - upstream * 1.25f;
            if (!field.TrySurface(source, out var sourceGround) || !field.TrySurface(receiver, out var bankGround)) return;
            // TODO(author): finite demonstration basins beside the crossing and placeholder water surface sizing.
            bool restored = agentCheckpoint?.hasBurstWater == true;
            riverBurstWater = CreateBurstBasin("River water reservoir", sourceGround.point, restored ? agentCheckpoint.riverWater : 4);
            bankBurstWater = CreateBurstBasin("Bank water basin", bankGround.point, restored ? agentCheckpoint.bankWater : 0);
        }

        private MatterVolume CreateBurstBasin(string label, Vector3 position, float amount)
        {
            var root = new GameObject(label);
            root.layer = 2;
            root.transform.SetParent(transform, false);
            root.transform.position = position + Vector3.up * .045f;
            var shape = root.AddComponent<BoxCollider>();
            shape.size = new Vector3(1.25f, .5f, 1.25f);
            shape.center = Vector3.up * .25f;
            shape.isTrigger = true;
            var surface = GameObject.CreatePrimitive(PrimitiveType.Cube);
            surface.layer = 2;
            surface.GetComponent<Collider>().enabled = false;
            surface.transform.SetParent(root.transform, false);
            surface.transform.localPosition = Vector3.up * .08f;
            surface.transform.localScale = new Vector3(1.25f, .16f, 1.25f);
            surface.GetComponent<Renderer>().sharedMaterial = burstWaterProfile.WaterVisualMaterial;
            var volume = root.AddComponent<MatterVolume>();
            volume.ConfigureRuntime(burstWaterProfile.WaterMaterial, surface.transform, false, null, 4, amount);
            Physics.SyncTransforms();
            return volume;
        }

        private (AbilityFailure, IBurstReservation) PrepareWindBurst(BurstPlan plan, BurstRadialProfile profile, WindImpulseProfile wind)
        {
            var targets = new Dictionary<string, IElementalReactive>(StringComparer.Ordinal);
            var hits = new List<BurstHit>();
            var status = ReadBurstTargets(plan, profile, wind.TargetLayers, targets, hits);
            if (status != AbilityFailure.None) return (status, null);
            return (AbilityFailure.None, new BurstEffectLease(() =>
            {
                foreach (var hit in hits) targets[hit.TargetId].ApplyWindPush(hit.Direction * (hit.Weight * wind.Impulse));
            }));
        }
    }
}
