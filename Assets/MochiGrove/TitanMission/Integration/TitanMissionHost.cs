using System;
using System.Collections;
using System.IO;
using System.Linq;
using MochiGrove.Agents.Runtime;
using MochiGrove.Environment.Integration;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Actor;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.Gameplay.Runtime.Movement;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.Gameplay.Runtime.View;
using MochiGrove.NpcReaction.Runtime;
using MochiGrove.PlayerAvatar.Runtime;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.PlayerUI;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost : MonoBehaviour, IMovementGate
    {
        internal const string PlayerLayerName = "Player";

        [SerializeField] private MissionTuning tuning;
        [SerializeField] private FoundationCatalog playerCatalog;
        [SerializeField] private GameplayInputBindings bindings;
        [SerializeField] private InputActionAsset missionControls;
        [SerializeField] private TextAsset localizedStrings;
        [SerializeField] private GameObject groundPileMarkerPrefab, droppedBackpackMarkerPrefab;
        [SerializeField] private GameplayActor playerPrefab;
        [SerializeField] private GameplayActor tuxedoPlayerPrefab;
        [SerializeField, Tooltip("Spawn the original player avatar the next time the sandbox loads.")]
        private bool useLegacyPlayerAvatar;
        [SerializeField] private ThirdPersonView view;
        [SerializeField] private Transform fieldSpawn, projectiles, staging;
        [SerializeField] private TitanLure titan;
        [SerializeField] private ReactionTarget titanTarget;
        [SerializeField] private LayerMask blockers;
        [SerializeField] private MissionWitnessView[] witnesses;
        [SerializeField] private GameObject egg;
        [SerializeField] private TitanV004Field field;
        [SerializeField] private TitanSandbox sandbox;
        [SerializeField] private ReactionTarget sandboxEggTarget;
        private MissionStore store;
        private GameplayActor actor;
        private PlayerBackpackView backpackView;
        private FoundationProgress inventory;
        private FoundationVitals vitals;
        private SimulationClock clock;
        private TimeOverrideService time;
        private InputModeRouter modes;
        private GameplayInputSource controls;
        private MissionInput commands;
        private TimeOverrideLease pause;
        private InputModeLease ui, quickWheelUi;
        private WorldContainerMarkerPresenter containerMarkers;
        private double nextSave, messageUntil, nextObservation;
        private Vector3 dryPlayer, dryTitan;
        private bool ready, quitting;
        private FeatureLab featureLab;
        private string notice;

        internal MissionSession Session { get; private set; }
        internal GameplayActor Actor => actor;
        internal FoundationVitals Vitals => vitals;
        internal ThirdPersonView View => view;
        internal MissionWitnessView[] Witnesses => witnesses;
        internal bool Ready => ready;
        internal string SaveDirectoryOverride { get; set; }
        internal string Message => Time.unscaledTimeAsDouble < messageUntil ? notice : "";
        internal TitanV004Field Field => field;
        internal Vector3 FieldStart => tuning.Layout ? tuning.Layout.OpeningCamp : fieldSpawn.position;
        internal TitanSandbox Sandbox => sandbox;
        internal LayerMask SandboxBlockers => blockers;
        internal Transform TitanTransform => titan.transform;
        internal void SandboxNotice(string message) => Say(message);
        internal string BindingDisplay(MissionAction action) => commands != null ? commands.BindingDisplay(action) : action.ToString();

        public bool ShellReady => Ready;
        public bool ShellPaused => IsPaused && panel == PlayerPanel.None && !recovering;
        public string ShellLoadingError => !ready ? loadingError : null;
        public float ShellLoadingProgress
        {
            get
            {
                if (ShellReady) return 1;
                if (!field || !field.World) return 0;
                var world = field.World;
                int cells = world.ActiveCellCount;
                return cells == 0 ? 0 : Mathf.Clamp01(1f - (float)world.OutstandingOperations / cells);
            }
        }
        private string loadingError;
        private Action<string, float, int> shellCheckpointSaved;
        private Action shellBack;
        private Action<TitanMissionHost> shellInputsReady;
        private bool shellRequireCheckpoint;

        // SceneManager.sceneLoaded is raised before Start, so a shell can select a slot before the store opens.
        public void ConfigureShell(string directory, bool requireCheckpoint, Action<string, float, int> checkpointSaved, Action back,
            Action<TitanMissionHost> inputsReady)
        {
            if (store != null) throw new InvalidOperationException("The mission store has already opened.");
            SaveDirectoryOverride = directory;
            shellRequireCheckpoint = requireCheckpoint;
            shellCheckpointSaved = checkpointSaved;
            shellBack = back;
            shellInputsReady = inputsReady;
        }

        public bool SaveFromShell() => Save();

        public void ResumeFromShell()
        {
            if (ShellPaused) TogglePause();
        }

        public IEnumerator CloseForShell()
        {
            ready = false;
            Application.wantsToQuit -= SaveBeforeQuit;
            if (actor) actor.InterruptActions();
            ReleaseQuickWheelLease();
            if (pause != null) TogglePause();
            // Give presentation a chance to release its scene-owned renderers before the scene destroys them.
            if (combatFeedback) combatFeedback.enabled = false;
            if (feedbackAudio) feedbackAudio.enabled = false;
            if (sandbox) sandbox.Close();
            if (field && field.World)
            {
                field.World.enabled = false;
                while (field.World.OutstandingOperations != 0) yield return null;
            }
        }

        public InputActionAsset LiveGameplayBindings => controls?.Actions;
        public InputActionAsset LiveMissionBindings => commands?.Asset;
        public UnityEngine.InputSystem.UI.InputSystemUIInputModule ShellUiInput => foundationUiInput;
        public void ApplyShellFieldOfView(float degrees) => view.SetBaseFieldOfView(degrees);

        public InputAction LiveCastBinding(string id) =>
            castInputs.TryGetValue(id, out var action) ? action : null;

        private void Awake()
        {
            TryGetComponent(out featureLab);
            if (localizedStrings != null) GameStrings.Load(localizedStrings);
            int playerLayer = LayerMask.NameToLayer(PlayerLayerName);
            if (playerLayer >= 0) blockers &= ~(1 << playerLayer);
        }

        private IEnumerator Start()
        {
            if (!sandbox || !field || !elements)
            {
                loadingError = GameStrings.Get("shell.load_failed");
                Debug.LogError("[Titan Mission] Sandbox, field and elements must be assigned.", this);
                yield break;
            }
            if (!LoadSession()) yield break;
            Say(GameStrings.Get("notice.loading_terrain"));
            double deadline = Time.realtimeSinceStartupAsDouble + 110;
            while ((!field.Settled || !field.IsLoadedAt(Session.Data.player)) &&
                field.Error == null && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            if (!field.Settled || !field.IsLoadedAt(Session.Data.player) ||
                !field.TrySurface(Session.Data.player, out var support))
            {
                Debug.LogError("[Titan Mission] Terrain and collider were not ready for the route.", this);
                loadingError = GameStrings.Get("notice.terrain_not_ready");
                Say(loadingError);
                yield break;
            }
            Session.Data.player = support.point + Vector3.up * .11f;
            if (field.TrySurface(Session.Data.titan, out var titanSupport))
                Session.Data.titan = titanSupport.point;
            SpawnActor();
        }

        private bool LoadSession()
        {
            try
            {
                bool sharedWorld = sandbox.HasReactiveWorld;
                string slot = sharedWorld ? "TheBlue-unified-v1" : "TitanMission-Sandbox-v2";
                field.BindLayout(tuning.Layout);
                if (featureLab)
                {
                    Session = new MissionSession(tuning, titan.transform.position, FieldStart);
                    featureLab.Seed(Session);
                    ValidatePayload(Session, Array.Empty<WorldObjectChange>(), selectCandidate: true);
                }
                else
                {
                    store = new MissionStore(SaveDirectoryOverride ?? Path.Combine(Application.persistentDataPath, "MochiGrove", slot), sharedWorld);
                    Session = store.Load(tuning, titan.transform.position, FieldStart,
                        (candidate, changes) => ValidatePayload(candidate, changes, selectCandidate: true), shellRequireCheckpoint);
                }
                if (Session.Data.stage == MissionStage.Hub) Session.StartRouteSlice();
                if (sandbox.UsesThermalCrossing)
                {
                    if (field.InWetChannel(Session.Data.player)) Session.Data.player = FieldStart;
                    if (field.InWetChannel(Session.Data.titan)) Session.SetTitan(titan.transform.position, false);
                }
                field.Begin(Session.Data.player);
                return true;
            }
            catch (Exception problem)
            {
                Debug.LogError("[Titan Mission] " + problem, this);
                loadingError = GameStrings.Get("shell.load_failed");
                Say(problem.Message);
                return false;
            }
        }

        private void SpawnActor()
        {
            try
            {
                var saved = string.IsNullOrEmpty(Session.Data.playerData) ? null :
                    ReadSandboxFoundation(Session, JsonUtility.FromJson<FoundationSnapshot>(Session.Data.playerData));
                inventory = new FoundationProgress(playerCatalog, RestoreBag(saved, Session.Data.player, log: true), saved,
                    playerPrefab.BaseMeleeDamage, playerPrefab.BaseWalkSpeed);
                vitals = new FoundationVitals(playerCatalog, saved);
                clock = new SimulationClock();
                time = new TimeOverrideService(new UnityTimeBackend());
                modes = new InputModeRouter(new UnityCursorBackend());
                controls = new GameplayInputSource(bindings, modes);
                commands = new MissionInput(missionControls);
                var avatarPrefab = tuxedoPlayerPrefab && !useLegacyPlayerAvatar ? tuxedoPlayerPrefab : playerPrefab;
                actor = Instantiate(avatarPrefab, Session.Data.player, Quaternion.identity);
                backpackView = actor.GetComponentInChildren<PlayerBackpackView>();
                view.AlignHeading(field.Heading);
                var observers = sandbox.InitializeEnvironment(field, clock);
                actor.Bind(new ActorServices(1, clock, time, modes, view, this, projectiles, staging, observers));
                field.World.SetFocus(actor.transform);
                ApplyFoundationLoadout();
                elements.Validate(inventory.Spells);
                UpdateElementDrawing(CurrentElement);
                EnableCastMethods();
                if (saved != null)
                {
                    actor.RestoreResources(saved.mana);
                    foreach (var cooldown in saved.cooldowns) actor.RestoreCooldown(cooldown.id, cooldown.ticks);
                }
                actor.AimedCastRejected += OnAimedCastRejected;
                Session.Changed += OnMissionChanged;
                foreach (var witness in witnesses)
                {
                    var route = Array.Find(tuning.witnesses, candidate => candidate.id == witness.Identity);
                    if (route == null) throw new InvalidOperationException("Unknown scene witness: " + witness.Identity);
                    witness.Bind(Session, route, field, appraisal, sandbox);
                }
                foreach (var target in GetComponentsInChildren<MissionCombatTarget>(true)) target.Bind(Session);
                BindWitnessPerception();
                BindAgentAppraisal();
                BindAgentInformation();
                BindAgentRoutines();
                BindPhysicalActions();
                BindAgentTrade();
                BindExpedition();
                BindAgentWildlife();
                containerMarkers = new WorldContainerMarkerPresenter(inventory.Bag.Ledger, field,
                    groundPileMarkerPrefab, droppedBackpackMarkerPrefab);
                sandbox.Bind(this, inventory, store?.WorldObjects ?? Array.Empty<WorldObjectChange>());
                foreach (var witness in witnesses) witness.BindWind(sandbox.Wind);
                titan.BindCreatureThermal(sandbox);
                BindSandboxCombat();
                BindSandboxMelee();
                BindSandboxAnimation();
                BindSandboxBurst();
                BindMountTravel();
                BindEggCondition();
                BindTitanScent();
                BindTabby();
                dryPlayer = actor.transform.position;
                dryTitan = Session.Data.titan;
                BindKnowledge();
                BindDialogue();
                BindFoundationView(saved);
                BindAgentHud();
                if (featureLab) Feedback.Received += ReadLabFeedback;
                shellInputsReady?.Invoke(this);
                ready = true;
                ApplyWorld();
                Application.wantsToQuit += SaveBeforeQuit;
                Say(GameStrings.Get("notice.controls_intro"));
            }
            catch (Exception problem)
            {
                Debug.LogError("[Titan Mission] " + problem, this);
                loadingError = GameStrings.Get("shell.load_failed");
                Say(problem.Message);
                enabled = false; // Release partially acquired actor, world and input resources through OnDisable.
            }
        }

        private void ValidatePayload(MissionSession restored, WorldObjectChange[] changes, bool selectCandidate)
        {
            if (witnesses == null || witnesses.Length != tuning.witnesses.Length ||
                witnesses.Any(witness => !witness || restored.Fact(witness.Identity) == null) ||
                witnesses.Select(witness => witness.Identity).Distinct().Count() != witnesses.Length)
                throw new InvalidOperationException("Every authored witness route needs one unique scene witness view.");
            if (!field.Contains(restored.Data.player) || !field.WithinMission(restored.Data.titan) ||
                restored.Data.stage != MissionStage.Hub && restored.CurrentFlowStage == null && restored.Data.stage != MissionStage.Campaign)
                throw new InvalidDataException("Save does not belong to this v004 route slice.");
            var sandboxSave = restored.Data.sandbox;
            if (sandboxSave == null ||
                sandboxSave.EggOnGround && !field.Contains(sandboxSave.eggPosition) ||
                sandboxSave.portions.Any(portion => !field.Contains(portion.position)) ||
                sandboxSave.fireUntil > restored.Data.clock && !field.Contains(sandboxSave.firePosition) ||
                sandboxSave.titanHasDestination && !field.Contains(sandboxSave.titanDestination) ||
                !field.Contains(tuning.sandboxNest))
                throw new InvalidDataException("Sandbox placement is outside the field.");
            FoundationSnapshot snapshot = null;
            if (!string.IsNullOrEmpty(restored.Data.playerData))
            {
                try { snapshot = JsonUtility.FromJson<FoundationSnapshot>(restored.Data.playerData); }
                catch (ArgumentException error) { throw new InvalidDataException("Invalid mission inventory payload.", error); }
                if (snapshot != null && snapshot.schemaVersion > FoundationSnapshot.Version)
                    throw new NotSupportedException("Unsupported mission inventory version: " + snapshot.schemaVersion);
                if (snapshot == null || snapshot.schemaVersion != FoundationSnapshot.Version)
                    throw new InvalidDataException("Unknown or missing mission inventory version.");
            }
            snapshot = ReadSandboxFoundation(restored, snapshot);
            var restoredBag = new FoundationProgress(playerCatalog, RestoreBag(snapshot, restored.Data.player, log: false), snapshot,
                playerPrefab.BaseMeleeDamage, playerPrefab.BaseWalkSpeed);
            if (snapshot != null && (snapshot.cooldowns == null || Array.Exists(snapshot.cooldowns, value =>
                    value.ticks < 0 || string.IsNullOrEmpty(value.id))))
                throw new InvalidDataException("Invalid sandbox cooldown.");
            if (restored.Expedition != null)
            {
                var check = new ExpeditionSupplies(restoredBag, restored.Expedition, tuning.expedition, saddlebagGrid);
                int eggs = check.CountEverywhere(TitanSandbox.EggItemId);
                var eggCheckpoint = string.IsNullOrEmpty(restored.Data.agentData) ? null :
                    JsonUtility.FromJson<AgentMissionCheckpoint>(restored.Data.agentData)?.egg;
                if (eggCheckpoint != null && eggs != (sandboxSave.eggOwner == SandboxEggOwner.Player ? 1 : 0))
                    throw new InvalidDataException("The saved egg holder disagrees with inventory.");
                if (eggCheckpoint == null && sandboxSave.eggOwner == SandboxEggOwner.Player && eggs == 0)
                    sandboxSave.eggOwner = SandboxEggOwner.Nest;
            }
            sandbox.ValidateWorldChanges(changes);
            PrepareAgentCheckpoint(restored, restoredBag.Bag.Ledger, selectCandidate);
        }

        private PlayerInventory RestoreBag(FoundationSnapshot saved, Vector3 spawn, bool log)
        {
            if (saved?.containers == null) return PlayerInventory.Starter(playerCatalog, spawn);
            var bag = PlayerInventory.Restore(playerCatalog, saved.containers, out var report);
            if (log && !report.Clean)
                Debug.LogWarning($"[Titan Mission] Inventory restore dropped {report.Dropped.Count} unknown and displaced " +
                    $"{report.Displaced.Count} entries; displaced items are left on the ground.", this);
            foreach (var lost in report.Displaced) bag.SpillToGround(lost.itemId, lost.quantity, spawn, lost.state);
            return bag;
        }

        private void Update()
        {
            if (!ready) return;
            if (featureLab) labManaBefore = actor.Mana;
            var frame = controls.Read();
            if (recovering || TradeOpen || sandbox.Orb.Active || pause != null || panel != PlayerPanel.None || frame.Pause)
                ReadBurstInput(ref frame, false);
            SyncActingInput();
            TickFoundationView();
            if (ShellPaused && shellBack != null)
            {
                if (frame.Pause) shellBack();
                return;
            }
            if (sandbox.Orb.Active)
            {
                ReleaseQuickWheelLease();
                if (frame.Pause || commands.Pressed(MissionAction.Scout))
                {
                    sandbox.Orb.End();
                    Say(GameStrings.Get("notice.orb_returned"));
                }
                else
                {
                    var delta = modes.Route(frame.Pointer);
                    sandbox.Orb.Input(frame, delta.Delta, commands.OrbVertical);
                }
                actor.SuppressInput();
                AdvanceClock();
                return;
            }
            if (ReadSandboxDialogueInput(frame.Pause))
            {
                actor.SuppressInput();
                AdvanceClock();
                return;
            }
            if (TradeOpen)
            {
                ReleaseSandboxVerb(PhysicalReleaseCause.Interrupted);
                if (frame.Pause || commands.Pressed(MissionAction.Inventory) || commands.Pressed(MissionAction.Interact))
                    CloseAgentTrade();
                actor.SuppressInput();
                AdvanceClock();
                return;
            }
            if (commands.Pressed(MissionAction.Inventory))
                SetPanel(panel == PlayerPanel.Inventory ? PlayerPanel.None : PlayerPanel.Inventory);
            if (commands.PerformedControl(MissionAction.ActingPalette) is string actingControl)
                ToggleActing(actingControl);
            if (acting.PaletteOpen)
            {
                if (frame.Pause) CloseActing();
                actor.SuppressInput();
                AdvanceClock();
                return;
            }
            if (commands.Pressed(MissionAction.Map) &&
                (foundationView is not PlayerUiView mapUi || !mapUi.KnowledgeBlocksMapShortcuts))
                SetPanel(panel == PlayerPanel.WorldMap ? PlayerPanel.None : PlayerPanel.WorldMap);
            if (frame.Pause)
            {
                ReleaseSandboxVerb(PhysicalReleaseCause.Interrupted);
                ReleaseQuickWheelLease();
                if (panel != PlayerPanel.None)
                {
                    if (foundationView is not PlayerUiView playerUi ||
                        !playerUi.ConsumeKnowledgeCancel() && !playerUi.ConsumeInventoryCancel())
                        SetPanel(PlayerPanel.None);
                }
                else TogglePause();
                return;
            }
            if (commands.Pressed(MissionAction.Save)) Save();
            if (EggAttemptEnded)
            {
                ReleaseQuickWheelLease();
                actor.SuppressInput();
                return;
            }
            if (pause != null)
            {
                ReleaseQuickWheelLease();
                return;
            }
            ReadPhysicalInput(ref frame);
            bool wantQuickWheel = panel == PlayerPanel.None && !recovering && !actor.Interaction.IsCapturing &&
                commands.Held(MissionAction.QuickWheel);
            if (wantQuickWheel) quickWheelUi ??= modes.Acquire(InputMode.UI);
            else ReleaseQuickWheelLease();
            ReadExpeditionInput();
            int slot = commands.PressedHotbar();
            if (slot != 0) ActivateHotbar(slot);
            bool interact = ReadBurstInput(ref frame, !wantQuickWheel && panel == PlayerPanel.None && !recovering &&
                Session.Data.restUntil <= Session.Data.clock);
            if (CastModifierHeld) frame = frame.WithoutCastStart();
            ReadCastMethods();
            if (sandbox.Orb.Active)
            {
                ReleaseQuickWheelLease();
                sandbox.ReleaseMatter();
                AdvanceClock();
                return;
            }
            bool canControl = !wantQuickWheel && !frame.DrawPressed && !actor.Interaction.IsCapturing &&
                Session.Data.restUntil <= Session.Data.clock;
            sandbox.ReadMatter(canControl && commands.Pressed(MissionAction.ControlMatter), canControl && commands.Held(MissionAction.ControlMatter));
            if (!wantQuickWheel && !actor.Interaction.IsCapturing && Session.Data.restUntil <= Session.Data.clock)
            {
                if (commands.Pressed(MissionAction.PutFood)) sandbox.PlaceFood();
                if (commands.Pressed(MissionAction.PutWater)) sandbox.PlaceFood(1);
                if (commands.Pressed(MissionAction.DropSupplies)) sandbox.RiverJob?.Drop();
                if (commands.Pressed(MissionAction.PlaceEgg) && !PlaceCarriedAgent()) sandbox.PlaceEgg();
            }
            if (!wantQuickWheel && interact) Interact();
            if (!wantQuickWheel && commands.Pressed(MissionAction.Rest)) RequestRest();

            var state = Session.Data;
            if (state.restUntil > state.clock || recovering)
                actor.SuppressInput();
            else actor.ProcessInput(TravelInput(frame), Time.unscaledTimeAsDouble);

            AdvanceClock();
        }

        private void ReleaseQuickWheelLease()
        {
            if (quickWheelUi == null) return;
            quickWheelUi.Dispose();
            quickWheelUi = null;
        }

        private bool RequestRest()
        {
            if (!Ready || sandbox.Orb.Active || !actor.Motor.Grounded || Mounted || actor.Interaction.IsCapturing ||
                !field.AllowsPlayer(actor.transform.position) || field.InWetChannel(actor.transform.position) ||
                !Session.RestAt(actor.transform.position))
            {
                Say(GameStrings.Get("notice.rest_unsafe"));
                return false;
            }
            if (panel != PlayerPanel.None) SetPanel(PlayerPanel.None);
            return true;
        }

        private void AdvanceClock()
        {
            double previousTickTime = Session.Data.clock;
            // At most six ordinary ticks per rendered frame, even after a long Editor stall.
            AdvanceSimulation(Math.Min(Time.unscaledDeltaTime, .1f) * time.EffectiveScale);
            if (Session.Data.clock > previousTickTime && Session.Data.clock >= nextSave)
            {
                nextSave = Session.Data.clock + 60;
                Save(false);
            }
        }

        internal void AdvanceSimulation(double seconds)
        {
            if (EggAttemptEnded) return;
            clock.Accumulate(seconds);
            AccumulateRecoveryTime();
            while (!EggAttemptEnded && clock.TryStep()) Step();
        }

        internal float WarmthReferenceCelsius => playerCatalog.WarmthReferenceCelsius;

        private void Step()
        {
            const float dt = (float)SimulationClock.StepSeconds;
            var state = Session.Data;
            Session.Advance(dt);
            bool resting = state.restUntil > state.clock;
            if (resting && Vector3.Distance(actor.transform.position, state.titan) < tuning.safeDistance)
            {
                state.restUntil = state.clock;
                resting = false;
                Say(GameStrings.Get("notice.rest_interrupted_titan"));
            }
            float cold = field.Exposure(actor.transform.position);
            sandbox.Tick(clock, dt, sneaking);
            StepEggCondition();
            if (field.HasThermalCrossing) RecoverFromThaw(state);
            if (!recovering) vitals.Tick(dt, sandbox.WarmthStrength, cold, resting, inventory.Stats);
            StepRecovery(dt);
            ReadAnimationStance();
            punchCombat.BeginTick(AgentTick);
            actor.Step();
            StepSandboxBurst();
            StepCasting(dt);
            StepAgents(dt);
            StepSandboxMelee();
            StepSpatialLoops();
            MaintainAcoustics();
            StepTabby();
            StepScoutAnimation();
            AdvanceAnimation();
            ApplySandboxThreat();
            sandbox.Orb.Tick(dt);
            if (actor.transform.position.y < -4) Place(FieldStart);
            if (!EggAttemptEnded) CheckDeath();
            if (!EggAttemptEnded && Session.TickFlow(actor.transform.position))
            {
                titan.Strike.Cancel();
                Say(GameStrings.Get("notice.mission_recorded"));
                PublishFoundationView();
            }
            ApplyWorld();
            ObserveSandbox();
            if (terminalEggSavePending && Save(false)) terminalEggSavePending = false;
        }

        private void RecoverFromThaw(MissionSnapshot state)
        {
            Vector3 feet = actor.transform.position;
            if (!field.InWetChannel(feet))
            {
                if (field.HasFootSupport(feet)) dryPlayer = feet;
            }
            else if (!field.AllowsPlayer(feet) && field.World.IsReadyAt(feet))
            {
                Place(dryPlayer);
                Say(GameStrings.Get("notice.ice_melted_bank"));
            }
            if (!field.InWetChannel(state.titan))
            {
                if (field.World.IsReadyAt(state.titan)) dryTitan = state.titan;
            }
            else if (!field.AllowsTitan(state.titan) && field.World.IsReadyAt(state.titan))
                Session.SetTitan(dryTitan, false);
        }

        private void ApplyWorld()
        {
            if (backpackView) backpackView.SetWorn(inventory.Bag.WearingBackpack);
            var state = Session.Data;
            bool withEgg = Session.TryEggPosition(out var bait) && Session.ShowingField;
            switch (state.sandbox.eggOwner)
            {
                case SandboxEggOwner.TheBlue:
                    bait = titan.transform.TransformPoint(new Vector3(0, 3.4f, 2.55f));
                    withEgg = true;
                    break;
                case SandboxEggOwner.Nest:
                    bait = tuning.sandboxNest;
                    withEgg = true;
                    break;
            }
            egg.SetActive(withEgg);
            if (withEgg) egg.transform.position = bait + Vector3.up * .23f;
            titan.gameObject.SetActive(Session.ShowingField);
        }

        internal void Interact()
        {
            sandbox.Pickup();
        }

        private void OnAimedCastRejected(AbilityFailure failure) => Say(GameStrings.Get(failure switch
        {
            AbilityFailure.InsufficientMana => "notice.cast_insufficient_mana",
            AbilityFailure.Cooldown => "notice.cast_cooldown",
            AbilityFailure.SpawnBlocked => "notice.cast_spawn_blocked",
            AbilityFailure.Busy => "notice.cast_busy",
            _ => "notice.cast_invalid_direction"
        }));

        private void TogglePause()
        {
            if (pause == null)
            {
                sandbox.ReleaseMatter();
                actor.Interaction.Cancel();
                actor.SuppressInput();
                EndChannel();
                ui = modes.Acquire(InputMode.UI);
                pause = time.Acquire(0);
            }
            else { ui?.Dispose(); ui = null; pause.Dispose(); pause = null; }
        }

        internal bool IsPaused => pause != null;
        public bool CanEnter(Vector3 point) => field.AllowsPlayer(point);

        internal void Place(Vector3 point)
        {
            actor.InterruptActions();
            actor.Motor.Controller.enabled = false;
            actor.transform.position = point;
            actor.Motor.ResetVelocity();
            actor.Motor.Controller.enabled = true;
            view.BindTarget(actor.CameraAnchor, true);
        }

        private void OnMissionChanged(string message) => Say(message);
        private void Say(string value) { notice = value; messageUntil = Time.unscaledTimeAsDouble + 6; }

        internal bool Save(bool feedback = true)
        {
            if (!ready) return false;
            if (featureLab) return true;
            try
            {
                Session.Data.player = actor.transform.position;
                var stats = new FoundationSnapshot { schemaVersion = FoundationSnapshot.Version, mana = actor.Mana,
                    cooldowns = Array.Empty<FoundationCooldown>() };
                vitals.CaptureInto(stats);
                inventory.CaptureInto(stats);
                sandbox.CapturePlacedFood();
                var cooldowns = new System.Collections.Generic.List<(string SkillId, long ReadyTick)>();
                actor.Budget.CollectCooldowns(clock.Tick, cooldowns);
                stats.cooldowns = cooldowns.Select(value => new FoundationCooldown(value.SkillId, value.ReadyTick - clock.Tick)).ToArray();
                stats.hasWaypoint = waypoint.HasValue;
                stats.waypointUv = waypoint.GetValueOrDefault();
                Session.Data.playerData = JsonUtility.ToJson(stats);
                CaptureAgentCheckpoint();
                store.Save(Session, sandbox.CaptureWorldChanges(),
                    (candidate, changes) => ValidatePayload(candidate, changes, selectCandidate: false), attemptEggs?.Terminal);
                try { shellCheckpointSaved?.Invoke(Session.Data.stage.ToString(), sandbox.WorldHour, Session.Data.deaths); }
                catch (Exception problem) { Debug.LogWarning("[Titan save] Slot metadata: " + problem.Message, this); }
                if (feedback) Say(GameStrings.Get("notice.save_succeeded"));
                return true;
            }
            catch (Exception problem) { Say(GameStrings.Format("notice.save_failed", BindingDisplay(MissionAction.Save))); Debug.LogWarning("[Titan save] " + problem.Message, this); return false; }
        }

        private bool SaveBeforeQuit()
        {
            if (quitting) return field.World.OutstandingOperations == 0;
            if (!ready) return true;
            quitting = Save(false);
            if (!quitting) return false;
            ready = false;
            sandbox.Close();
            field.World.enabled = false;
            if (field.World.OutstandingOperations == 0) return true;
            StartCoroutine(QuitWhenWorldUnloads());
            return false;
        }

        private IEnumerator QuitWhenWorldUnloads()
        {
            while (field.World.OutstandingOperations != 0) yield return null;
            Application.Quit();
        }

        private void LateUpdate()
        {
            if (!ready || !actor) return;
            sandbox.PresentFire(view.Camera, Time.unscaledDeltaTime);
            PresentPlayerAnimationTargets();
            actor.Present();
            PresentScoutAnimation();
            PresentAgentHud();
        }
        private void OnDisable()
        {
            if (featureLab) Feedback.Received -= ReadLabFeedback;
            UnbindDialogue();
            CloseActing();
            UnbindSandboxAnimation();
            UnbindAgentRoutines();
            if (birdMaterial) Destroy(birdMaterial);
            if (titanPrototype) Destroy(titanPrototype);
            if (flareSurface) Destroy(flareSurface);
            information?.Close();
            CloseAgentTrade();
            awarenessHud?.Clear();
            DisableCastMethods();
            Application.wantsToQuit -= SaveBeforeQuit;
            if (titan) titan.Strike.Cancel();
            UnbindFoundationView();
            if (sandbox) sandbox.Close();
            if (Session != null) Session.Changed -= OnMissionChanged;
            UnbindWitnessPerception();
            if (actor)
            {
                actor.AimedCastRejected -= OnAimedCastRejected;
                actor.Dispose();
                Destroy(actor.gameObject);
            }
            if (field && field.World) field.World.enabled = false;
            containerMarkers?.Dispose(); containerMarkers = null;
            ReleaseQuickWheelLease();
            pause?.Dispose(); ui?.Dispose(); commands?.Dispose(); controls?.Dispose(); modes?.Dispose(); time?.Dispose(); store?.Dispose();
            ready = false;
        }
    }
}
