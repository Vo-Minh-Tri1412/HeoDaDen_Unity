using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost : IPlayerFoundation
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

        public PlayerViewState State { get; private set; }
        public IPlayerMapSource Map => islandMap as IPlayerMapSource;
        public Texture EquipmentPreview => equipmentAvatar?.Preview;
        public event Action Changed;
        internal bool FoundationViewBound => foundationView != null;
        internal PlayerPanel FoundationPanel => panel;
        internal MagicElement CurrentElement => elements ? elements.Get(selectedElement) : null;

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
            foundationUiInstance = Instantiate(foundationUiPrefab);
            foreach (var view in foundationUiInstance.GetComponents<MonoBehaviour>())
            {
                if (view is not IPlayerFoundationView contract) continue;
                if (foundationView != null) throw new InvalidOperationException("Sandbox has multiple Player Foundation views.");
                foundationView = contract;
            }
            if (foundationView == null) throw new InvalidOperationException("PlayerUi has no IPlayerFoundationView.");
            PublishFoundationView();
            foundationView.Bind(this);
        }

        private void TickFoundationView()
        {
            if (Time.unscaledTimeAsDouble < nextViewUpdate) return;
            nextViewUpdate = Time.unscaledTimeAsDouble + .125;
            PublishFoundationView();
        }

        private void PublishFoundationView()
        {
            if (foundationView == null) return;
            itemViews.Clear();
            foreach (var pair in supplies.Personal) itemViews.Add(inventory.Items[pair.Key].View(pair.Value));
            spellViews.Clear();
            foreach (var spell in inventory.Spells.Values)
            {
                if (elements && !elements.Contains(spell)) continue;
                ProjectileSettings projectile = spell.IsUtility ? default : spell.Ability.Snapshot();
                spellViews.Add(new SpellView(spell.Id, spell.DisplayName, spell.Description, spell.Icon,
                    inventory.Unlocked(spell.Id), spell.IsUtility ? spell.UtilityMana : projectile.ManaCost,
                    Cooldown(spell.Id), spell.IsUtility ? spell.UtilityCooldownSeconds :
                        (float)(projectile.CooldownTicks * SimulationClock.StepSeconds), spell.UnlockCost, spell.PrerequisiteId));
            }
            for (int i = 0; i < hotbarViews.Length; i++)
            {
                int slot = i + 1;
                var element = elements ? elements.Get(slot) : null;
                if (element)
                {
                    float cooldown = element.Drawing ? Cooldown(element.Drawing.Id) : 0;
                    hotbarViews[i] = new HotbarView(slot, HotbarKind.Spell, element.Id, element.DisplayName, element.Icon, 0, cooldown);
                    continue;
                }
                var binding = inventory.Binding(slot);
                if (binding.kind == HotbarKind.Item)
                {
                    var item = inventory.Items[binding.id].View(inventory.Count(binding.id));
                    hotbarViews[i] = new HotbarView(slot, binding.kind, item.Id, item.Name, item.Icon, item.Quantity, 0);
                }
                else if (!elements && binding.kind == HotbarKind.Spell)
                {
                    var spell = inventory.Spells[binding.id];
                    hotbarViews[i] = new HotbarView(slot, binding.kind, spell.Id, spell.DisplayName, spell.Icon, 0, Cooldown(spell.Id));
                }
                else hotbarViews[i] = new HotbarView(slot, HotbarKind.Empty, null, null, null, 0, 0);
            }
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
            Vector3 point = actor.transform.position;
            State = new PlayerViewState(vitals.Health, stats.MaxHealth, actor.Mana, stats.MaxMana,
                vitals.Hunger, vitals.Thirst, vitals.Warmth, vitals.Rest, Session.Data.clock, point,
                actor.transform.eulerAngles.y, panel, elements ? selectedElement : inventory.SelectedSlot, sandbox.IsWarm,
                Session.Data.restUntil > Session.Data.clock, Message, stats, itemViews.ToArray(),
                equipped, spellViews.ToArray(), (HotbarView[])hotbarViews.Clone(),
                field.Exposure(point), waypoint.HasValue ? Map.UvToWorld(waypoint.Value, 0) : null,
                observationViews.ToArray(), equipmentAvailable: equipmentAvatar != null);
            Changed?.Invoke();
        }

        private float Cooldown(string id) => (float)(actor.RemainingCooldownTicks(id) * SimulationClock.StepSeconds);

        public PlayerCommandResult SetPanel(PlayerPanel target)
        {
            if (!Ready || !sandbox || sandbox.Orb.Active) return PlayerCommandResult.Busy;
            if (target is not (PlayerPanel.None or PlayerPanel.Inventory or PlayerPanel.WorldMap or PlayerPanel.Spellbook or PlayerPanel.Equipment) ||
                target == PlayerPanel.Equipment && equipmentAvatar == null)
                return PlayerCommandResult.Invalid;
            if (target == PlayerPanel.Inventory && !supplies.PersonalAccess)
            {
                Say("Wear your backpack to open inventory.");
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
            if (panel == PlayerPanel.None)
            {
                ui?.Dispose(); ui = null;
                pause?.Dispose(); pause = null;
                actor.SuppressInput();
            }
            else if (panel == PlayerPanel.WorldMap) Session.ReadMap();
            PublishFoundationView();
            return PlayerCommandResult.Ok;
        }

        public PlayerCommandResult UseItem(string itemId) => UseSupply(itemId, fromPersonalPanel: true);

        private PlayerCommandResult UseSupply(string itemId, bool fromPersonalPanel)
        {
            if (!Ready || !sandbox || sandbox.Orb.Active || actor.Interaction.IsCapturing ||
                !field.HasFootSupport(actor.transform.position) || Session.Data.restUntil > Session.Data.clock ||
                (fromPersonalPanel && !supplies.PersonalAccess)) return PlayerCommandResult.Busy;
            if (itemId == null || !inventory.Items.TryGetValue(itemId, out var item) ||
                item.Kind is not (ItemKind.Food or ItemKind.Drink)) return PlayerCommandResult.Invalid;
            if (!supplies.UseQuick(item, vitals)) return PlayerCommandResult.Missing;
            SetPanel(PlayerPanel.None);
            Say(item.Kind == ItemKind.Food ? "Ate " + item.View(1).Name : "Drank " + item.View(1).Name);
            PublishFoundationView();
            return PlayerCommandResult.Ok;
        }

        public PlayerCommandResult ActivateHotbar(int slot)
        {
            if (!Ready || !sandbox || slot < 1 || slot > 8 || actor.Interaction.IsCapturing) return PlayerCommandResult.Invalid;
            var binding = inventory.Binding(slot);
            if (sandbox.Orb.Active)
            {
                if (elements || binding.id != TitanScoutOrb.SkillId) return PlayerCommandResult.Busy;
                sandbox.Orb.End();
                Say("Returned to Tuxedo.");
                return PlayerCommandResult.Ok;
            }
            if (IsPaused && panel == PlayerPanel.None) return PlayerCommandResult.Busy;
            if (elements && elements.Get(slot) is MagicElement element)
            {
                selectedElement = slot;
                UpdateElementDrawing(element);
                PublishFoundationView();
                return PlayerCommandResult.Ok;
            }
            if (binding.kind == HotbarKind.Item) return UseSupply(binding.id, fromPersonalPanel: false);
            if (elements) return PlayerCommandResult.Invalid;
            if (binding.kind != HotbarKind.Spell || !inventory.Unlocked(binding.id)) return PlayerCommandResult.Missing;
            var spell = inventory.Spells[binding.id];
            if (spell.IsUtility)
            {
                SetPanel(PlayerPanel.None);
                var failure = sandbox.CastUtility(spell);
                if (failure != AbilityFailure.None)
                {
                    if (spell.Id == TitanScoutOrb.SkillId) OnAimedCastRejected(failure);
                    return PlayerCommandResult.Busy;
                }
            }
            inventory.SelectSlot(slot);
            if (!spell.IsUtility)
                ApplyFoundationLoadout();
            PublishFoundationView();
            return PlayerCommandResult.Ok;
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
            if (elements && (slot <= elements.Count || kind == HotbarKind.Spell))
            {
                Say("Element hotkeys follow the configured elemental sequence.");
                return PlayerCommandResult.Invalid;
            }
            var result = inventory.Assign(slot, kind, id);
            if (result == PlayerCommandResult.Ok) PublishFoundationView();
            return result;
        }

        public PlayerCommandResult SetWaypoint(Vector2 uv)
        {
            if (!ValidWaypoint(uv)) return PlayerCommandResult.Invalid;
            waypoint = uv;
            PublishFoundationView();
            return PlayerCommandResult.Ok;
        }

        public PlayerCommandResult ClearWaypoint()
        {
            waypoint = null;
            PublishFoundationView();
            return PlayerCommandResult.Ok;
        }

        private static bool ValidWaypoint(Vector2 uv) => float.IsFinite(uv.x) && float.IsFinite(uv.y) &&
            uv.x >= 0 && uv.x <= 1 && uv.y >= 0 && uv.y <= 1;

        public PlayerCommandResult TryRest() => RequestRest() ? PlayerCommandResult.Ok : PlayerCommandResult.Unsafe;
        public PlayerCommandResult Equip(string itemId)
        {
            if (!Ready || equipmentAvatar == null || !supplies.PersonalAccess) return PlayerCommandResult.Busy;
            return ApplyEquipmentChange(inventory.Equip(itemId));
        }

        public PlayerCommandResult Unequip(EquipmentSlot slot)
        {
            if (!Ready || equipmentAvatar == null || !supplies.PersonalAccess) return PlayerCommandResult.Busy;
            return ApplyEquipmentChange(inventory.Unequip(slot));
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

        private void UpdateElementDrawing(MagicElement element)
        {
            var spell = element.Drawing;
            actor.SelectElementDrawing(spell && inventory.Unlocked(spell.Id) ? element.CreateDrawing() : null);
        }

        private void CastElementAlternate(FoundationSpell spell)
        {
            if (!inventory.Unlocked(spell.Id)) { Say("Spell is not unlocked yet."); return; }
            if (Session.Data.restUntil > Session.Data.clock) return;
            actor.Interaction.Cancel();
            sandbox.ReleaseMatter();
            var result = sandbox.CastUtility(spell);
            if (result != AbilityFailure.None) OnAimedCastRejected(result);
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
            if (!mission.Tuning.sandbox || snapshot == null) return snapshot;
            if (snapshot.hasWaypoint && !ValidWaypoint(snapshot.waypointUv) ||
                snapshot.inventory == null || snapshot.hotbar == null || snapshot.unlocked == null)
                throw new InvalidDataException("Invalid sandbox inventory or waypoint.");
            if (grantNewStarterSpells) GrantStarterSpells(snapshot);
            if (elements)
            {
                var available = new List<string>(snapshot.unlocked);
                foreach (var spell in playerCatalog.Spells)
                    if (elements.Contains(spell) && spell.UnlockCost == 0 && string.IsNullOrEmpty(spell.PrerequisiteId) &&
                        !available.Contains(spell.Id))
                        available.Add(spell.Id);
                snapshot.unlocked = available.ToArray();
            }
            if (!mission.UpgradedSandbox) return snapshot;

            string id = TitanSandbox.EggItemId;
            var old = snapshot.inventory.Where(stack => stack.id == id).ToArray();
            if (old.Length > 1 || old.Length == 1 && (old[0].quantity < 1 || old[0].quantity > 4))
                throw new InvalidDataException("Invalid v3 egg count.");
            var items = snapshot.inventory.Where(stack => stack.id != id).ToList();
            if (mission.Data.sandbox.eggOwner == SandboxEggOwner.Player)
            {
                if (old.Length == 0 && items.Count >= playerCatalog.Capacity)
                    mission.Data.sandbox.eggOwner = SandboxEggOwner.Nest;
                else items.Add(new FoundationStack(id, 1));
            }
            snapshot.inventory = items.ToArray();
            if (!snapshot.unlocked.Contains(TitanScoutOrb.SkillId))
                snapshot.unlocked = snapshot.unlocked.Append(TitanScoutOrb.SkillId).ToArray();
            if (!snapshot.hotbar.Any(binding => binding.id == TitanScoutOrb.SkillId))
            {
                int empty = Array.FindIndex(snapshot.hotbar, binding => binding.kind == HotbarKind.Empty);
                if (empty >= 0) snapshot.hotbar[empty] = new FoundationBinding(HotbarKind.Spell, TitanScoutOrb.SkillId);
            }
            mission.Data.playerData = JsonUtility.ToJson(snapshot);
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
