using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Actor;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Movement;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.Gameplay.Runtime.View;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.World.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace MochiGrove.PlayerFoundation.Runtime
{
    [DefaultExecutionOrder(-200)]
    public sealed class PlayerFoundationHost : MonoBehaviour, IPlayerFoundation, IMovementGate
    {
        [SerializeField] private FoundationCatalog catalog;
        [SerializeField] private WorldStreamer world;
        [SerializeField] private Transform spawn, actorRoot, projectiles, staging;
        [SerializeField] private GameplayActor playerPrefab;
        [SerializeField] private ThirdPersonView view;
        [SerializeField] private GameplayInputBindings gameplayBindings;
        [SerializeField] private InputActionAsset foundationBindings;
        [SerializeField] private InputSystemUIInputModule uiInput;
        [SerializeField] private GameObject uiPrefab;
        [SerializeField] private MonoBehaviour mapAdapter, avatarAdapter;
        [SerializeField] private FoundationAudioPresenter audioPresenter;
        [SerializeField] private FoundationFootstepVfx footstepVfx;
        [SerializeField] private FoundationZone[] zones;

        private readonly InputAction[] hotbarKeys = new InputAction[8];
        private readonly List<InputActionReference> uiReferences = new List<InputActionReference>();
        private readonly List<ItemView> itemViews = new List<ItemView>();
        private readonly List<EquipmentView> gearViews = new List<EquipmentView>();
        private readonly List<SpellView> spellViews = new List<SpellView>();
        private readonly List<HotbarView> hotbarViews = new List<HotbarView>();
        private Dictionary<string, MochiGrove.Gameplay.Runtime.Abilities.ProjectileSettings> spellSettings;
        private FoundationSaveStore store;
        private FoundationProgress progress;
        private FoundationVitals vitals;
        private GameplayActor actor;
        private GameplayInputSource controls;
        private TimeOverrideService time;
        private SimulationClock clock;
        private InputModeRouter modes;
        private TimeOverrideLease pauseLease;
        private InputModeLease uiLease;
        private InputActionAsset commands;
        private InputAction bagKey, gearKey, spellKey, mapKey, restKey, saveKey;
        private IPlayerFoundationView presenter;
        private IFoundationAvatarBridge avatar;
        private GameObject viewInstance;
        private FoundationItem pendingItem;
        private float actionRemaining, exposure;
        private bool ready, sleeping, sheltered, quitting, ownsWorld, startupFailed;
        private double nextViewAt;
        private string feedback = "";
        private Vector2? waypointUv;
        private PlayerPanel panel;
        private PlayerStats stats;
        private float baseAttack, baseWalkSpeed;
        private long lastSaveTick;
        private AbilityFailure lastCastFailure;

        public PlayerViewState State { get; private set; }
        public IPlayerMapSource Map => mapAdapter as IPlayerMapSource;
        public Texture EquipmentPreview => avatar?.Preview;
        public event Action Changed;
        public GameplayActor Actor => actor;
        public bool Ready => ready;
        public bool Saving => store != null && store.Dirty;
        internal bool StartupFailed => startupFailed;
        internal bool SaveFailed => store?.Error != null;
        internal FoundationAudioPresenter AudioPresenter => audioPresenter;
        internal FoundationFootstepVfx FootstepVfx => footstepVfx;
        internal WorldStreamer WorldForVerification => world;
        internal void ToggleStyleGuideForVerification() =>
            viewInstance.SendMessage("ToggleStyleGuide", SendMessageOptions.RequireReceiver);
        internal bool TryGroundForVerification(Vector3 position, out RaycastHit hit) => world.TryGetGround(position, out hit);
        public bool CanEnter(Vector3 point) => world && world.enabled && !world.IsTransitioning &&
            world.LastError == null && world.IsReadyAt(point);

        private void Start()
        {
            try
            {
                if (!catalog || !world || !spawn || !actorRoot || !projectiles || !staging || !playerPrefab ||
                    !view || !gameplayBindings || !foundationBindings || !uiInput || !uiPrefab || Map == null)
                    throw new InvalidOperationException("Player Foundation scene bindings are incomplete.");

                store = new FoundationSaveStore(SaveDirectory());
                var saved = store.Load();
                baseAttack = playerPrefab.BaseMeleeDamage;
                baseWalkSpeed = playerPrefab.BaseWalkSpeed;
                progress = new FoundationProgress(catalog, saved, baseAttack, baseWalkSpeed);
                vitals = new FoundationVitals(catalog, saved);
                waypointUv = saved != null && saved.hasWaypoint ? saved.waypointUv : null;
                spellSettings = new Dictionary<string, MochiGrove.Gameplay.Runtime.Abilities.ProjectileSettings>(StringComparer.Ordinal);
                foreach (var spell in progress.Spells.Values) spellSettings.Add(spell.Id, spell.Ability.Snapshot());

                clock = new SimulationClock();
                time = new TimeOverrideService(new UnityTimeBackend());
                modes = new InputModeRouter(new UnityCursorBackend());
                controls = new GameplayInputSource(gameplayBindings, modes);
                commands = Instantiate(foundationBindings);
                bagKey = commands.FindAction("Foundation/Inventory", true);
                gearKey = commands.FindAction("Foundation/Equipment", true);
                spellKey = commands.FindAction("Foundation/Spellbook", true);
                mapKey = commands.FindAction("Foundation/WorldMap", true);
                restKey = commands.FindAction("Foundation/Rest", true);
                saveKey = commands.FindAction("Foundation/Save", true);
                for (int i = 0; i < hotbarKeys.Length; i++) hotbarKeys[i] = commands.FindAction("Foundation/Slot" + (i + 1), true);
                commands.Enable();
                ConfigureUiInput();

                viewInstance = Instantiate(uiPrefab);
                foreach (var behaviour in viewInstance.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (!(behaviour is IPlayerFoundationView found)) continue;
                    if (presenter != null) throw new InvalidOperationException("Player UI has multiple gameplay adapters.");
                    presenter = found;
                }
                if (presenter == null) throw new InvalidOperationException("Player UI needs IPlayerFoundationView.");

                ownsWorld = true;
                world.SetFocus(spawn);
                world.enabled = true;
                view.BindTarget(spawn, true);
                Application.wantsToQuit += CanQuit;
                StartCoroutine(Spawn(saved));
            }
            catch (Exception exception) { Fail(exception); }
        }

        private IEnumerator Spawn(FoundationSnapshot saved)
        {
            double timeout = Time.realtimeSinceStartupAsDouble + 120;
            while (!CanEnter(spawn.position))
            {
                if (world.LastError != null || Time.realtimeSinceStartupAsDouble >= timeout)
                {
                    Fail(new InvalidOperationException(world.LastError ?? "Player spawn timed out."));
                    yield break;
                }
                yield return null;
            }

            try
            {
                if (!Physics.Raycast(spawn.position + Vector3.up * 1.5f, Vector3.down, out var ground,
                    4, ~0, QueryTriggerInteraction.Ignore))
                    throw new InvalidOperationException("Foundation spawn has no ground collider.");
                actor = Instantiate(playerPrefab, ground.point + Vector3.up * .03f, spawn.rotation, actorRoot);
                actor.Bind(new ActorServices(1, clock, time, modes, view, this, projectiles, staging));
                if (audioPresenter) audioPresenter.Bind(actor);
                if (footstepVfx) footstepVfx.Bind(actor);
                world.SetFocus(actor.transform);
                var receiver = actor.GetComponent<FoundationHealthReceiver>();
                if (!receiver) throw new InvalidOperationException("Foundation player prefab requires a health receiver.");
                receiver.Bind(vitals, progress);

                avatar = avatarAdapter as IFoundationAvatarBridge;
                avatar?.Bind(actor.ModelRoot, progress.Items);
                Recalculate();
                if (saved != null)
                {
                    actor.RestoreResources(saved.mana);
                    var ids = new HashSet<string>(StringComparer.Ordinal);
                    foreach (var cooldown in saved.cooldowns)
                    {
                        if (cooldown.id == null || !progress.Unlocked(cooldown.id) ||
                            !spellSettings.TryGetValue(cooldown.id, out var settings) || cooldown.ticks < 0 ||
                            cooldown.ticks > settings.CooldownTicks || !ids.Add(cooldown.id))
                            throw new InvalidDataException("Unknown or invalid cooldown in Foundation save.");
                        actor.RestoreCooldown(cooldown.id, cooldown.ticks);
                    }
                }
                SenseZone();
                ready = true;
                Publish();
                presenter.Bind(this);
            }
            catch (Exception exception) { Fail(exception); }
        }

        private void ConfigureUiInput()
        {
            uiInput.actionsAsset = controls.Actions;
            uiInput.point = UiRef("UI/Point");
            uiInput.leftClick = UiRef("UI/Click");
            uiInput.move = UiRef("UI/Navigate");
            uiInput.submit = UiRef("UI/Submit");
            uiInput.scrollWheel = UiRef("Foundation/Scroll", commands);
            uiInput.enabled = true;
        }

        private InputActionReference UiRef(string path, InputActionAsset asset = null)
        {
            var reference = InputActionReference.Create((asset ? asset : controls.Actions).FindAction(path, true));
            uiReferences.Add(reference);
            return reference;
        }

        private void Update()
        {
            store?.Poll();
            if (!ready) return;
            if (saveKey.WasPressedThisFrame()) Save();
            var input = controls.Read();
            if (input.Pause)
            {
                if (panel != PlayerPanel.None) SetPanel(PlayerPanel.None);
                else if (pendingItem || sleeping) CancelWorldAction();
                else SetPanel(PlayerPanel.Inventory);
                return;
            }
            if (bagKey.WasPressedThisFrame()) { Toggle(PlayerPanel.Inventory); return; }
            if (gearKey.WasPressedThisFrame()) { Toggle(PlayerPanel.Equipment); return; }
            if (spellKey.WasPressedThisFrame()) { Toggle(PlayerPanel.Spellbook); return; }
            if (mapKey.WasPressedThisFrame()) { Toggle(PlayerPanel.WorldMap); return; }

            if (panel == PlayerPanel.None)
            {
                for (int i = 0; i < hotbarKeys.Length; i++)
                    if (hotbarKeys[i].WasPressedThisFrame()) { ShowResult(ActivateHotbar(i + 1)); break; }
                if (restKey.WasPressedThisFrame()) ShowResult(TryRest());
                if ((pendingItem || sleeping) && (input.Move.sqrMagnitude > .01f || input.Jump || input.Attack || input.DrawPressed))
                    CancelWorldAction();
                if (pendingItem || sleeping || vitals.Health <= 0) actor.SuppressInput();
                else
                {
                    actor.ProcessInput(input, Time.unscaledTimeAsDouble);
                    var failure = actor.Interaction.LastFailure;
                    if (failure != lastCastFailure)
                    {
                        string previousFeedback = CastFailureFeedback(lastCastFailure);
                        lastCastFailure = failure;
                        string nextFeedback = CastFailureFeedback(failure);
                        if (nextFeedback != null || (previousFeedback != null && feedback == previousFeedback))
                        {
                            feedback = nextFeedback ?? "";
                            Publish();
                        }
                    }
                }
            }

            clock.Accumulate(Time.unscaledDeltaTime * time.EffectiveScale);
            while (clock.TryStep())
            {
                SenseZone();
                vitals.Tick((float)SimulationClock.StepSeconds, sheltered, exposure, sleeping, stats);
                StepWorldAction((float)SimulationClock.StepSeconds);
                if (CanEnter(actor.transform.position)) actor.Step();
                else actor.Motor.ResetVelocity();
            }

            if (clock.Tick - lastSaveTick >= 30 * SimulationClock.TicksPerSecond && store.Error == null)
                QueueSave();
            if (Time.unscaledTimeAsDouble >= nextViewAt)
            {
                nextViewAt = Time.unscaledTimeAsDouble + .10;
                Publish();
            }
        }

        private void LateUpdate() { if (ready) actor.Present(); }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && ready && panel == PlayerPanel.None && !Application.isBatchMode && VerifyDirectory() == null)
                SetPanel(PlayerPanel.Inventory, false);
        }

        private void SenseZone()
        {
            sheltered = false;
            exposure = 0;
            if (zones == null) return;
            var position = actor.transform.position + Vector3.up * .6f;
            foreach (var zone in zones)
            {
                if (!zone || !zone.Contains(position)) continue;
                sheltered |= zone.Shelter;
                exposure = Mathf.Max(exposure, zone.Exposure);
            }
            if (sheltered) exposure = 0;
        }

        private void StepWorldAction(float delta)
        {
            if (!pendingItem && !sleeping) return;
            if (sleeping && !sheltered) { CancelWorldAction(); return; }
            actionRemaining -= delta;
            if (actionRemaining > 0) return;
            if (pendingItem)
            {
                var used = pendingItem;
                pendingItem = null;
                if (progress.Consume(used.Id))
                {
                    vitals.Consume(used, stats);
                    feedback = "Used " + used.View(1).Name;
                    if (audioPresenter)
                        audioPresenter.PlayAtActor(used.Kind == ItemKind.Food ? FoundationAudioCue.Eat : FoundationAudioCue.Drink);
                }
            }
            else
            {
                sleeping = false;
                feedback = "Finished resting";
            }
            QueueSave();
            Publish();
        }

        private void CancelWorldAction()
        {
            pendingItem = null;
            sleeping = false;
            actionRemaining = 0;
            feedback = "Action cancelled";
            Publish();
        }

        private void Toggle(PlayerPanel selected) => SetPanel(panel == selected ? PlayerPanel.None : selected);

        public PlayerCommandResult SetPanel(PlayerPanel target) => SetPanel(target, true);

        private PlayerCommandResult SetPanel(PlayerPanel target, bool playSound)
        {
            if (!ready || !Enum.IsDefined(typeof(PlayerPanel), target)) return PlayerCommandResult.Invalid;
            if (panel == target) return PlayerCommandResult.Ok;
            if (target != PlayerPanel.None && panel == PlayerPanel.None)
            {
                actor.Interaction.Cancel();
                actor.SuppressInput();
                uiLease = modes.Acquire(InputMode.UI);
                pauseLease = time.Acquire(0);
            }
            PlayerPanel previous = panel;
            panel = target;
            if (previous == PlayerPanel.Equipment || panel == PlayerPanel.Equipment)
                avatar?.SetPreviewOpen(panel == PlayerPanel.Equipment);
            if (panel == PlayerPanel.None) ReleaseModal();
            if (audioPresenter) audioPresenter.PanelChanged(previous, panel, playSound);
            Publish();
            return PlayerCommandResult.Ok;
        }

        public PlayerCommandResult UseItem(string itemId)
        {
            if (!CanStartAction()) return PlayerCommandResult.Busy;
            if (itemId == null || !progress.Items.TryGetValue(itemId, out var item) ||
                (item.Kind != ItemKind.Food && item.Kind != ItemKind.Drink))
                return PlayerCommandResult.Invalid;
            if (progress.Count(itemId) == 0) return PlayerCommandResult.Missing;
            SetPanel(PlayerPanel.None);
            pendingItem = item;
            actionRemaining = item.Kind == ItemKind.Food ? catalog.FoodSeconds : catalog.DrinkSeconds;
            actor.Motor.ResetVelocity();
            actor.SuppressInput();
            feedback = (item.Kind == ItemKind.Food ? "Eating " : "Drinking ") + item.View(1).Name;
            Publish();
            return PlayerCommandResult.Ok;
        }

        public PlayerCommandResult TryRest()
        {
            if (!CanStartAction()) return PlayerCommandResult.Busy;
            SenseZone();
            if (!sheltered) return PlayerCommandResult.Unsafe;
            SetPanel(PlayerPanel.None);
            sleeping = true;
            actionRemaining = catalog.RestSeconds;
            actor.Motor.ResetVelocity();
            actor.SuppressInput();
            feedback = "Resting in shelter";
            Publish();
            return PlayerCommandResult.Ok;
        }

        private bool CanStartAction() => ready && !pendingItem && !sleeping && vitals.Health > 0 &&
            actor.CurrentAction == ActionKind.None && actor.Motor.Grounded;

        public PlayerCommandResult Equip(string itemId)
        {
            if (!ready || pendingItem || sleeping) return PlayerCommandResult.Busy;
            bool changed = itemId != null && progress.Items.TryGetValue(itemId, out var item) &&
                progress.Equipped(item.Slot) != itemId;
            var result = progress.Equip(itemId);
            if (result == PlayerCommandResult.Ok)
            {
                if (changed && audioPresenter) audioPresenter.PlayUi(FoundationAudioCue.Equip);
                Recalculate(); ChangedProgress("Equipped");
            }
            return result;
        }

        public PlayerCommandResult Unequip(EquipmentSlot slot)
        {
            if (!ready || pendingItem || sleeping) return PlayerCommandResult.Busy;
            var result = progress.Unequip(slot);
            if (result == PlayerCommandResult.Ok)
            {
                if (audioPresenter) audioPresenter.PlayUi(FoundationAudioCue.Equip);
                Recalculate(); ChangedProgress("Unequipped");
            }
            return result;
        }

        public PlayerStats PreviewEquipment(string itemId) => progress?.Preview(itemId) ?? default;

        public PlayerCommandResult UnlockSpell(string spellId)
        {
            if (!ready) return PlayerCommandResult.Busy;
            bool wasUnlocked = progress.Unlocked(spellId);
            var result = progress.Unlock(spellId);
            if (result == PlayerCommandResult.Ok)
            {
                if (!wasUnlocked && audioPresenter) audioPresenter.PlayUi(FoundationAudioCue.Confirm);
                ChangedProgress("Spell unlocked");
            }
            return result;
        }

        public PlayerCommandResult AssignHotbar(int slot, HotbarKind kind, string id)
        {
            if (!ready) return PlayerCommandResult.Busy;
            var previous = slot >= 1 && slot <= hotbarKeys.Length ? progress.Binding(slot) : default;
            var result = progress.Assign(slot, kind, id);
            if (result == PlayerCommandResult.Ok)
            {
                var assigned = progress.Binding(slot);
                if ((assigned.kind != previous.kind || assigned.id != previous.id) && audioPresenter)
                    audioPresenter.PlayUi(FoundationAudioCue.Confirm);
                ChangedProgress("Assigned slot " + slot);
            }
            return result;
        }

        public PlayerCommandResult ActivateHotbar(int slot)
        {
            if (!ready || slot < 1 || slot > 8) return PlayerCommandResult.Invalid;
            if (actor.Interaction.IsCapturing) return PlayerCommandResult.Busy;
            progress.SelectSlot(slot);
            var binding = progress.Binding(slot);
            if (binding.kind == HotbarKind.Item) return UseItem(binding.id);
            ApplyLoadout();
            ChangedProgress(binding.kind == HotbarKind.Spell ? progress.Spells[binding.id].DisplayName : "Empty slot");
            return PlayerCommandResult.Ok;
        }

        public PlayerCommandResult SetWaypoint(Vector2 uv)
        {
            if (!ready || !float.IsFinite(uv.x) || !float.IsFinite(uv.y) || uv.x < 0 || uv.x > 1 || uv.y < 0 || uv.y > 1)
                return PlayerCommandResult.Invalid;
            Vector3 point = Map.UvToWorld(uv, 0);
            if (!world.Definition.TryGetCell(point, out _)) return PlayerCommandResult.Invalid;
            if (waypointUv != uv && audioPresenter) audioPresenter.PlayUi(FoundationAudioCue.Confirm);
            waypointUv = uv;
            ChangedProgress("Waypoint set");
            return PlayerCommandResult.Ok;
        }

        public PlayerCommandResult ClearWaypoint()
        {
            if (!ready) return PlayerCommandResult.Busy;
            if (waypointUv.HasValue && audioPresenter) audioPresenter.PlayUi(FoundationAudioCue.Confirm);
            waypointUv = null;
            ChangedProgress("Waypoint cleared");
            return PlayerCommandResult.Ok;
        }

        public void RotateEquipmentPreview(float degrees)
        { if (panel == PlayerPanel.Equipment && float.IsFinite(degrees)) avatar?.Rotate(degrees); }
        public void SetEquipmentPreviewZoom(float scale)
        { if (panel == PlayerPanel.Equipment && float.IsFinite(scale)) avatar?.Zoom(scale); }
        public void ResetEquipmentPreview() { if (panel == PlayerPanel.Equipment) avatar?.ResetView(); }

        public PlayerCommandResult Save()
        {
            if (!ready) return PlayerCommandResult.Busy;
            QueueSave(true);
            feedback = "Saving...";
            Publish();
            return PlayerCommandResult.Ok;
        }

        private void Recalculate()
        {
            stats = progress.Stats;
            vitals.ClampHealth(stats.MaxHealth);
            ApplyLoadout();
            BuildEquipment();
            avatar?.Apply(gearViews.ToArray());
        }

        private void ApplyLoadout() =>
            actor.ConfigureLoadout(progress.Spells[progress.ActiveSpell].Ability, stats.MaxMana,
                stats.MoveSpeed / baseWalkSpeed, stats.Attack - baseAttack);

        private void BuildEquipment()
        {
            gearViews.Clear();
            for (int index = (int)EquipmentSlot.Head; index <= (int)EquipmentSlot.Accessory; ++index)
            {
                var slot = (EquipmentSlot)index;
                string itemId = progress.Equipped(slot);
                gearViews.Add(new EquipmentView(slot, itemId != null ? progress.Items[itemId].View(1) : default));
            }
        }

        private void ChangedProgress(string message)
        {
            feedback = message;
            QueueSave();
            Publish();
        }

        private void QueueSave(bool retry = false)
        {
            if (!ready || startupFailed) return;
            var snapshot = new FoundationSnapshot
            {
                schemaVersion = FoundationSnapshot.Version, mana = actor.Mana,
                hasWaypoint = waypointUv.HasValue, waypointUv = waypointUv.GetValueOrDefault()
            };
            vitals.CaptureInto(snapshot);
            progress.CaptureInto(snapshot);
            var cooldowns = new List<FoundationCooldown>();
            foreach (string id in progress.Spells.Keys)
            {
                long remaining = actor.RemainingCooldownTicks(id);
                if (remaining > 0) cooldowns.Add(new FoundationCooldown(id, remaining));
            }
            snapshot.cooldowns = cooldowns.ToArray();
            store.Queue(snapshot, retry);
            lastSaveTick = clock.Tick;
        }

        private void Publish()
        {
            itemViews.Clear();
            foreach (var item in progress.Inventory) itemViews.Add(progress.Items[item.Key].View(item.Value));
            BuildEquipment();
            spellViews.Clear();
            foreach (var spell in progress.Spells.Values)
            {
                var settings = spellSettings[spell.Id];
                spellViews.Add(new SpellView(spell.Id, spell.DisplayName, spell.Description, spell.Icon,
                    progress.Unlocked(spell.Id), settings.ManaCost, Cooldown(spell.Id),
                    (float)(settings.CooldownTicks * SimulationClock.StepSeconds), spell.UnlockCost, spell.PrerequisiteId));
            }
            hotbarViews.Clear();
            for (int i = 1; i <= 8; ++i)
            {
                var binding = progress.Binding(i);
                switch (binding.kind)
                {
                    case HotbarKind.Item:
                        var item = progress.Items[binding.id].View(progress.Count(binding.id));
                        hotbarViews.Add(new HotbarView(i, binding.kind, binding.id, item.Name, item.Icon, item.Quantity, 0));
                        break;
                    case HotbarKind.Spell:
                        var spell = progress.Spells[binding.id];
                        hotbarViews.Add(new HotbarView(i, binding.kind, binding.id, spell.DisplayName, spell.Icon, 0, Cooldown(binding.id)));
                        break;
                    default:
                        hotbarViews.Add(new HotbarView(i, HotbarKind.Empty, null, null, null, 0, 0));
                        break;
                }
            }
            string status = store.Error != null ? "Save failed · F5 to retry" : feedback == "Saving..." && !store.Dirty ? "Saved" : feedback;
            State = new PlayerViewState(vitals.Health, stats.MaxHealth, actor.Mana, stats.MaxMana,
                vitals.Hunger, vitals.Thirst, vitals.Warmth, vitals.Rest, vitals.Seconds,
                actor.transform.position, actor.transform.eulerAngles.y, panel, progress.SelectedSlot,
                sheltered, sleeping, status, stats, itemViews.ToArray(), gearViews.ToArray(), spellViews.ToArray(),
                hotbarViews.ToArray(), exposure, waypointUv.HasValue ? Map.UvToWorld(waypointUv.Value, 0) : null);
            Changed?.Invoke();
        }

        private float Cooldown(string id) => (float)(actor.RemainingCooldownTicks(id) * SimulationClock.StepSeconds);

        private static string CastFailureFeedback(AbilityFailure failure) => failure switch
        {
            AbilityFailure.None or AbilityFailure.Cancelled => null,
            AbilityFailure.Cooldown => "Spell on cooldown",
            AbilityFailure.InsufficientMana => "Insufficient mana",
            _ => "Cannot cast spell"
        };

        private void ShowResult(PlayerCommandResult result)
        {
            if (result == PlayerCommandResult.Ok) return;
            feedback = result == PlayerCommandResult.Unsafe ? "Shelter required to rest" :
                result == PlayerCommandResult.Missing ? "Missing item" :
                result == PlayerCommandResult.Locked ? "Unlock required first" : "Action unavailable";
            Publish();
        }

        private void ReleaseModal()
        {
            uiLease?.Dispose();
            pauseLease?.Dispose();
            uiLease = null;
            pauseLease = null;
            actor?.SuppressInput();
        }

        private static string SaveDirectory() => VerifyDirectory() ??
            Path.Combine(Application.persistentDataPath, "MochiGrove", "PlayerFoundation-v1");

        internal static string VerifyDirectory()
        {
            if (!Debug.isDebugBuild || Array.IndexOf(System.Environment.GetCommandLineArgs(), "-foundationVerify") < 0)
                return null;
            string path = System.Environment.GetEnvironmentVariable("MOCHI_FOUNDATION_VERIFY_DIR");
            if (string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path))
                throw new InvalidOperationException("Foundation verification requires an absolute path.");
            return path;
        }

        internal void ScopeDevices(InputDevice keyboard, InputDevice mouse)
        {
            controls.Actions.devices = new[] { keyboard, mouse };
            commands.devices = new[] { keyboard, mouse };
        }

        private void Fail(Exception exception)
        {
            startupFailed = true;
            ready = false;
            Debug.LogError("[Player Foundation] " + exception, this);
        }

        private bool CanQuit()
        {
            if (quitting) return !world || world.OutstandingOperations == 0;
            if (ready)
            {
                QueueSave();
                store.Drain();
                if (store.Dirty) { Publish(); return false; }
            }
            quitting = true;
            ready = false;
            if (!ownsWorld || !world) return true;
            actor?.Interaction.Cancel();
            world.enabled = false;
            if (world.OutstandingOperations == 0) return true;
            StartCoroutine(QuitAfterStreaming());
            return false;
        }

        private IEnumerator QuitAfterStreaming()
        {
            while (world && world.OutstandingOperations > 0) yield return null;
            Application.Quit();
        }

        private void OnDisable()
        {
            ready = false;
            StopAllCoroutines();
            Application.wantsToQuit -= CanQuit;
            presenter?.Unbind();
            avatar?.Unbind();
            if (audioPresenter) audioPresenter.Unbind();
            if (footstepVfx) footstepVfx.Unbind();
            if (viewInstance) Destroy(viewInstance);
            if (actor) { actor.Dispose(); Destroy(actor.gameObject); }
            if (ownsWorld && world) world.enabled = false;
            if (uiInput) uiInput.enabled = false;
            foreach (var reference in uiReferences) Destroy(reference);
            uiReferences.Clear();
            if (commands) { commands.Disable(); Destroy(commands); }
            ReleaseModal();
            controls?.Dispose();
            modes?.Dispose();
            time?.Dispose();
            store?.Dispose();
        }
    }
}
