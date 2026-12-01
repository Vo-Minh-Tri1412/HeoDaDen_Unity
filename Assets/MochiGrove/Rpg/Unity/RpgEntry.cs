using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using MochiGrove.Gameplay.Runtime.Actor;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Movement;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.Gameplay.Runtime.View;
using MochiGrove.Rpg.Runtime;
using MochiGrove.World.Runtime;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MochiGrove.Rpg.Unity
{
    [DefaultExecutionOrder(-200)]
    public sealed class RpgEntry : MonoBehaviour, IMovementGate
    {
        [SerializeField] private ItemCatalog itemCatalog;
        [SerializeField, Range(1, 120)] private int capacity = 20;
        [SerializeField, Min(0.1f)] private float reach = 2.5f;
        [SerializeField] private WorldStreamer world;
        [SerializeField] private Transform spawn, actorRoot, projectiles, staging;
        [SerializeField] private GameplayActor playerPrefab;
        [SerializeField] private ThirdPersonView view;
        [SerializeField] private GameplayInputBindings gameplayBindings;
        [SerializeField] private InputActionAsset rpgBindings;
        [SerializeField] private InventoryPresenter inventory;
        [SerializeField] private InputSystemUIInputModule uiInput;
        [SerializeField] private Text prompt, saveStatus;
        [SerializeField] private Button close, retry, quit;
        [SerializeField] private QuestDialoguePresenter conversation;
        [SerializeField] private Button leaveConversation;
        [SerializeField] private Text questTracker;

        private readonly HashSet<string> pickupIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<ItemPickup> pickups = new List<ItemPickup>();
        private readonly List<NpcQuestGiver> npcs = new List<NpcQuestGiver>();
        private readonly List<WorldCellNotification> initialCells = new List<WorldCellNotification>();
        private readonly List<InputActionReference> uiReferences = new List<InputActionReference>();
        private static readonly ProfilerMarker CollectMarker = new ProfilerMarker("MochiGrove.Rpg.Collect");
        private static readonly ProfilerMarker OpenMarker = new ProfilerMarker("MochiGrove.Rpg.OpenInventory");
        private IReadOnlyDictionary<string, ItemDefinition> catalog;
        private PlayerProfile profile;
        private ProfileSaveQueue saves;
        private GameplayActor actor;
        private GameplayInputSource controls;
        private SimulationClock clock;
        private InputModeRouter modes;
        private TimeOverrideService timeService;
        private InputModeLease uiLease;
        private TimeOverrideLease pauseLease;
        private InputActionAsset commands;
        private InputAction interact, toggleInventory;
        private ItemPickup target;
        private string pickupPrompt;
        private NpcQuestGiver talkTarget, talkingTo;
        private bool ready, failed, recovered, ownsWorld, quitting;
        private string feedback;
        private double feedbackUntil;

        public PlayerProfile Profile => profile;
        public GameplayActor Actor => actor;
        public bool Ready => ready;
        public bool Saving => saves != null && saves.Dirty;
        public bool InventoryOpen => inventory.isActiveAndEnabled;
        public bool ConversationOpen => conversation && conversation.isActiveAndEnabled;
        public WorldStreamer World => world;
        public bool CanEnter(Vector3 point) => world && world.enabled && !world.IsTransitioning && world.LastError == null && world.IsReadyAt(point);

        public void ValidateContent()
        {
            var items = itemCatalog.BuildIndex();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var questAssets = new Dictionary<string, DeliveryQuest>(StringComparer.Ordinal);
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                foreach (var pickup in root.GetComponentsInChildren<ItemPickup>(true))
                    ValidatePickup(pickup, items, ids);
                foreach (var npc in root.GetComponentsInChildren<NpcQuestGiver>(true))
                {
                    ValidateNpc(npc, items);
                    if (questAssets.TryGetValue(npc.Quest.Id, out var prior) && prior != npc.Quest)
                        throw new InvalidDataException("Duplicate quest ID: " + npc.Quest.Id);
                    questAssets[npc.Quest.Id] = npc.Quest;
                }
            }
            if (capacity < 1 || capacity > 120 || !float.IsFinite(reach) || reach <= 0)
                throw new InvalidOperationException("Invalid RPG capacity or reach.");
        }

        private void Start()
        {
            try
            {
                ValidateContent();
                catalog = itemCatalog.BuildIndex();
                string directory = Path.Combine(Application.persistentDataPath, "MochiGrove", "RpgMeadow-v1");
                // The verified development build uses a disposable profile, independent of the player's slot.
                string verificationDirectory = RpgVerification.SaveDirectory();
                if (verificationDirectory != null) directory = verificationDirectory;
                var store = new JsonProfileStore(directory);
                saves = new ProfileSaveQueue(store);
                profile = new PlayerProfile(catalog, capacity, store.Load());
                recovered = store.RecoveredBackup;
                profile.Changed += ProgressChanged;
                foreach (var root in gameObject.scene.GetRootGameObjects()) Register(root);

                clock = new SimulationClock();
                timeService = new TimeOverrideService(new UnityTimeBackend());
                modes = new InputModeRouter(new UnityCursorBackend());
                controls = new GameplayInputSource(gameplayBindings, modes);
                commands = Instantiate(rpgBindings);
                interact = commands.FindAction("Rpg/Interact", true);
                toggleInventory = commands.FindAction("Rpg/Inventory", true);
                commands.Enable();

                uiInput.actionsAsset = controls.Actions;
                uiInput.point = UiReference("UI/Point");
                uiInput.leftClick = UiReference("UI/Click");
                uiInput.move = UiReference("UI/Navigate");
                uiInput.submit = UiReference("UI/Submit");
                uiInput.scrollWheel = UiReference("Rpg/Scroll", commands);
                uiInput.enabled = true;
                close.onClick.AddListener(CloseInventory);
                retry.onClick.AddListener(RetrySave);
                quit.onClick.AddListener(Quit);
                if (leaveConversation) leaveConversation.onClick.AddListener(CloseConversation);
                Application.wantsToQuit += CanQuit;
                ownsWorld = true;
                world.CellReady += RegisterCell;
                world.CellUnloading += UnregisterCell;
                world.SetFocus(spawn);
                world.enabled = true;
                world.CopyReadyCells(initialCells);
                foreach (var cell in initialCells) RegisterCell(cell);
                initialCells.Clear();
                view.BindTarget(spawn, true);
                StartCoroutine(SpawnWhenReady());
            }
            catch (Exception error) { Fail(error); }
        }

        private IEnumerator SpawnWhenReady()
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 120;
            while (!CanEnter(spawn.position))
            {
                if (world.LastError != null || Time.realtimeSinceStartupAsDouble > deadline)
                {
                    Fail(new InvalidOperationException(world.LastError ?? "Terrain readiness timed out."));
                    yield break;
                }
                yield return null;
            }
            if (failed) yield break;
            if (!Physics.Raycast(spawn.position + Vector3.up * 1.5f, Vector3.down, out var ground, 4, ~0, QueryTriggerInteraction.Ignore))
            {
                Fail(new InvalidOperationException("The RPG spawn needs a floor collider."));
                yield break;
            }
            try
            {
                actor = Instantiate(playerPrefab, ground.point + Vector3.up * 0.03f, spawn.rotation, actorRoot);
                actor.Bind(new ActorServices(1, clock, timeService, modes, view, this, projectiles, staging));
                world.SetFocus(actor.transform);
                ready = true;
                RefreshQuestTracker();
            }
            catch (Exception error) { Fail(error); }
        }

        private void Update()
        {
            saves?.Poll();
            if (failed) return;
            RefreshSaveStatus();
            if (!ready) return;
            var frame = controls.Read();
            if (ConversationOpen)
            {
                if (frame.Pause || !talkingTo || !talkingTo.isActiveAndEnabled) CloseConversation();
                else if (interact.WasPressedThisFrame()) conversation.Advance();
                return;
            }
            bool switched = toggleInventory.WasPressedThisFrame() || frame.Pause;
            if (switched)
            {
                if (InventoryOpen) CloseInventory();
                else OpenInventory();
            }
            if (InventoryOpen || switched) return;

            var nearest = NearestPickup();
            var nearestNpc = NearestNpc(nearest);
            if (nearestNpc != talkTarget || nearest != target)
            {
                target = nearest;
                talkTarget = nearestNpc;
                pickupPrompt = talkTarget ? "E · Nói chuyện với " + talkTarget.Dialogue.Speaker :
                    target ? "E · Nhận " + target.Item.DisplayName : null;
            }
            string message = Time.unscaledTimeAsDouble < feedbackUntil ? feedback :
                pickupPrompt ?? "I · Túi đồ";
            if (prompt.text != message) prompt.text = message;
            if (modes.Mode == InputMode.Camera && interact.WasPressedThisFrame())
            {
                if (talkTarget)
                {
                    OpenConversation(talkTarget);
                    return;
                }
                if (target)
                {
                    using var marker = CollectMarker.Auto();
                    var outcome = target.Collect(profile);
                    feedback = outcome == GrantResult.Granted ? "Đã nhận " + target.Item.DisplayName :
                        outcome == GrantResult.InventoryFull ? "Túi đồ đã đầy" : "Không thể nhận vật phẩm";
                    feedbackUntil = Time.unscaledTimeAsDouble + 2;
                }
            }
            actor.ProcessInput(frame, Time.unscaledTimeAsDouble);
            clock.Accumulate(Time.unscaledDeltaTime * timeService.EffectiveScale);
            while (clock.TryStep()) if (CanEnter(actor.transform.position)) actor.Step();
        }

        private void LateUpdate() { if (ready) actor.Present(); }
        private void OnApplicationFocus(bool focused)
        {
            if (!focused && ready && !InventoryOpen && !ConversationOpen && !Application.isBatchMode && RpgVerification.SaveDirectory() == null)
                OpenInventory();
        }

        public void OpenInventory()
        {
            if (!ready || InventoryOpen || ConversationOpen) return;
            using var marker = OpenMarker.Auto();
            AcquireModal();
            inventory.Open(profile, catalog, capacity);
            prompt.text = string.Empty;
        }

        public void CloseInventory()
        {
            inventory.Close();
            if (!ConversationOpen) ReleaseModal();
        }

        private void OpenConversation(NpcQuestGiver npc)
        {
            if (!conversation) return;
            AcquireModal();
            talkingTo = npc;
            conversation.Open(profile, npc);
            prompt.text = string.Empty;
        }

        private void CloseConversation()
        {
            if (!ConversationOpen) return;
            conversation.Close();
            talkingTo = null;
            ReleaseModal();
        }

        private void AcquireModal()
        {
            actor.Interaction.Cancel();
            uiLease = modes.Acquire(InputMode.UI);
            pauseLease = timeService.Acquire(0);
        }

        private void ReleaseModal()
        {
            uiLease?.Dispose();
            pauseLease?.Dispose();
            uiLease = null;
            pauseLease = null;
        }

        private NpcQuestGiver NearestNpc(ItemPickup nearestPickup)
        {
            Vector3 origin = actor.transform.position + Vector3.up;
            float nearest = nearestPickup ? (nearestPickup.transform.position - origin).sqrMagnitude : reach * reach;
            NpcQuestGiver selected = null;
            foreach (var npc in npcs)
            {
                if (!npc || !npc.isActiveAndEnabled) continue;
                Vector3 delta = npc.ConversationPoint.position - origin;
                if (delta.sqrMagnitude > nearest ||
                    Physics.Raycast(origin, delta.normalized, Mathf.Max(0, delta.magnitude - 0.03f), ~0, QueryTriggerInteraction.Ignore))
                    continue;
                nearest = delta.sqrMagnitude;
                selected = npc;
            }
            return selected;
        }

        private ItemPickup NearestPickup()
        {
            ItemPickup selected = null;
            float nearest = reach * reach;
            Vector3 origin = actor.transform.position + Vector3.up;
            foreach (var pickup in pickups)
            {
                if (!pickup || !pickup.isActiveAndEnabled || profile.HasCollected(pickup.SourceId)) continue;
                Vector3 delta = pickup.transform.position - origin;
                float distance = delta.sqrMagnitude;
                if (distance > nearest || (selected && distance == nearest &&
                    string.CompareOrdinal(pickup.SourceId, selected.SourceId) >= 0)) continue;
                // The player capsule contains the ray origin. Ignore triggers such as pickup volumes.
                if (Physics.Raycast(origin, delta.normalized, Mathf.Max(0, delta.magnitude - 0.03f), ~0, QueryTriggerInteraction.Ignore)) continue;
                selected = pickup;
                nearest = distance;
            }
            return selected;
        }

        private void ProgressChanged()
        {
            recovered = false;
            saves.Enqueue(profile.Capture());
            foreach (var pickup in pickups) if (pickup) pickup.Refresh(profile);
            RefreshQuestTracker();
        }

        private void RefreshQuestTracker()
        {
            if (!questTracker) return;
            var output = new System.Text.StringBuilder();
            var displayed = new HashSet<string>(StringComparer.Ordinal);
            foreach (var npc in npcs)
            {
                if (!npc || !displayed.Add(npc.Quest.Id)) continue;
                var state = profile.GetQuestState(npc.Quest.Id);
                if (state == QuestState.NotStarted) continue;
                if (output.Length > 0) output.AppendLine();
                output.Append(npc.Quest.Title).Append(" · ");
                output.Append(state == QuestState.Completed ? "Đã hoàn thành" : npc.Quest.Objective);
            }
            questTracker.text = output.ToString();
        }

        private void RefreshSaveStatus()
        {
            if (saves == null) return;
            string message = saves.Error != null ? "Chưa lưu · Mở túi và chọn Thử lưu lại" :
                saves.Dirty ? "Đang lưu…" : recovered ? "Đã nạp bản lưu dự phòng" : "Tự động lưu";
            if (saveStatus.text != message) saveStatus.text = message;
            retry.interactable = saves.Error != null;
        }

        private void RetrySave() { saves?.Retry(); }
        internal void ScopeVerificationInput(InputDevice keyboard, InputDevice mouse)
        {
            controls.Actions.devices = new[] { keyboard, mouse };
            commands.devices = new[] { keyboard, mouse };
        }
        private void Quit() => Application.Quit();
        private bool CanQuit()
        {
            saves?.Drain();
            if (saves != null && saves.Dirty)
            {
                CloseConversation();
                OpenInventory();
                RefreshSaveStatus();
                return false;
            }
            if (!ownsWorld || !world) return true;
            if (quitting) return world.OutstandingOperations == 0;

            quitting = true;
            ready = false;
            if (actor) actor.Interaction.Cancel();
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

        private void Register(GameObject root)
        {
            foreach (var pickup in root.GetComponentsInChildren<ItemPickup>(true))
            {
                ValidatePickup(pickup, catalog, pickupIds);
                pickups.Add(pickup);
                pickup.Refresh(profile);
            }
            foreach (var npc in root.GetComponentsInChildren<NpcQuestGiver>(true))
            {
                ValidateNpc(npc, catalog);
                foreach (var registered in npcs)
                    if (registered && registered.Quest.Id == npc.Quest.Id && registered.Quest != npc.Quest)
                        throw new InvalidDataException("Duplicate quest ID: " + npc.Quest.Id);
                npcs.Add(npc);
            }
        }

        private void RegisterCell(WorldCellNotification cell)
        {
            if (failed) return;
            try
            {
                foreach (var root in cell.Cell.gameObject.scene.GetRootGameObjects()) Register(root);
                if (ready) RefreshQuestTracker();
            }
            catch (Exception error) { Fail(error); }
        }

        private void UnregisterCell(WorldCellNotification cell)
        {
            var scene = cell.Cell.gameObject.scene;
            if (talkingTo && talkingTo.gameObject.scene == scene) CloseConversation();
            npcs.RemoveAll(npc => !npc || npc.gameObject.scene == scene);
            for (int i = pickups.Count - 1; i >= 0; i--)
            {
                var pickup = pickups[i];
                if (!pickup) { pickups.RemoveAt(i); continue; }
                if (pickup.gameObject.scene != scene) continue;
                pickupIds.Remove(pickup.SourceId);
                pickups.RemoveAt(i);
            }
            if (ready) RefreshQuestTracker();
        }

        private void ValidateNpc(NpcQuestGiver npc, IReadOnlyDictionary<string, ItemDefinition> items)
        {
            var quest = npc.Quest;
            if (!conversation || !leaveConversation || !npc.ConversationPoint || !npc.Dialogue || !npc.Dialogue.IsConfigured ||
                !quest || string.IsNullOrWhiteSpace(quest.Id) || quest.Id.Trim() != quest.Id ||
                string.IsNullOrWhiteSpace(quest.Title) || string.IsNullOrWhiteSpace(quest.Objective) ||
                !quest.RequiredItem || quest.Quantity < 1 || !items.TryGetValue(quest.RequiredItem.Id, out var item) ||
                item != quest.RequiredItem)
                throw new InvalidDataException("Invalid NPC dialogue or delivery quest: " + npc.name);
        }

        private static void ValidatePickup(ItemPickup pickup, IReadOnlyDictionary<string, ItemDefinition> items, HashSet<string> ids)
        {
            if (string.IsNullOrWhiteSpace(pickup.SourceId) || pickup.SourceId.Trim() != pickup.SourceId ||
                !pickup.Item || pickup.Quantity < 1 || !pickup.Presentation || pickup.Presentation == pickup.gameObject ||
                !pickup.Presentation.transform.IsChildOf(pickup.transform) ||
                !items.TryGetValue(pickup.Item.Id, out var item) || item != pickup.Item)
                throw new InvalidDataException("Invalid pickup configuration: " + pickup.name);
            if (!ids.Add(pickup.SourceId)) throw new InvalidDataException("Duplicate pickup source: " + pickup.SourceId);
        }

        private InputActionReference UiReference(string path, InputActionAsset asset = null)
        {
            var reference = InputActionReference.Create((asset ?? controls.Actions).FindAction(path, true));
            uiReferences.Add(reference);
            return reference;
        }

        private void Fail(Exception error)
        {
            ready = false;
            failed = true;
            CloseConversation();
            if (actor) actor.Interaction.Cancel();
            uiLease ??= modes?.Acquire(InputMode.UI);
            pauseLease ??= timeService?.Acquire(0);
            saveStatus.text = "RPG chưa sẵn sàng · " + error.Message;
            prompt.text = "Đóng cửa sổ game để thoát.";
            Debug.LogError("[RPG] " + error, this);
        }

        private void OnDisable()
        {
            ready = false;
            StopAllCoroutines();
            Application.wantsToQuit -= CanQuit;
            if (profile != null) profile.Changed -= ProgressChanged;
            if (actor) { actor.Dispose(); Destroy(actor.gameObject); }
            if (ownsWorld && world)
            {
                world.CellReady -= RegisterCell;
                world.CellUnloading -= UnregisterCell;
                world.enabled = false;
            }
            if (close) close.onClick.RemoveListener(CloseInventory);
            if (retry) retry.onClick.RemoveListener(RetrySave);
            if (quit) quit.onClick.RemoveListener(Quit);
            if (leaveConversation) leaveConversation.onClick.RemoveListener(CloseConversation);
            CloseConversation();
            if (inventory) CloseInventory();
            if (uiInput) uiInput.enabled = false;
            foreach (var reference in uiReferences) Destroy(reference);
            uiReferences.Clear();
            if (commands) { commands.Disable(); Destroy(commands); }
            controls?.Dispose();
            modes?.Dispose();
            timeService?.Dispose();
            saves?.Dispose();
            if (saves?.Error != null) Debug.LogError("[RPG] Unsaved profile: " + saves.Error, this);
        }
    }
}
