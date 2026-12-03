using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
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
        private bool cargoOpen, ridingPose;
        private float modelFootY;
        internal bool AutoRiding => mountTravel != null && mountTravel.TryRead(HorseSubject, out var seat) && seat.autoTravel;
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
            if (!RequestMountOrder()) Say(GameStrings.Get("notice.mount_need_calm_horse"));
        }

        private void ToggleAutoRide()
        {
            if (!Mounted || !Session.IsField || recovering || mountTravel == null) return;
            if (AutoRiding) { CancelAutoRide(notify: true); return; }
            if (!TryGetWaypointWorld(out var target))
            {
                Say(GameStrings.Get("notice.autoride_no_waypoint"));
                return;
            }
            if (mountTravel.TryOrder(new ActionExecutionId(TravellerSubject, ++sessionExecution), HorseSubject, AgentTick,
                RideOrder.StartWaypoint, AgentPoint(target))) Say(GameStrings.Get("notice.autoride_started"));
        }

        internal void CancelAutoRide(bool notify = false)
        {
            bool wasActive = AutoRiding;
            mountTravel?.InvalidateWaypoint(HorseSubject);
            if (notify && wasActive) Say(GameStrings.Get("notice.autoride_cancelled"));
        }

        private GameplayInputFrame TravelInput(GameplayInputFrame input)
        {
            if (Exhausted && input.Sprint)
                input = new GameplayInputFrame(input.Move, input.Pointer, input.Attack, input.Aim, input.DrawPressed,
                    input.DrawReleased, input.Jump, false, input.Pause, input.Dodge);
            return MountMotorInput(input);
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
            if (horse.gameObject.activeSelf != active) horse.gameObject.SetActive(active);
            StepMountTravel();
        }
    }
}
