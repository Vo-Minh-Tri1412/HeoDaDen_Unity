using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Actor;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Movement;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.Gameplay.Runtime.View;
using MochiGrove.NpcReaction.Runtime;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost : MonoBehaviour, IMovementGate
    {
        [SerializeField] private MissionTuning tuning;
        [SerializeField] private FoundationCatalog playerCatalog;
        [SerializeField] private FoundationItem ration;
        [SerializeField] private GameplayInputBindings bindings;
        [SerializeField] private GameplayActor playerPrefab;
        [SerializeField] private ThirdPersonView view;
        [SerializeField] private Transform hubSpawn, fieldSpawn, tabby, projectiles, staging;
        [SerializeField] private TitanLure titan;
        [SerializeField] private ReactionTarget titanTarget, trialTarget;
        [SerializeField] private LayerMask blockers;
        [SerializeField] private MissionSite[] sites;
        [SerializeField] private MissionWitnessView[] witnesses;
        [SerializeField] private GameObject bridge, egg;
        [SerializeField] private TitanV004Field field;
        [SerializeField] private TitanSandbox sandbox;
        [SerializeField] private ForestPilotContent forestPilot;
        private MissionStore store;
        private GameplayActor actor;
        private FoundationProgress inventory;
        private FoundationVitals vitals;
        private Collider tabbyCollider;
        private SimulationClock clock;
        private TimeOverrideService time;
        private InputModeRouter modes;
        private GameplayInputSource controls;
        private MissionInput commands;
        private readonly ReactionSensor scout = new ReactionSensor();
        private TimeOverrideLease pause;
        private InputModeLease ui;
        private double nextAttack, nextSave, messageUntil, nextSupport;
        private bool mapOpen, inventoryOpen, marketOpen, ready, quitting;
        private string notice;
        private MissionStage priorStage;

        internal MissionSession Session { get; private set; }
        internal GameplayActor Actor => actor;
        internal FoundationVitals Vitals => vitals;
        internal ThirdPersonView View => view;
        internal MissionSite[] Sites => sites;
        internal MissionWitnessView[] Witnesses => witnesses;
        internal IEnumerable<KeyValuePair<string, int>> Inventory => supplies?.Personal ?? Array.Empty<KeyValuePair<string, int>>();
        internal bool MapOpen => mapOpen;
        internal bool InventoryOpen => inventoryOpen && supplies?.PersonalAccess == true;
        internal bool MarketOpen => marketOpen;
        internal bool Ready => ready;
        internal string Message => Time.unscaledTimeAsDouble < messageUntil ? notice : "";
        internal MissionSite NearestSite => FindSite();
        internal WitnessFact Pending => Session.PendingGuard;
        internal TitanV004Field Field => field;
        internal TitanSandbox Sandbox => sandbox;
        internal ForestPilotContent ForestPilot => forestPilot;
        internal LayerMask SandboxBlockers => blockers;
        [SerializeField] private ReactionTarget sandboxEggTarget;
        private double nextObservation;
        internal Transform TitanTransform => titan.transform;
        internal void SandboxNotice(string message) => Say(message);

        internal static string VerifyPath()
        {
            if (!Debug.isDebugBuild || !Array.Exists(System.Environment.GetCommandLineArgs(), x =>
                    x == "-titanVerify" || x == "-titanReload")) return null;
            var location = System.Environment.GetEnvironmentVariable("MOCHI_TITAN_PROOF_DIR");
            if (string.IsNullOrWhiteSpace(location) || !Path.IsPathRooted(location)) throw new InvalidOperationException("Use an absolute proof directory.");
            return location;
        }

        private IEnumerator Start()
        {
            if (!LoadSession()) yield break;
            if (field)
            {
                Say("Đang tải địa hình v004…");
                double deadline = Time.realtimeSinceStartupAsDouble + 110;
                while (!field.Settled && field.Error == null && Time.realtimeSinceStartupAsDouble < deadline)
                    yield return null;
                if (!field.Settled || !field.TrySurface(Session.Data.player, out var support) ||
                    !field.TrySurface(Session.Data.titan, out var titanSupport))
                {
                    Debug.LogError("[Titan Mission] Terrain and collider were not ready for the route.", this);
                    Say("Chưa thể mở chặng vì thiếu địa hình sẵn sàng.");
                    yield break;
                }
                Session.Data.player = support.point + Vector3.up * .11f;
                Session.Data.titan = titanSupport.point;
            }
            if (forestPilot)
            {
                double deadline = Time.realtimeSinceStartupAsDouble + 45;
                while (!forestPilot.Bound && forestPilot.Error == null && Time.realtimeSinceStartupAsDouble < deadline)
                    yield return null;
                if (!forestPilot.Bound)
                {
                    Say(forestPilot.Error ?? "Không tải được hai ô của pilot rừng.");
                    yield break;
                }
            }
            SpawnActor();
        }

        private bool LoadSession()
        {
            try
            {
                string slot = forestPilot ? ForestPilotContent.Slot : sandbox ? "TitanMission-Sandbox-v1" : field ? field.Slot : "TitanMission-v1";
                string directory = (forestPilot ? ForestPilotContent.ProofPath() : VerifyPath()) ??
                    Path.Combine(Application.persistentDataPath, "MochiGrove", slot);
                store = new MissionStore(directory, forestPilot);
                Session = store.Load(tuning, titan.transform.position, hubSpawn.position, ValidatePayload);
                if (forestPilot) forestPilot.Begin(store.ForestFalls);
                if (field)
                {
                    if (Session.Data.stage == MissionStage.Hub) Session.StartRouteSlice();
                    bridge.SetActive(Session.Data.riverFrozen);
                    field.Begin(Session.Data.player);
                }
                return true;
            }
            catch (Exception problem)
            {
                Debug.LogError("[Titan Mission] " + problem, this);
                Say(problem.Message);
                return false;
            }
        }

        private void SpawnActor()
        {
            try
            {
                var saved = string.IsNullOrEmpty(Session.Data.playerData) ? null : JsonUtility.FromJson<FoundationSnapshot>(Session.Data.playerData);
                inventory = new FoundationProgress(playerCatalog, saved, playerPrefab.BaseMeleeDamage, playerPrefab.BaseWalkSpeed);
                vitals = new FoundationVitals(playerCatalog, saved);
                clock = new SimulationClock();
                time = new TimeOverrideService(new UnityTimeBackend());
                modes = new InputModeRouter(new UnityCursorBackend());
                controls = new GameplayInputSource(bindings, modes);
                commands = new MissionInput();
                actor = Instantiate(playerPrefab, Session.Data.player, Quaternion.identity);
                if (field) view.AlignHeading(field.Heading);
                actor.Bind(new ActorServices(1, clock, time, modes, view, this, projectiles, staging));
                if (field) field.World.SetFocus(actor.transform);
                actor.ConfigureLoadout(inventory.Spells[inventory.ActiveSpell].Ability, inventory.Stats.MaxMana, 1, 0);
                if (saved != null)
                {
                    actor.RestoreResources(saved.mana);
                    if (sandbox)
                        foreach (var cooldown in saved.cooldowns) actor.RestoreCooldown(cooldown.id, cooldown.ticks);
                }
                actor.ProjectileImpacted += OnProjectileImpact;
                Session.Changed += OnMissionChanged;
                priorStage = Session.Data.stage;
                tabbyCollider = tabby.GetComponent<Collider>();
                if (priorStage == MissionStage.Duel || priorStage == MissionStage.Campaign) tabby.position = Session.Data.tabby;
                foreach (var witness in witnesses)
                    witness.Bind(Session, Array.Find(tuning.witnesses, route => route.id == witness.Identity), field);
                foreach (var target in GetComponentsInChildren<MissionCombatTarget>(true)) target.Bind(Session);
                BindExpedition();
                if (sandbox)
                {
                    sandbox.Bind(this, inventory, rawMeat, cookedMeat, clock);
                    BindFoundationView(saved);
                }
                ready = true;
                ApplyWorld();
                Application.wantsToQuit += SaveBeforeQuit;
                Say(sandbox ? "Nhìn xuống nền khô. Z tạo lửa, G đặt trứng của The Blue." : field ? "Xem lối qua lòng dẫn bằng M. Tới cột giấu trứng và nhấn E." :
                    "Chợ ven hồ, phố neon và thư viện. Đi tới từng trạm, nhấn E.");
            }
            catch (Exception problem)
            {
                Debug.LogError("[Titan Mission] " + problem, this);
                UnbindFoundationView();
                Say(problem.Message);
            }
        }

        private void ValidatePayload(MissionSession restored)
        {
            if (field && (!field.Contains(restored.Data.player) || !field.Contains(restored.Data.titan) ||
                restored.Data.stage is not (MissionStage.Hub or MissionStage.Campaign)))
                throw new InvalidDataException("Save does not belong to this v004 route slice.");
            var sandboxSave = restored.Data.sandbox;
            if (sandboxSave != null && (!sandbox ||
                sandboxSave.EggOnGround && !field.Contains(sandboxSave.eggPosition) ||
                sandboxSave.foodPlaced && !field.Contains(sandboxSave.foodPosition) ||
                sandboxSave.fireUntil > restored.Data.clock && !field.Contains(sandboxSave.firePosition) ||
                sandboxSave.titanHasDestination && !field.Contains(sandboxSave.titanDestination) ||
                !field.Contains(tuning.sandboxNest)))
                throw new InvalidDataException("Sandbox placement is outside the field.");
            FoundationSnapshot snapshot = null;
            if (!string.IsNullOrEmpty(restored.Data.playerData))
            {
                try { snapshot = JsonUtility.FromJson<FoundationSnapshot>(restored.Data.playerData); }
                catch (ArgumentException error) { throw new InvalidDataException("Invalid mission inventory payload.", error); }
                if (snapshot == null || snapshot.schemaVersion != FoundationSnapshot.Version)
                    throw new InvalidDataException("Unknown or missing mission inventory version.");
            }
            snapshot = ReadSandboxFoundation(restored, snapshot);
            var restoredBag = new FoundationProgress(playerCatalog, snapshot, playerPrefab.BaseMeleeDamage, playerPrefab.BaseWalkSpeed);
            if (sandbox)
            {
                int expectedEggs = sandboxSave.eggOwner == SandboxEggOwner.Player ? 1 : 0;
                if (restoredBag.Count(TitanSandbox.EggItemId) != expectedEggs ||
                    Array.Exists(restored.Data.expedition.cargo, row => row.id == TitanSandbox.EggItemId))
                    throw new InvalidDataException("Egg ownership disagrees with the inventory.");
                if (snapshot != null && (snapshot.cooldowns == null || Array.Exists(snapshot.cooldowns, value =>
                        value.ticks < 0 || string.IsNullOrEmpty(value.id) || !restoredBag.Spells.ContainsKey(value.id))))
                    throw new InvalidDataException("Invalid sandbox cooldown.");
            }
            if (restored.Expedition != null)
                _ = new ExpeditionSupplies(restoredBag, restored.Expedition, tuning.expedition);
        }

        private void Update()
        {
            if (!ready) return;
            var frame = controls.Read();
            if (sandbox)
            {
                TickFoundationView();
                if (sandbox.Orb.Active)
                {
                    if (frame.Pause || commands.Pressed(MissionAction.Scout))
                    {
                        sandbox.Orb.End();
                        Say("Đã về Tuxedo.");
                    }
                    else
                    {
                        int orbSlot = commands.PressedHotbar();
                        if (orbSlot != 0) ActivateHotbar(orbSlot);
                        if (sandbox.Orb.Active)
                        {
                            var delta = modes.Route(frame.Pointer);
                            sandbox.Orb.Input(frame, delta.Delta, commands.OrbVertical);
                        }
                    }
                    actor.SuppressInput();
                    AdvanceClock();
                    return;
                }
                if (commands.Pressed(MissionAction.Inventory))
                    SetPanel(panel == PlayerPanel.Inventory ? PlayerPanel.None : PlayerPanel.Inventory);
                if (commands.Pressed(MissionAction.Map))
                    SetPanel(panel == PlayerPanel.WorldMap ? PlayerPanel.None : PlayerPanel.WorldMap);
                if (frame.Pause)
                {
                    if (panel != PlayerPanel.None) SetPanel(PlayerPanel.None);
                    else TogglePause();
                    return;
                }
            }
            else
            {
                if (frame.Pause) TogglePause();
                if (commands.Pressed(MissionAction.Map)) ToggleMap();
                if (commands.Pressed(MissionAction.Inventory))
                {
                    if (supplies?.PersonalAccess == true)
                    { inventoryOpen = !inventoryOpen; mapOpen = false; cargoOpen = false; }
                    else { inventoryOpen = false; Say("Cần đeo balo để mở túi cá nhân."); }
                }
            }
            if (commands.Pressed(MissionAction.Save)) Save();
            if (pause != null) return;
            ReadExpeditionInput();
            if (sandbox)
            {
                int slot = commands.PressedHotbar();
                if (slot != 0) ActivateHotbar(slot);
                if (sandbox.Orb.Active) { AdvanceClock(); return; }
                if (!actor.Interaction.IsCapturing && Session.Data.restUntil <= Session.Data.clock)
                {
                    if (commands.Pressed(MissionAction.Ignite)) sandbox.Ignite();
                    if (commands.Pressed(MissionAction.PutFood)) sandbox.PlaceFood();
                    if (commands.Pressed(MissionAction.PlaceEgg)) sandbox.PlaceEgg();
                }
            }
            else
            {
                if (commands.Pressed(MissionAction.Scout)) Scout();
                if (commands.Pressed(MissionAction.First)) Option(1);
                if (commands.Pressed(MissionAction.Second)) Option(2);
                if (commands.Pressed(MissionAction.Third)) Option(3);
            }
            if (commands.Pressed(MissionAction.Interact)) Interact();
            if (commands.Pressed(MissionAction.Rest)) RequestRest();

            var state = Session.Data;
            if (state.stage == MissionStage.Respawn || state.stage == MissionStage.Recorded || state.restUntil > state.clock)
                actor.SuppressInput();
            else actor.ProcessInput(TravelInput(frame), Time.unscaledTimeAsDouble);

            AdvanceClock();
        }

        private bool RequestRest()
        {
            if (!Ready || sandbox && (sandbox.Orb.Active || !actor.Motor.Grounded || Mounted || actor.Interaction.IsCapturing ||
                    !field.AllowsPlayer(actor.transform.position) || field.InWetChannel(actor.transform.position)) ||
                !sandbox && (!NearestSite || NearestSite.Kind != MissionSiteKind.Camp) ||
                !Session.RestAt(actor.transform.position))
            {
                Say(sandbox ? "Cần đứng trên nền khô, cách xa The Blue để nghỉ." : "Chỉ nghỉ tại chỗ trú khi The Blue ở xa.");
                return false;
            }
            if (panel != PlayerPanel.None) SetPanel(PlayerPanel.None);
            return true;
        }

        private void AdvanceClock()
        {
            clock.Accumulate(Time.unscaledDeltaTime * time.EffectiveScale);
            while (clock.TryStep()) Step();
            if (Session.Data.clock >= nextSave)
            {
                nextSave = Session.Data.clock + 15;
                Save(false);
            }
        }

        private void Step()
        {
            const float dt = (float)SimulationClock.StepSeconds;
            var state = Session.Data;
            if (state.stage == MissionStage.Respawn || state.stage == MissionStage.Recorded) return;
            Session.Advance(dt);
            bool resting = state.restUntil > state.clock;
            if (resting && Vector3.Distance(actor.transform.position, state.titan) < tuning.safeDistance)
            {
                state.restUntil = state.clock;
                resting = false;
                Say("The Blue đang tới gần. Đã dừng nghỉ.");
            }
            bool warm = (state.warmUntil > state.clock && Vector3.Distance(actor.transform.position, state.flamePosition) <= 5) ||
                resting || !Session.IsField;
            float cold = field ? field.Exposure(actor.transform.position) :
                Session.IsField && actor.transform.position.z < 55 ? 67 : 0;
            if (sandbox)
            {
                sandbox.Tick(clock, dt);
                warm = sandbox.IsWarm;
            }
            vitals.Tick(dt, warm, cold, resting, inventory.Stats);
            actor.Step();
            StepExpedition(dt);
            titan.Step(Session, actor.transform.position, dt, field, forestPilot);
            foreach (var witness in witnesses)
            {
                var heard = witness.Step(Session, titanTarget);
                if (heard != null) Say(heard);
            }
            if (!field) StepCompanion(dt);
            ApplyThreat(dt);
            if (sandbox) sandbox.Orb.Tick(dt);
            if (actor.transform.position.y < -4)
                Place(Session.IsField ? fieldSpawn.position : hubSpawn.position);
            ApplyWorld();
            if (sandbox) ObserveSandbox();
        }

        private void StepCompanion(float delta)
        {
            if (Session.Data.stage != MissionStage.Campaign) return;
            Vector3 shoulder = actor.transform.position - actor.transform.right * 2.1f - actor.transform.forward * 1.5f;
            shoulder.y = .86f;
            Vector3 offset = shoulder - tabby.position;
            if (offset.sqrMagnitude < .08f) return;
            tabby.position += Vector3.ClampMagnitude(offset, delta * 5.2f);
            offset.y = 0;
            if (offset.sqrMagnitude > .01f) tabby.rotation = Quaternion.LookRotation(offset);
        }

        private void ApplyThreat(float delta)
        {
            var state = Session.Data;
            if (sandbox) { ApplySandboxThreat(); return; }
            if (state.stage != MissionStage.Duel && state.stage != MissionStage.Intercept) return;
            if (state.stage == MissionStage.Intercept && state.clock >= nextSupport)
            {
                nextSupport = state.clock + tuning.kingdomSupportInterval;
                Session.DamageTitanSupport(tuning.kingdomSupportDamage);
            }
            Transform threat = state.stage == MissionStage.Duel ? tabby : titan.transform;
            var offset = actor.transform.position - threat.position;
            offset.y = 0;
            if (offset.sqrMagnitude > 2.1f * 2.1f && state.stage == MissionStage.Duel)
            {
                threat.position += Vector3.ClampMagnitude(offset, delta * 2.8f);
                threat.rotation = Quaternion.LookRotation(offset);
            }
            if (offset.sqrMagnitude > (state.stage == MissionStage.Duel ? 3.2f * 3.2f : 6f * 6f) ||
                state.clock < nextAttack) return;
            nextAttack = state.clock + tuning.attackInterval;
            vitals.ChangeHealth(-tuning.meleeThreat, inventory.Stats.MaxHealth);
            if (vitals.Health > 0) return;
            if (state.stage == MissionStage.Duel) Session.PlayerDefeated();
            else { Place(fieldSpawn.position); vitals.ChangeHealth(inventory.Stats.MaxHealth, inventory.Stats.MaxHealth); }
        }

        private void ApplyWorld()
        {
            var state = Session.Data;
            bridge.SetActive(state.riverFrozen);
            bool withEgg = Session.TryEggPosition(out var bait) && Session.IsField;
            if (sandbox)
            {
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
            }
            egg.SetActive(withEgg);
            if (withEgg) egg.transform.position = bait + Vector3.up * .23f;
            titan.gameObject.SetActive(Session.IsField || state.stage == MissionStage.Recorded);
            bool duel = state.stage == MissionStage.Duel;
            if (tabbyCollider) tabbyCollider.enabled = duel;
            tabby.gameObject.SetActive(!field && (duel || state.stage == MissionStage.Campaign));
        }

        internal void Interact()
        {
            var stage = Session.Data.stage;
            if (stage == MissionStage.Respawn)
            {
                if (Session.Respawn())
                {
                    vitals.ChangeHealth(inventory.Stats.MaxHealth, inventory.Stats.MaxHealth);
                    actor.RestoreResources(inventory.Stats.MaxMana);
                    tabby.position = actor.transform.position + actor.transform.forward * 3.8f;
                }
                return;
            }
            if (sandbox && sandbox.Pickup() || TryPickupWildlife()) return;
            var site = NearestSite;
            if (!site) return;
            marketOpen = site.Kind == MissionSiteKind.Market && stage == MissionStage.Hub;
            switch (site.Kind)
            {
                case MissionSiteKind.Library: Session.Learn(MissionLesson.Library); Say(site.Description); break;
                case MissionSiteKind.ScheduleBoard: Session.CollectSchedules(); break;
                case MissionSiteKind.Tabby:
                    if (!Session.MeetTabby() && !Session.AcceptPreparation()) Say(site.Description);
                    break;
                case MissionSiteKind.Briefing:
                    if (stage != MissionStage.Preparation) { Say(site.Description); break; }
                    int briefingPage = Session.ReadBriefing();
                    if (briefingPage == 1) Say("NPC · Đưa The Blue từ vùng tuyết qua Đồng Bằng Trung Tâm. Chọn sườn dân Thành ngoài nhìn được.");
                    else if (briefingPage == 2) Say("NPC · Cần nhân chứng ngoài thành để tạo sức ép dư luận.");
                    else if (briefingPage == 3) Say("Tuxedo · Ra gần tường rồi thì phải đánh chặn nó. E để bắt đầu.");
                    else if (Session.StartCampaign())
                    {
                        Place(fieldSpawn.position);
                        tabby.position = fieldSpawn.position - Vector3.right * 2.1f - Vector3.forward * 1.5f + Vector3.up * .75f;
                    }
                    break;
                case MissionSiteKind.Egg:
                    if (!Session.HideEgg(site.EggSlot, actor.transform.position)) Say("Cần đứng ở chỗ giấu và cách The Blue đủ xa.");
                    break;
                case MissionSiteKind.River: Freeze(site.transform.position); break;
                case MissionSiteKind.Camp: Say("1 sưởi · 2 nấu và ăn · 3 che dấu vết · R nghỉ an toàn."); break;
                case MissionSiteKind.Gate:
                    if (!Session.JoinKingdom()) Say("Thành ngoài. Người trở về đây có thể mang tin vào thành.");
                    break;
                case MissionSiteKind.Defense:
                    if (!Session.BeginIntercept(Vector3.Distance(titan.transform.position, site.transform.position) < 15))
                        Say(Pending != null ? "Còn quyết định với lính đã thấy Titan." :
                            "Chờ The Blue đến khu đánh chặn và mở điều kiện của nhánh.");
                    break;
                default: Say(site.Description); break;
            }
        }

        internal void Option(int index)
        {
            var fact = Pending;
            if (!field && fact != null && (index == 1 || index == 2))
            {
                var guard = Array.Find(witnesses, witness => witness.Identity == fact.id);
                if (!guard || !guard.Presence || Vector3.Distance(guard.transform.position, actor.transform.position) > tuning.interactRadius * 2)
                { Say("Đến gần lính để quyết định trước khi họ rời đi."); return; }
                if (Session.DecideGuard(fact.id, index == 2) && index == 2)
                    tabby.position = actor.transform.position + actor.transform.forward * 4;
                return;
            }

            var site = NearestSite;
            if (!site) return;
            var position = site.transform.position;
            if (site.Kind == MissionSiteKind.Neon && index == 3 || site.Kind == MissionSiteKind.Camp && index == 3)
            {
                if (Session.CanCover(position) && Spend(tuning.coverMana)) Session.Cover(position);
                else Say("Cần dấu vết trong vùng và đủ MP.");
            }
            else if (site.Kind == MissionSiteKind.Market && marketOpen || site.Kind == MissionSiteKind.Camp)
            {
                if (index == 1) Session.FireAt(position, false);
                if (index == 2)
                {
                    if (TryCookHuntedFood(position)) return;
                    if (supplies?.UseQuick(ration, vitals) ?? ConsumeLegacyRation())
                        Session.FireAt(position, true);
                    else Say("Túi đã hết khẩu phần.");
                }
                if (index == 3 && site.Kind == MissionSiteKind.Market) Freeze(position);
            }
        }

        internal void Scout()
        {
            var target = Session.Data.stage == MissionStage.ScoutTrial ? trialTarget : titanTarget;
            if (!Session.IsField && Session.Data.stage != MissionStage.ScoutTrial) return;
            var trace = scout.Sample(view.Camera.transform, target, tuning.scoutRange, 78, blockers);
            if (!Spend(tuning.scoutMana)) return;
            if (trace.Visible) Session.ObserveByScout(trace.Point);
            else Say("Không có mục tiêu trong vùng trinh sát. Giữ quan sát cũ.");
        }

        private void Freeze(Vector3 position)
        {
            if (Session.Data.riverFrozen || Session.Data.stage == MissionStage.Hub && (Session.Data.lessons & MissionLesson.Freeze) != 0)
            { Say("Đường băng đang có hiệu lực."); return; }
            if (Spend(tuning.freezeMana)) Session.FreezeAt(position);
        }

        private void OnProjectileImpact(MochiGrove.Gameplay.Runtime.Trajectory.ProjectileImpact impact)
        {
            if (Session.TryEggPosition(out var bait) && Session.Expedition != null &&
                Vector3.Distance(bait, impact.Point) <= 1.25f)
            {
                Session.Expedition.ChillEgg();
                Say("Mồi lạnh hơn, tươi lâu nhưng mùi yếu đi.");
            }
            foreach (var site in sites)
                if (site.Kind == MissionSiteKind.River &&
                    Vector3.Distance(site.transform.position, impact.Point) <= tuning.interactRadius * 2)
                    Session.FreezeAt(site.transform.position);
        }

        private bool Spend(float mana)
        {
            if (actor.Mana < mana) { Say("Không đủ MP."); return false; }
            actor.RestoreResources(actor.Mana - mana);
            return true;
        }

        private MissionSite FindSite()
        {
            if (!actor) return null;
            MissionSite selected = null;
            float best = tuning.interactRadius * tuning.interactRadius;
            foreach (var site in sites)
            {
                float distance = (site.transform.position - actor.transform.position).sqrMagnitude;
                if (distance <= best) { selected = site; best = distance; }
            }
            return selected;
        }

        internal void ToggleMap()
        {
            mapOpen = !mapOpen;
            inventoryOpen = false;
            cargoOpen = false;
            if (mapOpen) Session.ReadMap();
        }

        private void TogglePause()
        {
            if (pause == null) { actor.Interaction.Cancel(); ui = modes.Acquire(InputMode.UI); pause = time.Acquire(0); }
            else { ui?.Dispose(); ui = null; pause.Dispose(); pause = null; }
        }

        internal bool IsPaused => pause != null;
        public bool CanEnter(Vector3 point) => field ? field.AllowsPlayer(point) :
            point.x >= -46 && point.x <= 46 && point.z >= -42 && point.z <= 147;

        internal void Place(Vector3 point)
        {
            actor.Interaction.Cancel();
            actor.Motor.Controller.enabled = false;
            actor.transform.position = point;
            actor.Motor.ResetVelocity();
            actor.Motor.Controller.enabled = true;
            view.BindTarget(actor.CameraAnchor, true);
        }

        private void OnMissionChanged(string message)
        {
            Say(message);
            if (Session.Data.stage != priorStage)
            {
                var stage = Session.Data.stage;
                if (stage == MissionStage.Duel && priorStage != MissionStage.Respawn)
                    tabby.position = actor.transform.position + actor.transform.forward * 4;
                priorStage = stage;
                nextSave = Session.Data.clock;
            }
        }

        private void Say(string value) { notice = value; messageUntil = Time.unscaledTimeAsDouble + 6; }

        internal void ScopeDevices(Keyboard keyboard, Mouse mouse)
        {
            controls.Actions.devices = new InputDevice[] { keyboard, mouse };
            commands.ScopeDevices(keyboard, mouse);
        }

        internal bool Save(bool feedback = true)
        {
            if (!ready) return false;
            try
            {
                Session.Data.player = actor.transform.position;
                Session.Data.tabby = tabby.position;
                var stats = new FoundationSnapshot { schemaVersion = FoundationSnapshot.Version, mana = actor.Mana,
                    cooldowns = Array.Empty<FoundationCooldown>() };
                vitals.CaptureInto(stats);
                inventory.CaptureInto(stats);
                if (sandbox)
                {
                    stats.cooldowns = inventory.Spells.Keys.Select(id => new FoundationCooldown(id, actor.RemainingCooldownTicks(id)))
                        .Where(value => value.ticks > 0).ToArray();
                    stats.hasWaypoint = waypoint.HasValue;
                    stats.waypointUv = waypoint.GetValueOrDefault();
                }
                Session.Data.playerData = JsonUtility.ToJson(stats);
                store.Save(Session, forestPilot ? forestPilot.CaptureFalls() : null);
                if (feedback) Say("Đã lưu tiến trình The Blue.");
                return true;
            }
            catch (Exception problem) { Say("Chưa lưu · F5 thử lại"); Debug.LogWarning("[Titan save] " + problem.Message, this); return false; }
        }

        private bool SaveBeforeQuit()
        {
            if (quitting) return !field || field.World.OutstandingOperations == 0;
            if (!ready) return true;
            quitting = Save(false);
            if (!quitting || !field) return quitting;
            ready = false;
            if (sandbox) sandbox.Close();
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

        private void LateUpdate() { if (ready && actor) actor.Present(); }
        private void OnDisable()
        {
            Application.wantsToQuit -= SaveBeforeQuit;
            UnbindFoundationView();
            if (sandbox) sandbox.Close();
            if (Session != null) Session.Changed -= OnMissionChanged;
            if (actor) { actor.ProjectileImpacted -= OnProjectileImpact; actor.Dispose(); Destroy(actor.gameObject); }
            if (field && field.World) field.World.enabled = false;
            pause?.Dispose(); ui?.Dispose(); commands?.Dispose(); controls?.Dispose(); modes?.Dispose(); time?.Dispose(); store?.Dispose();
            ready = false;
        }
    }
}
