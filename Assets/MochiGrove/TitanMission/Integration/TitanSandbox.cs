using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Environment.Integration;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Interaction;
using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.Gameplay.Runtime.Status;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.TitanMission.Runtime;
using MochiGrove.World.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed class TitanSandbox : MonoBehaviour
    {
        private static readonly AgentId CampfireSource = new("campfire");
        private FireVfxPresenter fireVfx;
        [SerializeField] private EnvironmentWorldHost environment;
        [SerializeField] private Transform placedMatter;
        [SerializeField] private ReactiveWorldObjects reactiveWorld;
        [SerializeField] private ThermalSourceProfile heat;
        [SerializeField] private FoundationItem lureEgg;
        [SerializeField] private Transform fireView;
        [Tooltip("Calibrated small thermal volume shared by the warmth sensor and the bait egg.")]
        [SerializeField] private EnvironmentBody warmthPrefab;
        [SerializeField] private SandboxPropPlacement[] movableProps = Array.Empty<SandboxPropPlacement>();
        [SerializeField] private ThermalSupportTile iceTilePrefab;
        [SerializeField] private Vector2Int iceSubdivisions = new Vector2Int(3, 13);
        [SerializeField, Range(0, 1)] private float titanIceSupport = .98f;
        [SerializeField] private WorldConditions weather = new();
        [SerializeField] private WindTuning windTuning;
        [SerializeField] private LightingProfile lightingProfile;
        [SerializeField] private PatchMeadowGrassRenderer meadowGrass;
        [SerializeField] private InfinigenGroundScatterRenderer groundScatter;
        [SerializeField] private Material ambientPollenMaterial;
        [SerializeField] private SandboxThermalRecipe[] recipes = Array.Empty<SandboxThermalRecipe>();
        [SerializeField] private RiverSupplyDefinition riverSupply;
        [SerializeField] private string demonstrationCargo;
        [SerializeField] private Transform deliveryMarkerPrefab;
        [SerializeField] private Vector3 deliveryOffset;
        [SerializeField] private TitanScoutOrb orb;
        [SerializeField] private AudioSource worldAudio;
        [SerializeField] private AudioClip eggCue;
        [SerializeField, Min(1)] private float placementRange = 8;
        [SerializeField, Min(1)] private float heatMana = 9;
        [SerializeField] private string igniteAbilityId = "sandbox.ignite";
        [SerializeField] private FoundationSpell campfireSpell, riverChillSpell;
        private readonly Dictionary<string, Func<FoundationSpell, AbilityFailure>> utilityCasts = new();
        [SerializeField, Min(1)] private float fireSeconds = 36;
        [SerializeField] private float warmAtCelsius = 27;
        [SerializeField] private float chillAtCelsius = 8;
        [SerializeField, Range(.1f, 1)] private float chilledSpeed = .8f;
        private IThermalInfluence fire;
        private EnvironmentBody warmthBody, eggBody;
        private WorldObjectRegistry worldObjects;
        private SandboxWorldProps props;
        private SandboxThermalProduction production;
        private RiverSupplyJob riverJob;
        private IThermalInfluence riverStroke;
        private Vector3 strokeStart, strokeEnd;
        private float strokeDistance;
        private long strokeId;
        private static readonly Guid RiverStrokeSource = new("7591b485-0f72-43e8-a8ef-530ffa0544c3");
        private ObjectDeliveryGoal delivery;
        private Transform deliveryMarker;
        private GameObject ambientPollenNode;
        private readonly MovementEffects movementEffects = new();
        private bool originalFog, ownsFog;
        private float originalFogDensity;
        // One authored story egg per sandbox session, including transfers to the player, nest or Titan.
        private static readonly Guid BaitId = new Guid("1b894057-ab98-4098-a2c4-1e3b1b9e53c3");
        private TitanMissionHost host;
        private FoundationProgress bag;
        private NearbyInteractions pickups;
        private bool interactionsDirty;
        private readonly Guid runtimeScope = new Guid("22a491fa-283e-4fc5-a141-fdd814302cbd");
        private readonly FoundationStack[] empty = Array.Empty<FoundationStack>();
        private double nextSignal, pendingHeatSeconds;
        internal SandboxWind Wind { get; private set; }

        public Vector3 SampleWind(Vector3 point) => Wind?.Sample(point) ?? Vector3.zero;
        internal TitanScoutOrb Orb => orb;
        /// <summary>World component that owns influence state (passed to placed/channelled casts).</summary>
        internal Component InfluenceWorld => environment;
        internal int Eggs => bag?.Count(lureEgg.Id) ?? 0;
        internal const string EggItemId = "sandbox.lure-egg";
        internal void RememberEgg(Vector3 position, string detail) =>
            State.Remember("the-blue-egg", SandboxObservationKind.Egg, position, 0, false, detail, Mission.Data.clock);
        internal int RawCount => production?.IngredientCount(0) ?? 0;
        internal bool IsWarm => WarmthStrength > 0;
        internal float WarmthStrength { get; private set; }
        internal float LabCampfireRadius => heat.Snapshot().Radius;
        internal bool IsChilled { get; private set; }
        internal bool IsFoggy => weather.Fog > .1f;
        internal float WorldHour => weather.Hour;
        internal string DeliveryPrompt => !deliveryMarkerPrefab ? null :
            State.cargoDelivered ? "Supply crate delivered" : "Bring the marked crate to the receiving platform";
        internal Vector3 DeliveryPoint => deliveryMarker ? deliveryMarker.position : default;
        internal RiverSupplyJob RiverJob => riverJob;
        internal bool CanCastRiverStroke => riverSupply && riverSupply.Enabled && riverStroke == null &&
            !host.Mounted && host.Field.TryColdStroke(host.Actor.transform.position, host.View.Forward, out _, out _);
        internal bool IsControllingMatter => props?.IsControlling == true;
        internal bool UsesThermalCrossing => iceTilePrefab;
        internal bool ProjectileExtractsHeat(string abilityId) => environment.ProjectileExtractsHeat(abilityId);
        internal void ReadMatter(bool pressed, bool held) => props?.ReadControl(pressed, held);
        internal void ReleaseMatter() => props?.Release();

        internal IProjectileObserverFactory InitializeEnvironment(TitanV004Field field, SimulationClock clock)
        {
            if (!environment || !field)
                throw new InvalidOperationException("Sandbox projectiles require a streamed field and a thermal host.");
            environment.Initialize(field.World, clock, true);
            if (environment.UsesLocalHeat) environment.EnableFirePresentation();
            field.BindEnvironment(environment);
            return environment.ProjectileObservers;
        }

        internal void BindCreatureThermal(ElementalActorState state) =>
            state.BindEnvironment(environment, !environment.UsesFirePresentation && fireView ? fireView.gameObject : null);

        internal bool HasReactiveWorld => reactiveWorld;
        internal WorldObjectChange[] CaptureWorldChanges() => reactiveWorld ? reactiveWorld.Capture() : null;
        internal void ValidateWorldChanges(WorldObjectChange[] changes)
        {
            if (reactiveWorld) reactiveWorld.ValidateCheckpoint(changes);
        }

        internal void Bind(TitanMissionHost owner, FoundationProgress inventory, WorldObjectChange[] changes)
        {
            if (!environment || !heat || !lureEgg || !fireView || !warmthPrefab || !orb || !windTuning ||
                owner.Session.Data.sandbox == null || !inventory.Items.ContainsKey(lureEgg.Id))
                throw new InvalidOperationException("Sandbox scene bindings are incomplete.");
            host = owner; bag = inventory;
            Wind = new SandboxWind(host, environment, windTuning);
            if (environment.UsesFirePresentation)
            {
                fireVfx = new FireVfxPresenter(environment, transform);
                fireView.gameObject.SetActive(false);
            }
            environment.SetFocusTarget(host.Actor.transform);
            if (meadowGrass)
                meadowGrass.Bind(host.Field, environment, host.Actor.transform,
                    lightingProfile ? lightingProfile.activePreset : GraphicsQualityPreset.Medium);
            if (groundScatter)
                groundScatter.Bind(host.Field, environment, host.Actor.transform,
                    lightingProfile ? lightingProfile.activePreset : GraphicsQualityPreset.Medium);
            CreateAmbientPollen();
            if (lightingProfile)
            {
                environment.SetVfxCapacity(lightingProfile.MaxVfxInstancesFor(lightingProfile.activePreset));
                originalFogDensity = lightingProfile.clearFogDensity;
                RenderSettings.fogColor = lightingProfile.fogColor;
                RenderSettings.fogDensity = originalFogDensity;
                RenderSettings.ambientMode = lightingProfile.ambientMode;
                RenderSettings.ambientIntensity = lightingProfile.ambientIntensity;
                RenderSettings.reflectionIntensity = lightingProfile.reflectionIntensity;
                DynamicGI.UpdateEnvironment();
            }
            else
            {
                originalFogDensity = RenderSettings.fogDensity;
            }
            if (placedMatter)
            {
                foreach (Transform node in placedMatter)
                    if (host.Field.PlacementSurface(node.position) is Vector3 support) node.position = support;
                Physics.SyncTransforms();
            }
            utilityCasts.Add(TitanScoutOrb.SkillId, spell => orb.TryBegin(host, spell));
            if (campfireSpell) utilityCasts.Add(campfireSpell.Id, Ignite);
            if (riverChillSpell) utilityCasts.Add(riverChillSpell.Id, CastRiverStroke);
            originalFog = RenderSettings.fog;
            ownsFog = true;
            SampleWeather();
            Wind.Field.Step(Mission.Data.clock, weather.Fog);
            worldObjects = new WorldObjectRegistry(transform);
            if (reactiveWorld)
            {
                reactiveWorld.Bind(host.Field.World, environment, changes, host.Field.Landscapes,
                    host.Field.UsesIslandRoute
                        ? (Func<Vector3, Vector3?>)(point =>
                            !host.Field.InWetChannel(point) && host.Field.TryTerrainGround(point, out var th) ? th.point : null)
                        : null);
                reactiveWorld.Ignited += OnFuelIgnited;
                reactiveWorld.MatterIgnited += OnMatterIgnited;
            }
            // The gameplay controller encloses the thermal body; place the player on the dedicated Player layer.
            int playerLayer = LayerMask.NameToLayer(TitanMissionHost.PlayerLayerName);
            host.Actor.gameObject.layer = playerLayer >= 0 ? playerLayer : 2;
            warmthBody = Instantiate(warmthPrefab, host.Actor.transform);
            warmthBody.transform.localPosition = Vector3.up * .85f;
            environment.BindHierarchy(warmthBody.transform, runtimeScope);
            // The unique mission egg keeps its own thermal node across successive placements.
            Vector3 eggPosition = State.EggOnGround ? State.eggPosition : host.Actor.transform.position;
            eggBody = worldObjects.Spawn(BaitId, warmthPrefab, eggPosition + Vector3.up * .23f, State.EggOnGround);
            environment.BindRestoredBody(eggBody, BaitId, Mission.Expedition.State.eggC, 0, Mission.Tuning.expedition.ambientEggC);
            props = new SandboxWorldProps(host, environment, worldObjects, movableProps, reactiveWorld);
            if (iceTilePrefab) host.Field.BindThermalCrossing(environment, iceTilePrefab, iceSubdivisions, titanIceSupport);
            var anchors = new List<Vector3>();
            if (host.Field.HasChannel)
            {
                anchors.Add(host.Field.RiverBank(1));
                anchors.Add(host.Field.RiverBank(-1));
            }
            if (riverSupply && riverSupply.Enabled)
            {
                if (!iceTilePrefab || !riverSupply.coldStroke || riverSupply.detour == null ||
                    !float.IsFinite(riverSupply.mana) || riverSupply.mana <= 0 ||
                    !float.IsFinite(riverSupply.strokeSpeed) || riverSupply.strokeSpeed <= 0)
                    throw new InvalidOperationException("The river supply job requires an authored crossing and cold stroke.");
                State.riverSupply ??= new RiverSupplyState();
                riverJob = new RiverSupplyJob(host, bag, worldObjects, State.riverSupply, riverSupply);
                anchors.Add(riverJob.Depot);
                anchors.AddRange(riverJob.Detour);
                anchors.Add(riverJob.Destination);
            }
            host.Field.ConfigureRoutes(anchors);
            host.Field.PropObstructs = props.Obstructs;
            production = new SandboxThermalProduction(host, bag, worldObjects, environment, recipes, BindPickups);
            bag.Bag.Ledger.Changed += MarkInteractionsDirty;
            BindPickups();
            if (State.fireUntil > Mission.Data.clock)
            {
                if (!OpenFire(State.firePosition, State.fireSequence, out fire))
                    throw new InvalidOperationException("Cannot restore the saved heat source.");
                ShowFire(true);
            }
        }


        private MissionSession Mission => host.Session;
        private SandboxState State => Mission.Data.sandbox;

        internal AbilityFailure CastUtility(FoundationSpell spell) =>
            utilityCasts.TryGetValue(spell.Id, out var cast) ? cast(spell) : AbilityFailure.InvalidRequest;

        internal void Ignite() => Ignite(campfireSpell);

        private AbilityFailure Ignite(FoundationSpell spell)
        {
            if (!AimFire(out var point))
            {
                host.SandboxNotice(GameStrings.Get("notice.ignite_aim_invalid"));
                return AbilityFailure.InvalidTrajectory;
            }
            if (fire != null)
            {
                host.SandboxNotice(GameStrings.Get("notice.ignite_already_burning"));
                return AbilityFailure.Busy;
            }
            int sequence = checked(State.fireSequence + 1);
            AbilityFailure ReserveHeat(out IThermalInfluence source) =>
                OpenFire(point, sequence, out source) ? AbilityFailure.None : AbilityFailure.InvalidRequest;
            var cast = host.Actor.TryExecuteUtility(spell ? spell.Id : igniteAbilityId, spell ? spell.UtilityMana : heatMana,
                spell ? Mathf.CeilToInt(spell.UtilityCooldownSeconds * SimulationClock.TicksPerSecond) : 0,
                ReserveHeat, out IThermalInfluence effect);
            if (cast != AbilityFailure.None)
            {
                host.SandboxNotice(cast == AbilityFailure.InsufficientMana ? GameStrings.Get("notice.not_enough_mp") :
                    cast == AbilityFailure.Busy ? GameStrings.Get("notice.ignite_busy") :
                    environment.LastPreparationError ?? GameStrings.Get("notice.ignite_failed"));
                return cast;
            }
            fire = effect;
            State.fireSequence = sequence;
            State.firePosition = point;
            State.fireUntil = Mission.Data.clock + fireSeconds;
            nextSignal = 0;
            ShowFire(true);
            host.SandboxNotice(GameStrings.Format("notice.fire_lit",
                host.BindingDisplay(MissionAction.PutFood), host.BindingDisplay(MissionAction.PutWater)));
            return AbilityFailure.None;
        }

        private void OnFuelIgnited(CombustibleBody fuel) => EmitIgniteClues(fuel.transform.position);
        private void OnMatterIgnited(ReactiveMatter matter) => EmitIgniteClues(matter.transform.position);
        private void EmitIgniteClues(Vector3 point)
        {
            Mission.Signal(MissionClue.Light, point, 20, 6, CampfireSource);
        }

        private bool AimFire(out Vector3 point)
        {
            if (AimAtGround(out point))
            {
                point += Vector3.up * .24f;
                return true;
            }
            if (host.Mounted || !host.Field.HasFootSupport(host.Actor.transform.position) ||
                host.Actor.Interaction.IsCapturing) return false;
            var ray = host.View.Camera.ViewportPointToRay(new Vector3(.5f, .5f));
            if (!Physics.Raycast(ray, out var hit, placementRange + 8, host.SandboxBlockers, QueryTriggerInteraction.Ignore) ||
                !IsCombustible(hit.collider) ||
                !host.Field.AllowsPlayer(hit.point) ||
                Vector3.Distance(host.Actor.transform.position, hit.point) > placementRange) return false;
            point = hit.point + hit.normal * .18f;
            return !Physics.Linecast(host.Actor.transform.position + Vector3.up * 1.4f, point,
                host.SandboxBlockers, QueryTriggerInteraction.Ignore);
        }

        private static bool IsCombustible(Collider collider)
        {
            var matter = collider.GetComponentInParent<ReactiveMatter>();
            return matter ? matter.Profile && matter.Profile.CanBurn : collider.GetComponentInParent<CombustibleBody>();
        }

        private bool OpenFire(Vector3 point, int sequence, out IThermalInfluence effect)
        {
            var profile = heat.Snapshot().WithFire(1, scorchesSurface: true);
            return environment.Influences.TryOpen(new SourceIdentity(runtimeScope, sequence), profile,
                new Bounds(point, Vector3.one * (2 * profile.Radius)), out effect) == ThermalFailure.None;
        }

        internal void PlaceEgg()
        {
            if (State.eggOwner != SandboxEggOwner.Player)
            { host.SandboxNotice(GameStrings.Get("notice.egg_not_carried")); return; }
            if (!AimAtGround(out var point)) { host.SandboxNotice(GameStrings.Get("notice.egg_aim_ground")); return; }
            if (Vector3.Distance(point, Mission.Data.titan) < Mission.Tuning.safeDistance ||
                Vector3.Distance(host.Actor.transform.position, Mission.Data.titan) < Mission.Tuning.safeDistance)
            { host.SandboxNotice(GameStrings.Get("notice.egg_titan_too_close")); return; }
            if (!bag.Consume(lureEgg.Id)) { host.SandboxNotice(GameStrings.Get("notice.egg_take_out_first")); return; }
            State.eggPosition = point;
            State.eggOwner = SandboxEggOwner.Ground;
            worldObjects.SetPlacement(BaitId, point + Vector3.up * .23f);
            RememberEgg(point, "Placed");
            EggSound(point, 1);
            host.SandboxNotice(GameStrings.Get("notice.egg_placed"));
        }

        /// <summary>The egg falls where its carrier fell (death, knockdown). It is then an ordinary egg on the ground.</summary>
        internal void DropEggAt(Vector3 point)
        {
            if (host.Field.TrySurface(point, out var ground)) point = ground.point;
            State.eggPosition = point;
            State.eggOwner = SandboxEggOwner.Ground;
            worldObjects.SetPlacement(BaitId, point + Vector3.up * .23f);
            RememberEgg(point, "Dropped");
        }

        internal void PlaceFood(int recipe = 0)
        {
            if (!AimAtGround(out var point)) { host.SandboxNotice(GameStrings.Get("notice.food_aim_ground")); return; }
            production.Place(recipe, point);
        }

        internal void CastRiverStroke() => CastRiverStroke(riverChillSpell);

        private AbilityFailure CastRiverStroke(FoundationSpell spell)
        {
            if (!riverSupply || !riverSupply.Enabled || riverStroke != null) return AbilityFailure.Busy;
            if (host.Mounted || !host.Field.TryColdStroke(host.Actor.transform.position, host.View.Forward,
                out var start, out var end))
            {
                host.SandboxNotice(GameStrings.Get("notice.river_aim_bank"));
                return AbilityFailure.InvalidTrajectory;
            }

            var profile = riverSupply.coldStroke.Snapshot();
            var footprint = new Bounds(start, Vector3.zero);
            footprint.Encapsulate(end);
            footprint.Expand(profile.Radius * 2);
            AbilityFailure Reserve(out IThermalInfluence effect) =>
                environment.Influences.TryOpen(new SourceIdentity(RiverStrokeSource, ++strokeId), profile, footprint, out effect) == ThermalFailure.None
                    ? AbilityFailure.None : AbilityFailure.InvalidRequest;
            var result = host.Actor.TryExecuteUtility(spell ? spell.Id : "sandbox.river-cold",
                spell ? spell.UtilityMana : riverSupply.mana,
                spell ? Mathf.CeilToInt(spell.UtilityCooldownSeconds * SimulationClock.TicksPerSecond) : SimulationClock.TicksPerSecond,
                Reserve, out riverStroke);
            if (result != AbilityFailure.None)
            {
                host.SandboxNotice(GameStrings.Get(result == AbilityFailure.InsufficientMana ? "notice.not_enough_mp" : "notice.river_cannot_freeze"));
                return result;
            }
            strokeStart = start;
            strokeEnd = end;
            strokeDistance = 0;
            host.SandboxNotice(GameStrings.Get("notice.river_frost_spreading"));
            return AbilityFailure.None;
        }

        private void StepRiverStroke(float dt)
        {
            if (riverStroke == null) return;
            float length = Vector3.Distance(strokeStart, strokeEnd);
            float next = Mathf.Min(length, strokeDistance + riverSupply.strokeSpeed * dt);
            var from = Vector3.Lerp(strokeStart, strokeEnd, strokeDistance / length);
            var to = Vector3.Lerp(strokeStart, strokeEnd, next / length);
            if (riverStroke.Apply(new SweptInfluenceInterval(from, to, (next - strokeDistance) / riverSupply.strokeSpeed)) != ThermalFailure.None ||
                next >= length)
            {
                riverStroke.Dispose();
                riverStroke = null;
            }
            strokeDistance = next;
        }

        private void MarkInteractionsDirty() => interactionsDirty = true;

        private void EnsurePickupsCurrent()
        {
            if (interactionsDirty || pickups == null) BindPickups();
        }

        private Vector3 LookDirection
        {
            get
            {
                Vector3 forward = host.View.Forward;
                Vector3 flat = new Vector3(forward.x, 0f, forward.z);
                return flat.sqrMagnitude > 1e-4f ? flat.normalized : forward;
            }
        }

        private void BindPickups()
        {
            var actions = new List<WorldInteraction>
            {
                new("pickup.egg", "interact.pickup_egg",
                    () => State.EggOnGround ? State.eggPosition :
                        State.eggOwner == SandboxEggOwner.Nest ? Mission.Tuning.sandboxNest : null,
                    TakeEgg,
                    hintKey: () => State.eggOwner == SandboxEggOwner.Nest && !Mission.CanTakeNestEgg
                        ? "interact.hint.nest_guarded"
                        : Mission.Expedition.State.eggC <= Mission.Tuning.expedition.coldEggC + 1f
                            ? "interact.hint.chilled_scent"
                            : null)
            };
            if (riverJob != null) actions.InsertRange(0, riverJob.Interactions);
            production.AddInteractions(actions);
            actions.AddRange(props.Interactions);
            host.AddWildlifeInteractions(actions);
            host.AddVendorInteraction(actions);
            host.AddPatrolDisclosureInteraction(actions);
            host.AddTabbyInteraction(actions);
            host.AddAgentCarryInteractions(actions);
            host.AddContainerInteractions(actions);
            pickups = new NearbyInteractions(host.ContainerReach, PickupObstructed, actions.ToArray());
            interactionsDirty = false;
        }

        internal string PickupPrompt
        {
            get
            {
                if (IsControllingMatter)
                    return GameStrings.Format("interact.release_matter", host.BindingDisplay(MissionAction.ControlMatter));
                EnsurePickupsCurrent();
                return pickups?.PromptAt(host.Actor.transform.position, LookDirection, host.BindingDisplay(MissionAction.Interact));
            }
        }

        private bool PickupObstructed(Vector3 player, Vector3 ground) =>
            Physics.Linecast(player + Vector3.up * 1.35f, ground + Vector3.up * .18f,
                host.SandboxBlockers, QueryTriggerInteraction.Ignore);

        internal bool Pickup()
        {
            EnsurePickupsCurrent();
            var result = pickups.TryExecute(host.Actor.transform.position, LookDirection);
            if (result == InteractionOutcome.Blocked) host.SandboxNotice(GameStrings.Get("notice.interaction_blocked"));
            return result != InteractionOutcome.NoTarget;
        }

        private bool StoreOne(FoundationItem item)
        {
            if (bag.TryExchange(empty, new[] { new FoundationStack(item.Id, 1) }) == PlayerCommandResult.Ok) return true;
            host.SandboxNotice(GameStrings.Get("notice.inventory_full_item"));
            return false;
        }

        private bool TakeEgg()
        {
            if (host.CarriesAgent) return false;
            if (!State.EggOnGround && !Mission.CanTakeNestEgg)
            {
                host.SandboxNotice(GameStrings.Get("notice.egg_nest_guarded"));
                return false;
            }
            if (!StoreOne(lureEgg)) return false;
            Mission.TakeEgg();
            RememberEgg(host.Actor.transform.position, "Carried by Tuxedo");
            EggSound(State.eggPosition, 1.2f);
            host.SandboxNotice(GameStrings.Get("notice.egg_picked_up"));
            return true;
        }

        internal void Tick(SimulationClock clock, float dt, bool crouched)
        {
            SampleWeather();
            props.Step(dt);
            Wind.Step(clock.Tick, weather.Fog, crouched, props, dt);
            StepDelivery(dt);
            double now = Mission.Data.clock;
            if (fire != null)
            {
                pendingHeatSeconds += Math.Min(dt, Math.Max(0, State.fireUntil - now + dt));
                bool expired = now >= State.fireUntil || !fire.IsActive;
                if (pendingHeatSeconds > 0 && (expired || clock.Tick % 6 == 0))
                {
                    expired |= fire.Apply(new SweptInfluenceInterval(State.firePosition, State.firePosition, pendingHeatSeconds)) != ThermalFailure.None;
                    EnvironmentWorldHost.SetFireFuel(fire, (float)((State.fireUntil - now) / fireSeconds));
                    pendingHeatSeconds = 0;
                }
                if (expired)
                {
                    fire.Dispose();
                    fire = null;
                    State.fireUntil = 0;
                    ShowFire(false);
                }
            }
            if (fire != null && now >= nextSignal)
            {
                nextSignal = now + 5;
                Mission.Signal(MissionClue.Light, State.firePosition, 26, 6, CampfireSource);
            }
            // The egg's thermal body always exists where the egg physically is: on the ground, or with whoever
            // carries the container holding it (player, horse, a pile), so its temperature follows real exposure.
            Vector3? eggAt = State.eggOwner switch
            {
                SandboxEggOwner.Ground => State.eggPosition + Vector3.up * .23f,
                SandboxEggOwner.Nest => Mission.Tuning.sandboxNest + Vector3.up * .23f,
                SandboxEggOwner.Player => host.EggCarrierPosition(),
                _ => null
            };
            if (eggAt.HasValue != eggBody.gameObject.activeSelf ||
                eggAt.HasValue && (eggBody.transform.position - eggAt.Value).sqrMagnitude > .01f)
                worldObjects.SetPlacement(BaitId, eggAt);
            StepRiverStroke(dt);
            environment.Step(clock.Tick);
            Wind.StepSmoke(Mission);
            host.Field.StepThermalCrossing();
            riverJob?.Step();
            if (eggAt.HasValue && environment.TryReadBody(eggBody, out var bait) && bait.Active)
                Mission.Expedition.State.eggC = (float)bait.TemperatureCelsius;
            bool hasBody = environment.TryReadBody(warmthBody, out var body) && body.Active;
            if (environment.UsesLocalHeat)
            {
                float heatDelta = hasBody ? (float)body.LocalDeltaCelsius : 0;
                WarmthStrength = heatDelta > 0 ? 2 * heatDelta / (heatDelta + host.WarmthReferenceCelsius) : 0;
            }
            else WarmthStrength = hasBody && body.TemperatureCelsius >= warmAtCelsius ? 1 : 0;
            if (hasBody && body.TemperatureCelsius <= chillAtCelsius)
                movementEffects.Apply("cold-exposure", chilledSpeed, clock.Tick + SimulationClock.TicksPerSecond);
            else if (IsWarm) movementEffects.Remove("cold-exposure");
            float pace = movementEffects.ReadMultiplier(clock.Tick);
            IsChilled = pace < 1;
            host.Actor.Motor.SetStatusMultiplier(Mathf.Clamp(pace * host.MovementPace, .05f, 1));
            production.Step(dt);
        }

        internal bool TryAnimalEat(Vector3 position) => production.TryAnimalEat(position);

        internal void CapturePlacedFood()
        {
            production.Capture();
            State.props = props.Capture();
        }

        private void SampleWeather()
        {
            weather.Sample(Mission.Data.clock);
            host.Field.Visibility = weather.Visibility;
            bool showFog = originalFog || weather.Fog > .01f;
            if (RenderSettings.fog != showFog) RenderSettings.fog = showFog;
            float mistDensity = lightingProfile ? lightingProfile.mistFogDensity : 0.0042f;
            float density = Mathf.Lerp(originalFogDensity, Mathf.Max(mistDensity, originalFogDensity), weather.Fog);
            if (Mathf.Abs(RenderSettings.fogDensity - density) > .0001f) RenderSettings.fogDensity = density;
        }

        private void StepDelivery(float dt)
        {
            if (!deliveryMarkerPrefab) return;
            if (delivery == null)
            {
                Vector3 site = host.FieldStart + deliveryOffset;
                if (!host.Field.TrySurface(site, out var support)) return;
                var cargo = props.Get(Guid.ParseExact(demonstrationCargo, "N"));
                if (!cargo) throw new InvalidOperationException("The delivery goal requires an authored cargo object.");
                Vector3 point = support.point + Vector3.up * .04f;
                deliveryMarker = worldObjects.Spawn(Guid.NewGuid(), deliveryMarkerPrefab, point);
                delivery = new ObjectDeliveryGoal(cargo, new Bounds(point + Vector3.up * .5f, new Vector3(2, 1.2f, 2)),
                    State.cargoDelivered);
            }
            bool ready = host.Field.World.IsReadyAt(deliveryMarker.position);
            if (deliveryMarker.gameObject.activeSelf != ready) deliveryMarker.gameObject.SetActive(ready);
            if (ready && delivery.Step(dt))
            {
                State.cargoDelivered = true;
                host.SandboxNotice(GameStrings.Get("notice.crate_delivered"));
            }
        }

        private bool AimAtGround(out Vector3 point)
        {
            point = default;
            if (host.Mounted || !host.Field.HasFootSupport(host.Actor.transform.position) ||
                host.Actor.Interaction.IsCapturing) return false;
            var camera = host.View.Camera;
            if (!Physics.Raycast(camera.ViewportPointToRay(new Vector3(.5f, .5f)), out var hit,
                placementRange + 8, host.SandboxBlockers, QueryTriggerInteraction.Ignore) ||
                !host.Field.TrySurface(hit.point, out var ground) || hit.collider != ground.collider ||
                (ground.point - hit.point).sqrMagnitude > .1f ||
                Vector3.Distance(host.Actor.transform.position, hit.point) > placementRange ||
                !host.Field.AllowsPlayer(hit.point) || Vector3.Angle(ground.normal, Vector3.up) > 28) return false;
            if (Physics.Linecast(host.Actor.transform.position + Vector3.up * 1.4f,
                ground.point + Vector3.up * .16f, host.SandboxBlockers, QueryTriggerInteraction.Ignore)) return false;
            point = ground.point;
            return true;
        }

        private void ShowFire(bool active)
        {
            if (fireVfx != null) return;
            fireView.position = State.firePosition;
            fireView.gameObject.SetActive(active);
        }

        private void CreateAmbientPollen()
        {
            if (ambientPollenNode || !host || !host.Actor || !ambientPollenMaterial) return;
            ambientPollenNode = new GameObject("AmbientPollenMotes");
            ambientPollenNode.layer = 2;
            ambientPollenNode.transform.SetParent(host.Actor.transform, false);
            ambientPollenNode.transform.localPosition = Vector3.up * 2.5f;

            var ps = ambientPollenNode.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); // AddComponent starts playing; configure stopped
            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.duration = 6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 6.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 36;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.0f, 0.94f, 0.70f, 0.48f),
                new Color(0.86f, 0.98f, 0.72f, 0.36f));

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(22f, 6f, 22f);

            var emission = ps.emission;
            emission.rateOverTime = 7f;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.10f, 0.14f);
            vel.z = new ParticleSystem.MinMaxCurve(0.15f, 0.40f);

            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.95f, 0.76f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.65f, 0.35f), new GradientAlphaKey(0.65f, 0.65f), new GradientAlphaKey(0f, 1f) });
            fade.color = grad;

            var renderer = ambientPollenNode.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = ambientPollenMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            ps.Play(true);
        }

        private void EggSound(Vector3 point, float pitch)
        {
            if (host.HasSystemicAudio || !worldAudio || !eggCue) return;
            worldAudio.transform.position = point;
            worldAudio.pitch = pitch;
            worldAudio.PlayOneShot(eggCue, .55f);
        }

        internal void Close()
        {
            fireVfx?.Dispose();
            fireVfx = null;
            if (bag?.Bag?.Ledger != null) bag.Bag.Ledger.Changed -= MarkInteractionsDirty;
            interactionsDirty = false;
            utilityCasts.Clear();
            pickups = null;
            props?.Close();
            if (reactiveWorld)
            {
                reactiveWorld.Ignited -= OnFuelIgnited;
                reactiveWorld.MatterIgnited -= OnMatterIgnited;
                reactiveWorld.Close();
            }
            orb?.End();
            fire?.Dispose();
            fire = null;
            riverStroke?.Dispose();
            riverStroke = null;
            if (host) host.Field.CloseThermalCrossing();
            if (meadowGrass) meadowGrass.Close();
            if (ambientPollenNode) Destroy(ambientPollenNode);
            ambientPollenNode = null;
            if (ownsFog)
            {
                RenderSettings.fog = originalFog;
                RenderSettings.fogDensity = originalFogDensity;
                ownsFog = false;
            }
            if (environment) environment.Dispose();
            worldObjects?.Dispose();
            if (warmthBody) Destroy(warmthBody.gameObject);
            warmthBody = null;
            eggBody = null;
        }

        internal void PresentFire(Camera camera, float elapsed) => fireVfx?.Present(camera, elapsed);
    }
}
