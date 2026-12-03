using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Interaction;
using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.Inventory;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.TitanMission.Runtime;
using Unity.Profiling;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost
    {
        internal static readonly ProfilerMarker HorseStepMarker = new("MochiGrove.TitanMission.Horse.Step");
        private const float AutoRideArrivalRadius = 2.2f;
        private const float AutoRideHorseRadius = 0.45f;
        private const float AutoRideBlockedTimeout = 0.75f;
        private const float AutoRideMaxSegment = 45f;

        [SerializeField] private FoundationItem rawMeat, cookedMeat, hide;
        [SerializeField] private Transform horse;
        [SerializeField] private WildlifeActor[] wildlife;
        [SerializeField] private Vector2Int saddlebagGrid = new(4, 3);
        [Tooltip("Carried mass → walking speed for Tuxedo.")]
        [SerializeField] private CarryLoad playerLoad;
        [Tooltip("Saddlebag + backpack mass → horse speed.")]
        [SerializeField] private CarryLoad horseLoad;
        private ExpeditionSupplies supplies;
        private MissionNavigation horseNavigator;
        private bool cargoOpen, ridingPose, autoRiding;
        private Vector3 autoRideWorldDir;
        private float autoRideBlockedSeconds;
        private float modelFootY;
        private float mountSpeedMultiplier = 1f;
        internal bool AutoRiding => autoRiding && Mounted;
        internal bool CargoOpen => cargoOpen && NearHorse && Session.IsField;
        internal GridContainer Saddlebag => supplies?.Saddlebag;
        /// <summary>Walking-speed factor from carried mass (1 = unburdened).</summary>
        internal float CarryPace => supplies == null ? 1 :
            playerLoad ? playerLoad.SpeedMultiplier(inventory.Bag.CarriedMass) : CarryLoad.Evaluate(inventory.Bag.CarriedMass, 12, 40, .45f);
        private float HorsePace => supplies == null ? 1 : horseLoad
            ? horseLoad.SpeedMultiplier(supplies.Ledger.CarriedMass(ExpeditionSupplies.HorseHolder))
            : CarryLoad.Evaluate(supplies.Ledger.CarriedMass(ExpeditionSupplies.HorseHolder), 60, 160, .5f);
        /// <summary>World position of whoever (or wherever) holds the container with the egg.</summary>
        internal Vector3? EggCarrierPosition()
        {
            var location = supplies?.LocationOf(TitanSandbox.EggItemId);
            if (!location.HasValue) return null;
            var where = location.Value;
            if (where.InWorld) return where.Position + Vector3.up * .23f;
            if (where.IsHeldBy(ExpeditionSupplies.HorseHolder)) return horse.position + Vector3.up * 1.2f;
            return actor.transform.position + Vector3.up * .9f;
        }

        internal bool HorseReachable(string holder) => holder == ExpeditionSupplies.HorseHolder && NearHorse && !Mounted;
        internal bool Mounted => Session.Expedition?.State.mounted == true;
        internal bool NearHorse => horse && actor && Vector3.Distance(actor.transform.position, horse.position) < 4;
        internal int SupplyCount(string id) => supplies?.Count(id) ?? 0;
        internal WildlifeActor[] Wildlife => wildlife;
        internal Transform Horse => horse;

        private void BindExpedition()
        {
            if (Session.Expedition == null) return;
            if (!horse || !rawMeat || !cookedMeat || !hide || wildlife == null ||
                wildlife.Length != tuning.expedition.wildlife.Length)
                throw new InvalidOperationException("Expedition scene bindings are incomplete.");
            supplies = new ExpeditionSupplies(inventory, Session.Expedition, tuning.expedition, saddlebagGrid);
            modelFootY = actor.ModelRoot.localPosition.y;
            foreach (var animal in wildlife)
            {
                animal.Bind(Session, sandbox);
                animal.gameObject.SetActive(Session.IsField);
            }
            horse.position = Session.Expedition.State.mount;
            horse.gameObject.SetActive(Session.IsField);
            ApplyRiding();
        }

        private void ReadExpeditionInput()
        {
            if (supplies == null || !Session.IsField) return;
            if (commands.Pressed(MissionAction.Backpack)) ToggleBackpack();
            if (commands.Pressed(MissionAction.Mount)) ToggleMount();
            if (commands.Pressed(MissionAction.AutoRide)) ToggleAutoRide();
            if (commands.Pressed(MissionAction.Cargo))
            {
                if (NearHorse && !Mounted) cargoOpen = !cargoOpen;
                else Say(GameStrings.Get("notice.cargo_dismount_required"));
            }
            if (cargoOpen && NearHorse && !Mounted)
            {
                if (commands.Pressed(MissionAction.Deposit))
                    Say(GameStrings.Get(supplies.StoreOnHorse() ? "notice.saddlebag_stored" : "notice.saddlebag_no_fit"));
                if (commands.Pressed(MissionAction.Withdraw))
                    Say(GameStrings.Get(supplies.TakeFromHorse() ? "notice.saddlebag_took" : "notice.saddlebag_no_room"));
            }
        }

        internal void AddWildlifeInteractions(List<WorldInteraction> actions)
        {
            if (wildlife == null) return;
            foreach (var animal in wildlife)
            {
                if (!animal) continue;
                var candidate = animal;
                actions.Add(new WorldInteraction(
                    "loot.corpse",
                    "interact.loot_corpse",
                    () => WildlifeLootPosition(candidate),
                    () => LootWildlife(candidate)));
            }
        }

        private Vector3? WildlifeLootPosition(WildlifeActor animal)
        {
            if (supplies == null || !Session.IsField || Mounted || !animal) return null;
            var record = animal.Record;
            if (record == null || record.health > 0 || record.remaining.Length == 0) return null;
            return record.position;
        }

        private bool LootWildlife(WildlifeActor animal)
        {
            if (supplies == null || !Session.IsField || Mounted || !animal) return false;
            var record = animal.Record;
            if (record == null || record.health > 0 || record.remaining.Length == 0) return false;
            if (supplies.Pickup(record))
            {
                Say(GameStrings.Get("notice.wildlife_looted"));
                animal.ApplyView();
                PublishFoundationView();
                return true;
            }
            Say(GameStrings.Get("notice.inventory_full_ground"));
            return false;
        }

        /// <summary>B: wear / take off the backpack. Near a calm horse it goes on the horse; elsewhere it is set on the ground.</summary>
        private void ToggleBackpack()
        {
            var bag = inventory.Bag;
            bool atMount = NearHorse && !Mounted;
            if (bag.WearingBackpack)
            {
                if (atMount) { bag.GiveBackpack(ExpeditionSupplies.HorseHolder); Say(GameStrings.Get("notice.backpack_on_horse")); }
                else { bag.PutBackpack(actor.transform.position); Say(GameStrings.Get("notice.backpack_set_down")); }
                if (panel == PlayerFoundation.Contracts.PlayerPanel.Inventory) SetPanel(PlayerFoundation.Contracts.PlayerPanel.None);
                return;
            }
            var location = bag.Ledger.LocationOf(bag.Backpack);
            bool reachable = location.InWorld ? (location.Position - actor.transform.position).sqrMagnitude <= containerReach * containerReach
                : HorseReachable(location.Holder);
            if (!reachable) { Say(GameStrings.Get(location.InWorld ? "notice.backpack_not_here" : "notice.backpack_near_horse")); return; }
            bag.WearBackpack();
            Say(GameStrings.Get("notice.backpack_worn"));
        }

        private void ToggleMount()
        {
            var state = Session.Expedition.State;
            if (state.mounted)
            {
                state.mounted = false;
                CancelAutoRide(notify: false);
            }
            else if (NearHorse && state.mountAlarmUntil <= Session.Data.clock && Session.Data.stage == MissionStage.Campaign)
            {
                state.mounted = true;
                Place(horse.position + Vector3.up * .08f);
            }
            else { Say(GameStrings.Get("notice.mount_need_calm_horse")); return; }
            actor.Interaction.Cancel();
            cargoOpen = false;
            ApplyRiding();
            Say(GameStrings.Get(state.mounted ? "notice.mounted" : "notice.dismounted"));
        }

        private void ToggleAutoRide()
        {
            if (!Mounted || !Session.IsField || recovering) return;
            if (autoRiding)
            {
                CancelAutoRide(notify: true);
                return;
            }
            if (!TryGetWaypointWorld(out _))
            {
                Say(GameStrings.Get("notice.autoride_no_waypoint"));
                return;
            }
            autoRiding = true;
            autoRideBlockedSeconds = 0f;
            autoRideWorldDir = Vector3.zero;
            horseNavigator ??= ((MissionField)field).CreateNavigation(blockers, heavy: false, radius: AutoRideHorseRadius);
            Say(GameStrings.Get("notice.autoride_started"));
        }

        internal void CancelAutoRide(bool notify = false)
        {
            bool wasActive = autoRiding;
            autoRiding = false;
            autoRideWorldDir = Vector3.zero;
            autoRideBlockedSeconds = 0f;
            if (notify && wasActive) Say(GameStrings.Get("notice.autoride_cancelled"));
        }

        private GameplayInputFrame TravelInput(GameplayInputFrame input)
        {
            if (Exhausted && input.Sprint) // too tired to run
                input = new GameplayInputFrame(input.Move, input.Pointer, input.Attack, input.Aim, input.DrawPressed,
                    input.DrawReleased, input.Jump, false, input.Pause, input.Dodge);
            if (!Mounted) return input;

            Vector2 move = input.Move;
            if (autoRiding)
            {
                if (input.Move.sqrMagnitude > .01f)
                {
                    CancelAutoRide(notify: true);
                }
                else
                {
                    move = Vector2.zero;
                    if (autoRideWorldDir.sqrMagnitude > 1e-4f)
                    {
                        Vector3 camForward = view.Forward;
                        Vector3 camRight = view.Right;
                        camForward.y = 0f;
                        camRight.y = 0f;
                        if (camForward.sqrMagnitude > 1e-6f) camForward.Normalize();
                        if (camRight.sqrMagnitude > 1e-6f) camRight.Normalize();
                        move = new Vector2(Vector3.Dot(autoRideWorldDir, camRight), Vector3.Dot(autoRideWorldDir, camForward));
                        if (move.sqrMagnitude > 1f) move.Normalize();
                    }
                }
            }

            var state = Session.Expedition.State;
            var profile = tuning.expedition;
            bool sprint = input.Sprint && state.mountStamina > 1 && state.mountAlarmUntil <= Session.Data.clock;
            mountSpeedMultiplier = profile.mountSpeed * HorsePace;
            actor.Motor.SetSpeedMultiplier(mountSpeedMultiplier);
            // Riding: aim and cast while moving; no melee, no jump.
            return new GameplayInputFrame(move, input.Pointer, input.Attack && input.Aim, input.Aim,
                input.DrawPressed, input.DrawReleased, false, sprint, input.Pause);
        }

        private void ApplyRiding()
        {
            if (ridingPose == Mounted) return;
            ridingPose = Mounted;
            var model = actor.ModelRoot.localPosition;
            model.y = modelFootY + (Mounted ? .8f : 0);
            actor.ModelRoot.localPosition = model;
            if (!Mounted) actor.Motor.SetSpeedMultiplier(1);
        }

        private void StepExpedition(float dt)
        {
            if (supplies == null) return;
            var state = Session.Expedition.State;
            var profile = tuning.expedition;
            MissionField missionField = field;
            bool active = Session.IsField;
            foreach (var animal in wildlife)
            {
                bool shouldSimulate = active && missionField.StreamAt(animal.Record.position) == FieldReadiness.Ready;
                if (animal.gameObject.activeSelf != shouldSimulate) animal.gameObject.SetActive(shouldSimulate);
                if (!shouldSimulate) continue;
                animal.StepSandbox(sandbox, missionField, actor.transform.position, dt, blockers, stepWildlife);
            }
            using var horseSample = HorseStepMarker.Auto();
            if (!active && Mounted)
            {
                state.mounted = false;
                CancelAutoRide(notify: false);
                ApplyRiding();
            }
            if (horse.gameObject.activeSelf != active) horse.gameObject.SetActive(active);
            if (!active) return;

            var away = state.mount - Session.Data.titan;
            away.y = 0;
            bool alarm = away.sqrMagnitude < profile.mountAlarmRange * profile.mountAlarmRange;
            if (alarm && state.mountAlarmUntil <= Session.Data.clock)
                Say(GameStrings.Get("notice.horse_spooked"));
            if (alarm)
            {
                state.mountAlarmUntil = Session.Data.clock + profile.mountAlarmSeconds;
                CancelAutoRide(notify: false);
            }
            if (Mounted)
            {
                StepAutoRide(dt, missionField);
                var foot = actor.transform.position;
                if (missionField.TrySurface(foot, out var ground)) foot.y = ground.point.y;
                state.mount = foot;
                horse.rotation = actor.transform.rotation;
                float speed = actor.Motor.HorizontalSpeed;
                state.mountStamina = Mathf.Clamp(state.mountStamina + dt *
                    (speed > actor.BaseWalkSpeed * mountSpeedMultiplier + .5f ? -profile.staminaDrain : profile.staminaRecovery), 0, 100);
            }
            else
            {
                CancelAutoRide(notify: false);
                state.mountStamina = Mathf.Min(100, state.mountStamina + dt * profile.staminaRecovery);
                if (alarm && away.sqrMagnitude > .01f)
                {
                    Vector3 next = state.mount + away.normalized * (2 * dt);
                    if (missionField.SupportAt(next, heavy: false) == FieldReadiness.Ready &&
                        missionField.TrySurface(next, out var ground))
                        state.mount = ground.point;
                }
            }
            horse.position = state.mount;
            if (!NearHorse || Mounted) cargoOpen = false;
        }

        private void StepAutoRide(float dt, MissionField missionField)
        {
            if (!autoRiding) return;
            if (!Mounted || Session.Data.stage != MissionStage.Campaign || recovering || !TryGetWaypointWorld(out var destination))
            {
                CancelAutoRide(notify: false);
                return;
            }

            Vector3 origin = actor.transform.position;
            Vector3 toDest = destination - origin;
            toDest.y = 0f;
            float remaining = toDest.magnitude;
            if (remaining <= AutoRideArrivalRadius)
            {
                CancelAutoRide(notify: false);
                Say(GameStrings.Get("notice.autoride_arrived"));
                return;
            }

            Vector3 dirToDest = toDest / remaining;
            Vector3 subGoal = destination;
            bool hasLoadedSubGoal = remaining <= AutoRideMaxSegment && missionField.StreamAt(destination, includePresentation: true) == FieldReadiness.Ready;
            if (!hasLoadedSubGoal)
            {
                for (float dist = Mathf.Min(remaining, AutoRideMaxSegment); dist >= 8f; dist -= 8f)
                {
                    Vector3 candidate = origin + dirToDest * dist;
                    if (missionField.StreamAt(candidate, includePresentation: true) == FieldReadiness.Ready)
                    {
                        subGoal = candidate;
                        hasLoadedSubGoal = true;
                        break;
                    }
                }
            }

            bool stepped = false;
            Vector3 grounded = origin;
            float probeStep = Mathf.Clamp(actor.BaseWalkSpeed * mountSpeedMultiplier * 0.35f, 1.0f, Mathf.Min(remaining, 3.0f));
            if (hasLoadedSubGoal)
            {
                horseNavigator ??= missionField.CreateNavigation(blockers, heavy: false, radius: AutoRideHorseRadius);
                stepped = horseNavigator.Advance(origin, subGoal, Session.Data.clock, probeStep, out grounded);
                if (!stepped)
                {
                    Vector3 localDir = subGoal - origin;
                    localDir.y = 0f;
                    if (localDir.sqrMagnitude > 1e-4f)
                    {
                        localDir.Normalize();
                        float[] steerAngles = { 0f, 22f, -22f, 45f, -45f };
                        for (int i = 0; i < steerAngles.Length; i++)
                        {
                            Vector3 candidateDir = steerAngles[i] == 0f
                                ? localDir
                                : Quaternion.Euler(0f, steerAngles[i], 0f) * localDir;
                            if (missionField.TryNavigationStep(origin, origin + candidateDir * probeStep, false, AutoRideHorseRadius, blockers, out grounded))
                            {
                                stepped = true;
                                break;
                            }
                        }
                    }
                }
            }

            if (stepped)
            {
                Vector3 delta = grounded - origin;
                delta.y = 0f;
                if (delta.sqrMagnitude > 1e-6f)
                {
                    autoRideWorldDir = delta.normalized;
                    autoRideBlockedSeconds = 0f;
                    return;
                }
            }

            autoRideWorldDir = Vector3.zero;
            autoRideBlockedSeconds += dt;
            if (autoRideBlockedSeconds >= AutoRideBlockedTimeout)
            {
                CancelAutoRide(notify: false);
                Say(GameStrings.Get("notice.autoride_blocked"));
            }
        }
    }
}
