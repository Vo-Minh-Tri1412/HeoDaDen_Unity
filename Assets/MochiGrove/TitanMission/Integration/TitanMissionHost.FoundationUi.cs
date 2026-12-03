using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Feedback;
using MochiGrove.Gameplay.Runtime.Interaction;
using MochiGrove.Gameplay.Runtime.Trajectory;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.PlayerUI;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost : IPlayerFoundation, IPlayerHudLoading, IPlayerUiFeedback
    {
        [SerializeField] private GameObject foundationUiPrefab;
        [SerializeField] private InputSystemUIInputModule foundationUiInput;
        [SerializeField] private bool grantNewStarterSpells;
        [SerializeField] private ElementPalette elements;
        private int selectedElement = 1;
        [SerializeField] private MonoBehaviour islandMap;
        [SerializeField] private MonoBehaviour avatarAdapter;
        private IFoundationAvatarBridge equipmentAvatar;
        private GameObject foundationUiInstance;
        private IPlayerFoundationView foundationView;
        private PlayerPanel panel;
        private double nextViewUpdate;
        private Vector2? waypoint;
        private readonly List<ItemView> itemViews = new();
        private readonly List<SpellView> spellViews = new();
        private EquipmentView[] equipped = Array.Empty<EquipmentView>();
        private readonly HotbarView[] hotbarViews = new HotbarView[8];
        private readonly List<PlayerMapObservation> observationViews = new();

        private double presentedNoticeExpiry;
        private long toastSequence;
        private PlayerToastView? latestToast;
        private float orbDuration;
        private string[] completedHudObjectives = Array.Empty<string>();
        public string LoadingMessage => Ready || shellBack != null ? null :
            ShellLoadingError ?? (string.IsNullOrEmpty(Message) ? GameStrings.Get("notice.loading_terrain") : Message);

        public void PlayUiCue(string cue) => Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.Ui, cueId: cue));

        public event Action CastRejected;

        private void ForwardUiFeedback(CombatFeedbackEvent cue)
        {
            if (cue.Kind == FeedbackKind.CastRejected) CastRejected?.Invoke();
        }

        // The gameplay view is also the standalone loading overlay. Shell-owned launches already have one.
        private IEnumerator BindStandaloneLoading()
        {
            yield return null;
            if (!Ready && shellBack == null && foundationUiPrefab && foundationView == null)
            {
                CreateFoundationView();
                foundationView.Bind(this);
            }
        }

        private void OnEnable()
        {
            Feedback.Received += ForwardUiFeedback;
            StartCoroutine(BindStandaloneLoading());
        }

        public PlayerViewState State { get; private set; }
        public IPlayerMapSource Map => islandMap as IPlayerMapSource;
        public Texture EquipmentPreview => equipmentAvatar?.Preview;
        public event Action Changed;
        internal bool FoundationViewBound => foundationView != null;
        internal PlayerPanel FoundationPanel => panel;
        internal MagicElement CurrentElement => elements.Get(selectedElement);

        private void BindFoundationView(FoundationSnapshot saved)
        {
            if (!foundationUiPrefab || Map?.Texture == null)
                throw new InvalidOperationException("The sandbox needs PlayerUi and the v004 map adapter.");
            if (!foundationUiInput && EventSystem.current)
                EventSystem.current.TryGetComponent(out foundationUiInput);
            if (!foundationUiInput || foundationUiInput.point?.action == null ||
                foundationUiInput.leftClick?.action == null || foundationUiInput.rightClick?.action == null ||
                foundationUiInput.scrollWheel?.action == null)
                throw new InvalidOperationException("PlayerUi requires a pointer, left/right click and scroll actions.");
            foundationUiInput.enabled = true;
            equipmentAvatar = avatarAdapter as IFoundationAvatarBridge;
            equipmentAvatar?.Bind(actor.ModelRoot, inventory.Items);
            RefreshEquipment();
            if (saved?.hasWaypoint == true) waypoint = saved.waypointUv;
            if (foundationView == null) CreateFoundationView();
            PublishFoundationView();
            if (foundationView is PlayerUiView playerUi) playerUi.BindActionMaps(controls.Actions, commands.Asset);
            foundationView.Bind(this);
            BindKnowledgeView();
        }

        private void CreateFoundationView()
        {
            foundationUiInstance = Instantiate(foundationUiPrefab);
            foreach (var view in foundationUiInstance.GetComponents<MonoBehaviour>())
            {
                if (view is not IPlayerFoundationView contract) continue;
                if (foundationView != null) throw new InvalidOperationException("Sandbox has multiple Player Foundation views.");
                foundationView = contract;
            }
            if (foundationView == null) throw new InvalidOperationException("PlayerUi has no IPlayerFoundationView.");
        }

        private void TickFoundationView()
        {
            if (Time.unscaledTimeAsDouble < nextViewUpdate && presentedNoticeExpiry == messageUntil && State?.IsPaused == (ShellPaused && shellBack == null)) return;
            nextViewUpdate = Time.unscaledTimeAsDouble + .125;
            PublishFoundationView();
        }

        private void PublishFoundationView()
        {
            if (foundationView == null) return;
            itemViews.Clear();
            foreach (var pair in inventory.Inventory) itemViews.Add(inventory.Items[pair.Key].View(pair.Value));
            spellViews.Clear();
            foreach (var spell in inventory.Spells.Values)
            {
                if (!elements.Contains(spell)) continue;
                ProjectileSettings projectile = spell.IsUtility ? default : spell.Ability.Snapshot();
                spellViews.Add(new SpellView(spell.Id, spell.DisplayName, spell.Description, spell.Icon,
                    inventory.Unlocked(spell.Id), spell.IsUtility ? spell.UtilityMana : projectile.ManaCost,
                    Cooldown(spell.Id), spell.IsUtility ? spell.UtilityCooldownSeconds :
                        (float)(projectile.CooldownTicks * SimulationClock.StepSeconds), spell.UnlockCost, spell.PrerequisiteId));
            }
            for (int i = 0; i < hotbarViews.Length; i++)
            {
                int slot = i + 1;
                var element = elements.Get(slot);
                if (element)
                {
                    float cooldown = element.Drawing ? Cooldown(element.Drawing.Id) : 0;
                    float duration = 0;
                    if (element.Drawing)
                        duration = (float)(element.Drawing.Ability.Snapshot().CooldownTicks * SimulationClock.StepSeconds);
                    hotbarViews[i] = new HotbarView(slot, HotbarKind.Spell, element.Id, element.DisplayName,
                        element.Icon, 0, cooldown, duration);
                    continue;
                }
                var binding = inventory.Binding(slot);
                if (binding.kind == HotbarKind.Item)
                {
                    var item = inventory.Items[binding.id].View(inventory.Bag.QuickCount(binding.id));
                    hotbarViews[i] = new HotbarView(slot, binding.kind, item.Id, item.Name, item.Icon, item.Quantity, 0);
                }
                else hotbarViews[i] = new HotbarView(slot, HotbarKind.Empty, null, null, null, 0, 0);
            }
            ReadKnowledgePackets();
            observationViews.Clear();
            foreach (var observation in Session.Data.sandbox.observations)
            {
                string name = observation.kind switch
                {
                    SandboxObservationKind.TheBlue => "The Blue",
                    SandboxObservationKind.Guard => "Scout Guard",
                    _ => "Titan Egg"
                };
                observationViews.Add(new PlayerMapObservation("observed-" + observation.id, name, observation.position,
                    observation.detail, observation.heading, observation.hasHeading, observation.observedAt));
            }
            PlayerStats stats = inventory.Stats;
            AppendTabbyMap(observationViews);
            Vector3 point = actor.transform.position;
            actor.TryGetComponent<ElementalActorState>(out var status);
            var objectives = BuildObjectiveViews();
            var completions = Session.Data.completedObjectives;
            if (completions.Count != completedHudObjectives.Length)
                completedHudObjectives = completions.ToArray();
            ReadToast();
            if (Session.Data.stage == MissionStage.Recorded) outcome ??= BuildOutcome();
            State = new PlayerViewState(vitals.Health, stats.MaxHealth, actor.Mana, stats.MaxMana,
                vitals.Hunger, vitals.Thirst, vitals.Warmth, vitals.Rest, Session.Data.clock, point,
                actor.transform.eulerAngles.y, panel, selectedElement, sandbox.IsWarm,
                Session.Data.restUntil > Session.Data.clock, Message, stats, itemViews.ToArray(),
                equipped, spellViews.ToArray(), (HotbarView[])hotbarViews.Clone(),
                field.Exposure(point), waypoint.HasValue ? Map.UvToWorld(waypoint.Value, 0) : null,
                observationViews.ToArray(), equipmentAvailable: equipmentAvatar != null,
                containers: BuildContainerViews(), backpackWorn: inventory.Bag.WearingBackpack,
                recovering: recovering, recoveryProgress: RecoveryProgress, deathCause: deathCause,
                objectives: objectives, outcome: outcome,
                sidePrompt: JoinSidePrompts(sandbox.RiverJob?.Prompt, sandbox.DeliveryPrompt),
                worldHour: sandbox.WorldHour, isFoggy: sandbox.IsFoggy,
                isChilled: sandbox.IsChilled || status && status.IsChilled,
                isBurning: status && status.IsBurning, isWet: status && status.IsWet,
                isExhausted: Exhausted, carryPace: CarryPace, carriedMass: inventory.Bag.CarriedMass,
                interactPrompt: BuildHudPrompt(), titan: BuildTitanHud(point), mount: BuildMountHud(),
                scoutOrb: BuildOrbHud(point), castHints: BuildCastHud(), latestToast: latestToast, isPaused: ShellPaused && shellBack == null,
                completedObjectiveIds: completedHudObjectives);
            Changed?.Invoke();
        }

        private static string JoinSidePrompts(string river, string delivery) =>
            string.IsNullOrEmpty(river) ? delivery : string.IsNullOrEmpty(delivery) ? river : river + "\n" + delivery;

        private void ReadToast()
        {
            if (presentedNoticeExpiry == messageUntil || string.IsNullOrWhiteSpace(Message)) return;
            presentedNoticeExpiry = messageUntil;
            string message = Message;
            if (message == GameStrings.Get("notice.loading_terrain")) return;
            ToastPriority priority =
                message == GameStrings.Get("notice.rest_interrupted_titan") || message == GameStrings.Get("notice.horse_spooked")
                    ? ToastPriority.Critical
                    : message == GameStrings.Get("notice.save_succeeded") || message == GameStrings.Get("notice.egg_placed") ||
                      message == GameStrings.Get("notice.egg_picked_up") || message == GameStrings.Get("notice.mission_recorded")
                        ? ToastPriority.Progress : ToastPriority.Standard;
            latestToast = new PlayerToastView(++toastSequence, priority, message);
        }

        private InteractPromptView? BuildHudPrompt()
        {
            string prompt = sandbox.PickupPrompt;
            if (string.IsNullOrWhiteSpace(prompt)) return null;
            if (sandbox.IsControllingMatter)
            {
                string releaseKey = BindingDisplay(MissionAction.ControlMatter);
                return new InteractPromptView(releaseKey, GameStrings.Get("hud.release_matter"), null, default, true);
            }
            string key = BindingDisplay(MissionAction.Interact);
            string label = prompt.StartsWith(key + " ", StringComparison.Ordinal) ? prompt.Substring(key.Length + 1) : prompt;
            var eggLabel = GameStrings.Get("interact.pickup_egg");
            Vector3 anchor = label.StartsWith(eggLabel, StringComparison.Ordinal) && EggCarrierPosition() is Vector3 eggPosition
                ? eggPosition + Vector3.up * .30f : default;
            return new InteractPromptView(key, label, null, anchor, anchor == default);
        }

        private TitanHudView BuildTitanHud(Vector3 point)
        {
            var data = Session.Data;
            float distance = Vector3.Distance(point, data.titan);
            bool visible = Session.ShowingField && (distance <= 55 || data.sandbox.titanPursuing || data.titanHp < tuning.titanHp);
            bool winding = TitanStrikePhase == ActionPhase.Windup;
            bool danger = visible && winding && distance <= tuning.sandboxStrikeRange &&
                !Physics.Linecast(data.titan + Vector3.up * 2.25f, point + Vector3.up, blockers, QueryTriggerInteraction.Ignore);
            float windup = winding ? 1 - (float)TitanStrikeTicksUntilContact / Mathf.Max(1, titan.Strike.Timing.ActiveStart) : 0;
            return new TitanHudView(visible, data.titanHp, tuning.titanHp, titan.Activity, windup, danger,
                visible && distance <= 10 && TitanStrikePhase == ActionPhase.Recovery);
        }

        private MountHudView BuildMountHud()
        {
            var mount = Session.Expedition.State;
            string cargo = CargoOpen ? GameStrings.Format("hud.cargo", BindingDisplay(MissionAction.Deposit),
                BindingDisplay(MissionAction.Withdraw)) : null;
            return new MountHudView(Mounted, mount.mountStamina, mount.mountAlarmUntil > Session.Data.clock,
                AutoRiding, NearHorse, BindingDisplay(MissionAction.AutoRide), BindingDisplay(MissionAction.Mount), cargo);
        }

        private ScoutOrbHudView BuildOrbHud(Vector3 point)
        {
            var orb = sandbox.Orb;
            if (!orb.Active) { orbDuration = 0; return default; }
            float remaining = (float)orb.RemainingSeconds;
            orbDuration = Mathf.Max(orbDuration, remaining);
            return new ScoutOrbHudView(true, remaining, orbDuration, Vector3.Distance(point + Vector3.up * 1.75f, orb.Position),
                orb.SightRange, GameStrings.Format("hud.orb_controls", BindingDisplay(MissionAction.Rise), BindingDisplay(MissionAction.Descend)));
        }

        private ActiveCastHudView BuildCastHud()
        {
            var element = CurrentElement;
            var draw = actor.Interaction as DrawnAbilityInteraction;
            var placed = FirstMethod(CastDelivery.Placed);
            var aimed = FirstMethod(CastDelivery.Aimed);
            var channelled = FirstMethod(CastDelivery.Channelled);
            var drawing = element ? element.Drawing : null;
            string placeAction = placed ? placed.DisplayName : null;
            if (element && placed && SpellComposer.TryOverride(element, placed, HasProgressFlag, out var special) &&
                inventory.Unlocked(special.Id)) placeAction = special.DisplayName;
            var keys = LiveGameplayBindings;
            string Hint(string binding, string label) => string.IsNullOrEmpty(binding) || string.IsNullOrEmpty(label)
                ? null : $"[{binding}] {label}";
            string aimKey = HudBinding(keys?.FindAction("Aim"));
            string attackKey = HudBinding(keys?.FindAction("Attack"));
            string channelHint = channelled ? Hint(HudBinding(channelled.Trigger), channelled.DisplayName) : null;
            if (element && burstMethod && burstProfiles.Count != 0 &&
                SpellComposer.ResolveBurst(element, burstMethod, HasProgressFlag, out _) == AbilityFailure.None)
                channelHint = JoinSidePrompts(channelHint,
                    Hint(HudBinding(keys?.FindAction("Sprint")) + "+" + HudBinding(keys?.FindAction("Draw")) +
                        "+" + BindingDisplay(MissionAction.Interact), GameStrings.Get("hud.burst")));
            var projectile = drawing && aimed ? SpellComposer.Projectile(element, aimed) : default;
            return new ActiveCastHudView(element ? element.Id : null, element ? element.DisplayName : null,
                Hint(HudBinding(keys?.FindAction("Draw")), GameStrings.Get("hud.draw")),
                Hint(string.IsNullOrEmpty(aimKey) ? null : aimKey + "+" + attackKey, GameStrings.Get("hud.aim")),
                placed ? Hint(HudBinding(placed.Trigger), placeAction) : null,
                channelHint,
                draw?.IsCapturing == true, draw?.RemainingFraction ?? 0, draw != null &&
                    (draw.PreviewHasContact || draw.LastTrajectoryError != TrajectoryError.None), view.IsAiming,
                drawing && projectile is { } shot && inventory.Unlocked(drawing.Id) &&
                    actor.Mana >= shot.ManaCost && Cooldown(shot.Id) <= 0,
                channel != null);
        }

        private static string HudBinding(InputAction action)
        {
            if (action == null) return null;
            const InputBinding.DisplayStringOptions options = InputBinding.DisplayStringOptions.DontIncludeInteractions;
            string group = Gamepad.current != null && Keyboard.current == null ? "Gamepad" : "KeyboardMouse";
            string text = action.GetBindingDisplayString(options, group);
            return string.IsNullOrEmpty(text) ? action.GetBindingDisplayString(options) : text;
        }

        private float Cooldown(string id) => (float)(actor.RemainingCooldownTicks(id) * SimulationClock.StepSeconds);

        public PlayerCommandResult SetPanel(PlayerPanel target)
        {
            if (!Ready || sandbox.Orb.Active) return PlayerCommandResult.Busy;
            if (target is not (PlayerPanel.None or PlayerPanel.Inventory or PlayerPanel.WorldMap or PlayerPanel.Spellbook or PlayerPanel.Equipment) ||
                target == PlayerPanel.Equipment && equipmentAvatar == null)
                return PlayerCommandResult.Invalid;
            // The personal panel needs the backpack on; without it the panel only opens to handle something within reach.
            if (target == PlayerPanel.Inventory && !supplies.PersonalAccess &&
                inventory.Bag.Nearby(actor.transform.position, containerReach, HorseReachable).Count == 0)
            {
                Say(GameStrings.Format("notice.backpack_required_inventory", BindingDisplay(MissionAction.QuickWheel)));
                PublishFoundationView();
                return PlayerCommandResult.Locked;
            }
            if (panel == target) return PlayerCommandResult.Ok;
            if (panel == PlayerPanel.None)
            {
                if (IsPaused) return PlayerCommandResult.Busy;
                sandbox.ReleaseMatter();
                actor.Interaction.Cancel();
                actor.SuppressInput();
                ui = modes.Acquire(InputMode.UI);
                pause = time.Acquire(0);
                cargoOpen = false;
            }
            bool wasPreviewOpen = panel is PlayerPanel.Equipment or PlayerPanel.Inventory;
            bool nextPreviewOpen = target is PlayerPanel.Equipment or PlayerPanel.Inventory;
            if (wasPreviewOpen != nextPreviewOpen)
                equipmentAvatar?.SetPreviewOpen(nextPreviewOpen);
            panel = target;
            if (panel == PlayerPanel.WorldMap) ObserveKnowledgeSight(force: true);
            if (panel == PlayerPanel.None)
            {
                ui?.Dispose(); ui = null;
                pause?.Dispose(); pause = null;
                actor.SuppressInput();
            }
            PublishFoundationView();
            return PlayerCommandResult.Ok;
        }

        public PlayerCommandResult UseItem(string itemId) => UseSupply(itemId, fromPersonalPanel: true);

        private PlayerCommandResult UseSupply(string itemId, bool fromPersonalPanel)
        {
            if (!Ready || sandbox.Orb.Active || actor.Interaction.IsCapturing ||
                !field.HasFootSupport(actor.transform.position) || Session.Data.restUntil > Session.Data.clock ||
                (fromPersonalPanel && !supplies.PersonalAccess)) return PlayerCommandResult.Busy;
            if (itemId == null || !inventory.Items.TryGetValue(itemId, out var item) ||
                item.Kind is not (ItemKind.Food or ItemKind.Drink)) return PlayerCommandResult.Invalid;
            if (!(fromPersonalPanel ? supplies.UsePersonal(item, vitals) : supplies.UseQuick(item, vitals))) return PlayerCommandResult.Missing;
            SetPanel(PlayerPanel.None);
            Say(GameStrings.Format(item.Kind == ItemKind.Food ? "notice.ate_item" : "notice.drank_item", item.View(1).Name));
            PublishFoundationView();
            return PlayerCommandResult.Ok;
        }

        public PlayerCommandResult ActivateHotbar(int slot)
        {
            if (!Ready || slot < 1 || slot > 8 || actor.Interaction.IsCapturing) return PlayerCommandResult.Invalid;
            if (sandbox.Orb.Active) return PlayerCommandResult.Busy;
            if (IsPaused && panel == PlayerPanel.None) return PlayerCommandResult.Busy;
            if (elements.Get(slot) is MagicElement element)
            {
                selectedElement = slot;
                UpdateElementDrawing(element);
                PublishFoundationView();
                return PlayerCommandResult.Ok;
            }
            var binding = inventory.Binding(slot);
            if (binding.kind == HotbarKind.Item) return UseSupply(binding.id, fromPersonalPanel: false);
            return PlayerCommandResult.Invalid;
        }

        public PlayerCommandResult UnlockSpell(string spellId)
        {
            var result = inventory.Unlock(spellId);
            if (result == PlayerCommandResult.Ok)
            {
                if (CurrentElement) UpdateElementDrawing(CurrentElement);
                PublishFoundationView();
            }
            return result;
        }

        public PlayerCommandResult AssignHotbar(int slot, HotbarKind kind, string id)
        {
            if (slot <= elements.Count || kind == HotbarKind.Spell)
            {
                Say(GameStrings.Get("notice.hotbar_elements_fixed"));
                return PlayerCommandResult.Invalid;
            }
            var result = inventory.Assign(slot, kind, id);
            if (result == PlayerCommandResult.Ok) PublishFoundationView();
            return result;
        }

        public PlayerCommandResult SetWaypoint(Vector2 uv)
        {
            if (!ValidWaypoint(uv)) return PlayerCommandResult.Invalid;
            CancelAutoRide(notify: false);
            waypoint = uv;
            PublishFoundationView();
            return PlayerCommandResult.Ok;
        }

        public PlayerCommandResult ClearWaypoint()
        {
            waypoint = null;
            CancelAutoRide(notify: false);
            PublishFoundationView();
            return PlayerCommandResult.Ok;
        }

        internal bool TryGetWaypointWorld(out Vector3 world)
        {
            if (waypoint.HasValue && Map != null)
            {
                world = Map.UvToWorld(waypoint.Value, 0);
                return true;
            }
            world = default;
            return false;
        }

        private static bool ValidWaypoint(Vector2 uv) => float.IsFinite(uv.x) && float.IsFinite(uv.y) &&
            uv.x >= 0 && uv.x <= 1 && uv.y >= 0 && uv.y <= 1;

        public PlayerCommandResult TryRest() => RequestRest() ? PlayerCommandResult.Ok : PlayerCommandResult.Unsafe;
        public PlayerCommandResult Equip(string itemId)
        {
            if (!Ready || equipmentAvatar == null) return PlayerCommandResult.Busy; // equipment changes do not need the backpack
            return ApplyEquipmentChange(inventory.Equip(itemId));
        }

        public PlayerCommandResult Unequip(EquipmentSlot slot)
        {
            if (!Ready || equipmentAvatar == null) return PlayerCommandResult.Busy;
            var result = inventory.Unequip(slot);
            if (result == PlayerCommandResult.Full && inventory.Equipped(slot) is string id)
            {
                inventory.Strip(slot); // no room on you: the item goes on the ground, never lost
                inventory.Bag.SpillToGround(id, 1, actor.transform.position);
                result = PlayerCommandResult.Ok;
            }
            return ApplyEquipmentChange(result);
        }

        private PlayerCommandResult ApplyEquipmentChange(PlayerCommandResult result)
        {
            if (result != PlayerCommandResult.Ok) return result;
            ApplyFoundationLoadout();
            vitals.ClampHealth(inventory.Stats.MaxHealth);
            RefreshEquipment();
            PublishFoundationView();
            return result;
        }

        private void ApplyFoundationLoadout()
        {
            var stats = inventory.Stats;
            actor.ConfigureLoadout(inventory.Spells[inventory.ActiveSpell].Ability, stats.MaxMana,
                stats.MoveSpeed / actor.BaseWalkSpeed, stats.Attack - actor.BaseMeleeDamage);
        }

        private void RefreshEquipment()
        {
            if (equipmentAvatar == null) return;
            equipped = new EquipmentView[(int)EquipmentSlot.Accessory];
            for (int i = 0; i < equipped.Length; ++i)
            {
                var slot = (EquipmentSlot)(i + 1);
                string id = inventory.Equipped(slot);
                equipped[i] = new EquipmentView(slot, id != null ? inventory.Items[id].View(1) : default);
            }
            equipmentAvatar.Apply(equipped);
        }

        public PlayerStats PreviewEquipment(string itemId) => inventory?.Preview(itemId) ?? default;
        public void RotateEquipmentPreview(float degrees) { if (panel is PlayerPanel.Equipment or PlayerPanel.Inventory) equipmentAvatar?.Rotate(degrees); }
        public void SetEquipmentPreviewZoom(float scale) { if (panel is PlayerPanel.Equipment or PlayerPanel.Inventory) equipmentAvatar?.Zoom(scale); }
        public void ResetEquipmentPreview() { if (panel is PlayerPanel.Equipment or PlayerPanel.Inventory) equipmentAvatar?.ResetView(); }
        PlayerCommandResult IPlayerFoundation.Save() => Save(true) ? PlayerCommandResult.Ok : PlayerCommandResult.Busy;

        private void UnbindFoundationView()
        {
            Feedback.Received -= ForwardUiFeedback;
            if (foundationUiInput) foundationUiInput.enabled = false;
            equipmentAvatar?.Unbind();
            equipmentAvatar = null;
            foundationView?.Unbind();
            foundationView = null;
            if (foundationUiInstance) Destroy(foundationUiInstance);
            foundationUiInstance = null;
        }

        private FoundationSnapshot ReadSandboxFoundation(MissionSession mission, FoundationSnapshot snapshot)
        {
            if (snapshot == null) return null;
            if (snapshot.hasWaypoint && !ValidWaypoint(snapshot.waypointUv) ||
                snapshot.containers == null || snapshot.hotbar == null || snapshot.unlocked == null)
                throw new InvalidDataException("Invalid sandbox inventory or waypoint.");
            if (grantNewStarterSpells) GrantStarterSpells(snapshot);
            var available = new List<string>(snapshot.unlocked);
            foreach (var spell in playerCatalog.Spells)
                if (elements.Contains(spell) && spell.UnlockCost == 0 && string.IsNullOrEmpty(spell.PrerequisiteId) &&
                    !available.Contains(spell.Id))
                    available.Add(spell.Id);
            snapshot.unlocked = available.ToArray();
            return snapshot;
        }

        private void GrantStarterSpells(FoundationSnapshot snapshot)
        {
            var known = new HashSet<string>(snapshot.unlocked, StringComparer.Ordinal);
            var available = new List<string>(snapshot.unlocked);
            for (int i = 0; i < playerCatalog.StarterHotbar.Length; ++i)
            {
                var slot = playerCatalog.StarterHotbar[i];
                if (slot.kind != HotbarKind.Spell || known.Contains(slot.id)) continue;
                var starter = Array.Find(playerCatalog.Spells, item => item.Id == slot.id);
                if (!starter || starter.UnlockCost != 0 || !string.IsNullOrEmpty(starter.PrerequisiteId)) continue;
                known.Add(slot.id);
                available.Add(slot.id);
                if (i < snapshot.hotbar.Length && snapshot.hotbar[i].kind == HotbarKind.Empty) snapshot.hotbar[i] = slot;
            }
            snapshot.unlocked = available.ToArray();
        }
    }
}
