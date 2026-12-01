using System;
using System.Collections.Generic;
using MochiGrove.Environment.Integration;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Interaction;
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
        private readonly Guid runtimeScope = new Guid("22a491fa-283e-4fc5-a141-fdd814302cbd");
        private readonly FoundationStack[] empty = Array.Empty<FoundationStack>();
        private double nextSignal, pendingHeatSeconds;
        internal TitanScoutOrb Orb => orb;
        internal int Eggs => bag?.Count(lureEgg.Id) ?? 0;
        internal const string EggItemId = "sandbox.lure-egg";
        internal void RememberEgg(Vector3 position, string detail) =>
            State.Remember("the-blue-egg", SandboxObservationKind.Egg, position, 0, false, detail, Mission.Data.clock);
        internal int RawCount => production?.IngredientCount(0) ?? 0;
        internal bool IsWarm { get; private set; }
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
            field.BindEnvironment(environment);
            return environment.ProjectileObservers;
        }

        internal bool HasReactiveWorld => reactiveWorld;
        internal WorldObjectChange[] CaptureWorldChanges() => reactiveWorld ? reactiveWorld.Capture() : null;

        internal void Bind(TitanMissionHost owner, FoundationProgress inventory, WorldObjectChange[] changes)
        {
            if (!environment || !heat || !lureEgg || !fireView || !warmthPrefab || !orb ||
                owner.Session.Data.sandbox == null || !inventory.Items.ContainsKey(lureEgg.Id))
                throw new InvalidOperationException("Sandbox scene bindings are incomplete.");
            ElementalActorState.RegisterFlamePrefab(fireView.gameObject);
            host = owner; bag = inventory;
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
            // The gameplay controller encloses the thermal body; only the physical terrain and props occlude it.
            host.Actor.gameObject.layer = 2; // Ignore Raycast, also used by the other mission actors.
            warmthBody = Instantiate(warmthPrefab, host.Actor.transform);
            warmthBody.transform.localPosition = Vector3.up * .85f;
            environment.BindHierarchy(warmthBody.transform, runtimeScope);
            // The unique mission egg keeps its own thermal node across successive placements.
            Vector3 eggPosition = State.EggOnGround ? State.eggPosition : host.Actor.transform.position;
            eggBody = worldObjects.Spawn(BaitId, warmthPrefab, eggPosition + Vector3.up * .23f, State.EggOnGround);
            environment.BindRestoredBody(eggBody, BaitId, Mission.Expedition.State.eggC, 0);
            props = new SandboxWorldProps(host, environment, worldObjects, movableProps, reactiveWorld);
            if (iceTilePrefab) host.Field.BindThermalCrossing(environment, iceTilePrefab, iceSubdivisions, titanIceSupport);
            var anchors = new List<Vector3> { host.Field.RiverBank(1), host.Field.RiverBank(-1) };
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
                host.SandboxNotice("Aim at dry ground or nearby flammable material.");
                return AbilityFailure.InvalidTrajectory;
            }
            if (fire != null)
            {
                host.SandboxNotice("Campfire is already burning. Stay near to warm up or cook food.");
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
                host.SandboxNotice(cast == AbilityFailure.InsufficientMana ? "Not enough MP." :
                    cast == AbilityFailure.Busy ? "Finish the current action before lighting a fire." :
                    environment.LastPreparationError ?? "Unable to apply heat here.");
                return cast;
            }
            fire = effect;
            State.fireSequence = sequence;
            State.firePosition = point;
            State.fireUntil = Mission.Data.clock + fireSeconds;
            nextSignal = 0;
            ShowFire(true);
            host.SandboxNotice("Fire lit. Press X to place meat or V to place water nearby.");
            return AbilityFailure.None;
        }

        private void OnFuelIgnited(CombustibleBody fuel) => EmitIgniteClues(fuel.transform.position);
        private void OnMatterIgnited(ReactiveMatter matter) => EmitIgniteClues(matter.transform.position);
        private void EmitIgniteClues(Vector3 point)
        {
            Mission.Signal(MissionClue.Light, point, 20, 6);
            Mission.Signal(MissionClue.Smoke, point + Vector3.up * 1.2f, 24, 8);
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
                !hit.collider.GetComponentInParent<CombustibleBody>() ||
                !host.Field.AllowsPlayer(hit.point) ||
                Vector3.Distance(host.Actor.transform.position, hit.point) > placementRange) return false;
            point = hit.point + hit.normal * .18f;
            return !Physics.Linecast(host.Actor.transform.position + Vector3.up * 1.4f, point,
                host.SandboxBlockers, QueryTriggerInteraction.Ignore);
        }

        private bool OpenFire(Vector3 point, int sequence, out IThermalInfluence effect)
        {
            var profile = heat.Snapshot();
            return environment.Influences.TryOpen(new SourceIdentity(runtimeScope, sequence), profile,
                new Bounds(point, Vector3.one * (2 * profile.Radius)), out effect) == ThermalFailure.None;
        }

        internal void PlaceEgg()
        {
            if (State.eggOwner != SandboxEggOwner.Player)
            { host.SandboxNotice("Tuxedo is not carrying The Blue's egg."); return; }
            if (!AimAtGround(out var point)) { host.SandboxNotice("Aim at valid flat ground to place the egg."); return; }
            if (Vector3.Distance(point, Mission.Data.titan) < Mission.Tuning.safeDistance ||
                Vector3.Distance(host.Actor.transform.position, Mission.Data.titan) < Mission.Tuning.safeDistance)
            { host.SandboxNotice("The Blue is too close to place bait."); return; }
            if (!bag.Consume(lureEgg.Id)) { host.SandboxNotice("No eggs remaining."); return; }
            State.eggPosition = point;
            State.eggOwner = SandboxEggOwner.Ground;
            worldObjects.SetPlacement(BaitId, point + Vector3.up * .23f);
            RememberEgg(point, "Placed");
            EggSound(point, 1);
            host.SandboxNotice("Placed The Blue's egg.");
        }

        internal void PlaceFood(int recipe = 0)
        {
            if (!AimAtGround(out var point)) { host.SandboxNotice("Aim at flat ground near your target spot."); return; }
            production.Place(recipe, point);
        }

        internal void CastRiverStroke() => CastRiverStroke(riverChillSpell);

        private AbilityFailure CastRiverStroke(FoundationSpell spell)
        {
            if (!riverSupply || !riverSupply.Enabled || riverStroke != null) return AbilityFailure.Busy;
            if (host.Mounted || !host.Field.TryColdStroke(host.Actor.transform.position, host.View.Forward,
                out var start, out var end))
            {
                host.SandboxNotice("Stand at the riverbank and aim across the channel to freeze a crossing.");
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
                host.SandboxNotice(result == AbilityFailure.InsufficientMana ? "Not enough MP." : "Cannot freeze water here.");
                return result;
            }
            strokeStart = start;
            strokeEnd = end;
            strokeDistance = 0;
            host.SandboxNotice("Frost is spreading across the water.");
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

        private void BindPickups()
        {
            var actions = new List<WorldInteraction> { new("E Pick up egg", () => State.EggOnGround ? State.eggPosition : null, TakeEgg) };
            if (riverJob != null) actions.InsertRange(0, riverJob.Interactions);
            production.AddInteractions(actions);
            actions.AddRange(props.Interactions);
            pickups = new NearbyInteractions(2.3f, PickupObstructed, actions.ToArray());
        }

        internal string PickupPrompt
        {
            get
            {
                if (IsControllingMatter) return "Release C to drop";
                string prompt = pickups?.PromptAt(host.Actor.transform.position);
                if (prompt == "E Pick up egg" && Mission.Expedition.State.eggC <= Mission.Tuning.expedition.coldEggC + 1f)
                    return prompt + " (chilled · faint scent)";
                return prompt;
            }
        }

        private bool PickupObstructed(Vector3 player, Vector3 ground) =>
            Physics.Linecast(player + Vector3.up * 1.35f, ground + Vector3.up * .18f,
                host.SandboxBlockers, QueryTriggerInteraction.Ignore);

        internal bool Pickup()
        {
            var result = pickups.TryExecute(host.Actor.transform.position);
            if (result == InteractionOutcome.Blocked) host.SandboxNotice("Path to item is blocked.");
            return result != InteractionOutcome.NoTarget;
        }

        private bool StoreOne(FoundationItem item)
        {
            if (bag.TryExchange(empty, new[] { new FoundationStack(item.Id, 1) }) == PlayerCommandResult.Ok) return true;
            host.SandboxNotice("Inventory full. Item left on the ground.");
            return false;
        }

        private bool TakeEgg()
        {
            if (!StoreOne(lureEgg)) return false;
            State.eggOwner = SandboxEggOwner.Player;
            worldObjects.SetPlacement(BaitId, null);
            RememberEgg(host.Actor.transform.position, "Carried by Tuxedo");
            EggSound(State.eggPosition, 1.2f);
            host.SandboxNotice("Picked up the egg.");
            return true;
        }

        internal void Tick(SimulationClock clock, float dt)
        {
            SampleWeather();
            props.Step(dt);
            StepDelivery(dt);
            double now = Mission.Data.clock;
            if (fire != null)
            {
                pendingHeatSeconds += Math.Min(dt, Math.Max(0, State.fireUntil - now + dt));
                bool expired = now >= State.fireUntil || !fire.IsActive;
                if (pendingHeatSeconds > 0 && (expired || clock.Tick % 6 == 0))
                {
                    expired |= fire.Apply(new SweptInfluenceInterval(State.firePosition, State.firePosition, pendingHeatSeconds)) != ThermalFailure.None;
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
                Mission.Signal(MissionClue.Light, State.firePosition, 26, 6);
                Mission.Signal(MissionClue.Smoke, State.firePosition + Vector3.up * 1.4f, 32, 8);
            }
            if (eggBody.gameObject.activeSelf != State.EggOnGround)
                worldObjects.SetPlacement(BaitId, State.EggOnGround ? State.eggPosition + Vector3.up * .23f : null);
            StepRiverStroke(dt);
            environment.Step(clock.Tick);
            host.Field.StepThermalCrossing();
            riverJob?.Step();
            if (State.EggOnGround && environment.TryReadBody(eggBody, out var bait) && bait.Active)
                Mission.Expedition.State.eggC = (float)bait.TemperatureCelsius;
            bool hasBody = environment.TryReadBody(warmthBody, out var body) && body.Active;
            IsWarm = hasBody && body.TemperatureCelsius >= warmAtCelsius;
            if (hasBody && body.TemperatureCelsius <= chillAtCelsius)
                movementEffects.Apply("cold-exposure", chilledSpeed, clock.Tick + SimulationClock.TicksPerSecond);
            else if (IsWarm) movementEffects.Remove("cold-exposure");
            float pace = movementEffects.ReadMultiplier(clock.Tick);
            IsChilled = pace < 1;
            host.Actor.Motor.SetStatusMultiplier(pace);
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
                host.SandboxNotice("Crate delivered inside the receiving zone.");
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
        }

        private void EggSound(Vector3 point, float pitch)
        {
            if (!worldAudio || !eggCue) return;
            worldAudio.transform.position = point;
            worldAudio.pitch = pitch;
            worldAudio.PlayOneShot(eggCue, .55f);
        }

        internal void Close()
        {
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
    }
}
