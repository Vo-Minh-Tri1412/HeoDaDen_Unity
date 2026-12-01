using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost
    {
        [SerializeField] private FoundationItem rawMeat, cookedMeat, hide;
        [SerializeField] private Transform horse;
        [SerializeField] private WildlifeActor[] wildlife;
        private ExpeditionSupplies supplies;
        private bool cargoOpen, ridingPose;
        private float modelFootY;
        private float mountSpeedMultiplier = 1f;
        internal bool CargoOpen => cargoOpen && NearHorse && Session.IsField;
        internal IReadOnlyList<SupplyStack> Cargo => supplies?.Cargo ?? Array.Empty<SupplyStack>();
        internal BackpackLocation Backpack => Session.Expedition?.State.backpack ?? BackpackLocation.Worn;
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
            supplies = new ExpeditionSupplies(inventory, Session.Expedition, tuning.expedition);
            modelFootY = actor.ModelRoot.localPosition.y;
            foreach (var animal in wildlife)
            {
                animal.Bind(Session);
                animal.gameObject.SetActive(Session.IsField);
            }
            horse.position = Session.Expedition.State.mount;
            horse.gameObject.SetActive(Session.IsField);
            ApplyRiding();
        }

        private void ReadExpeditionInput()
        {
            if (supplies == null) return;
            if (!sandbox && commands.Pressed(MissionAction.Eat))
            {
                if (supplies.UseQuick(cookedMeat, vitals)) Say("Ate cooked meat.");
                else Say(sandbox ? "Place raw meat beside fire first." : "Need to cook meat at camp first.");
            }
            if (!Session.IsField) return;
            if (commands.Pressed(MissionAction.Backpack)) ToggleBackpack();
            if (commands.Pressed(MissionAction.Mount)) ToggleMount();
            if (commands.Pressed(MissionAction.Cargo))
            {
                if (NearHorse && !Mounted)
                {
                    cargoOpen = !cargoOpen;
                    inventoryOpen = false;
                    mapOpen = false;
                }
                else Say("Dismount and stand beside saddlebags to check horse cargo.");
            }
            if (cargoOpen && NearHorse && !Mounted)
            {
                if (commands.Pressed(MissionAction.Deposit)) MoveSupply(true);
                if (commands.Pressed(MissionAction.Withdraw)) MoveSupply(false);
            }
        }

        private bool TryPickupWildlife()
        {
            if (supplies == null || !Session.IsField || Mounted) return false;
            WildlifeRecord nearest = null;
            float distance = 2.5f * 2.5f;
            foreach (var animal in wildlife)
            {
                var record = animal.Record;
                if (record == null || record.health > 0 || record.remaining.Length == 0) continue;
                float separation = (record.position - actor.transform.position).sqrMagnitude;
                if (separation < distance) { distance = separation; nearest = record; }
            }
            if (nearest == null) return false;
            if (supplies.Pickup(nearest))
            {
                Say(sandbox ? "Picked up raw meat and hide." : "Picked up raw meat and hide. Visit a camp to cook.");
                foreach (var animal in wildlife)
                    if (animal.Record == nearest) animal.ApplyView();
            }
            else Say("Personal inventory full. Items remain on ground.");
            return true;
        }

        private bool TryCookHuntedFood(Vector3 position)
        {
            if (supplies == null || inventory.Count(rawMeat.Id) == 0) return false;
            if (supplies.Cook(rawMeat, cookedMeat) != PlayerCommandResult.Ok)
            {
                Say("Not enough space for cooked meat.");
                return true;
            }
            Session.FireAt(position, true, ate: false);
            Say("Cooked meat. Press 4 to eat.");
            return true;
        }

        private bool ConsumeLegacyRation()
        {
            if (!inventory.Consume(ration.Id)) return false;
            vitals.Consume(ration, inventory.Stats);
            return true;
        }

        private void MoveSupply(bool deposit)
        {
            bool moved = supplies.Transfer(hide.Id, deposit);
            Say(moved ? (deposit ? "Stored hide in horse cargo." : "Retrieved hide into backpack.") :
                "Wear your backpack with hide and space available in destination.");
        }

        private void ToggleBackpack()
        {
            var state = Session.Expedition.State;
            var site = NearestSite;
            bool atCamp = site && site.Kind == MissionSiteKind.Camp;
            bool atMount = NearHorse && !Mounted;
            if (state.backpack == BackpackLocation.Worn && (atCamp || atMount))
                state.backpack = atMount ? BackpackLocation.Mount : BackpackLocation.Camp;
            else if (state.backpack == BackpackLocation.Camp && atCamp ||
                     state.backpack == BackpackLocation.Mount && atMount)
                state.backpack = BackpackLocation.Worn;
            else { Say("Press B at camp or beside saddlebags to store/equip backpack."); return; }
            if (!supplies.PersonalAccess) inventoryOpen = false;
            Say(supplies.PersonalAccess ? "Backpack equipped." : "Backpack stored. Personal inventory is currently inaccessible.");
        }

        private void ToggleMount()
        {
            var state = Session.Expedition.State;
            if (state.mounted) state.mounted = false;
            else if (NearHorse && state.mountAlarmUntil <= Session.Data.clock && Session.Data.stage == MissionStage.Campaign)
            {
                state.mounted = true;
                Place(horse.position + Vector3.up * .08f);
            }
            else { Say("Stand near a calm horse to mount."); return; }
            actor.Interaction.Cancel();
            cargoOpen = false;
            ApplyRiding();
            Say(state.mounted ? "Mounted. Hold Shift to gallop (uses stamina)." : "Dismounted.");
        }

        private GameplayInputFrame TravelInput(GameplayInputFrame input)
        {
            if (!Mounted) return input;
            bool moving = input.Move.sqrMagnitude > .001f;
            var state = Session.Expedition.State;
            var profile = tuning.expedition;
            bool sprint = input.Sprint && state.mountStamina > 1 && state.mountAlarmUntil <= Session.Data.clock;
            mountSpeedMultiplier = profile.mountSpeed / (1 + Session.Expedition.CargoUnits * .045f);
            actor.Motor.SetSpeedMultiplier(mountSpeedMultiplier);
            bool aiming = input.Aim && !moving;
            return new GameplayInputFrame(input.Move, input.Pointer, false, aiming,
                input.DrawPressed && aiming, input.DrawReleased, false, sprint, input.Pause);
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
            if (!sandbox) Session.Expedition.Tick(dt, Session.TryEggPosition(out _));
            bool active = Session.IsField;
            foreach (var animal in wildlife)
            {
                bool shouldSimulate = active && (!sandbox || field.World.IsReadyAt(animal.Record.position));
                if (animal.gameObject.activeSelf != shouldSimulate) animal.gameObject.SetActive(shouldSimulate);
                if (!shouldSimulate) continue;
                if (sandbox) animal.StepSandbox(sandbox, field, actor.transform.position, dt, blockers);
                else animal.Step(actor.transform.position, dt, blockers);
            }
            if (horse.gameObject.activeSelf != active) horse.gameObject.SetActive(active);
            if (!active) return;
            if (Mounted && Session.Data.stage != MissionStage.Campaign)
            {
                state.mounted = false;
                ApplyRiding();
            }

            var away = state.mount - Session.Data.titan;
            away.y = 0;
            bool alarm = away.sqrMagnitude < profile.mountAlarmRange * profile.mountAlarmRange;
            if (alarm && state.mountAlarmUntil <= Session.Data.clock)
                Say("Horse spooked. Check surroundings.");
            if (alarm) state.mountAlarmUntil = Session.Data.clock + profile.mountAlarmSeconds;
            if (Mounted)
            {
                var foot = actor.transform.position;
                if (field && field.TrySurface(foot, out var ground)) foot.y = ground.point.y;
                else if (!field) foot.y = 0;
                state.mount = foot;
                horse.rotation = actor.transform.rotation;
                float speed = actor.Motor.HorizontalSpeed;
                state.mountStamina = Mathf.Clamp(state.mountStamina + dt *
                    (speed > actor.BaseWalkSpeed * mountSpeedMultiplier + .5f ? -profile.staminaDrain : profile.staminaRecovery), 0, 100);
            }
            else
            {
                state.mountStamina = Mathf.Min(100, state.mountStamina + dt * profile.staminaRecovery);
                if (alarm && away.sqrMagnitude > .01f)
                {
                    Vector3 next = state.mount + away.normalized * (2 * dt);
                    if (CanEnter(next))
                    {
                        if (field && field.TrySurface(next, out var ground)) state.mount = ground.point;
                        else if (!field && Physics.Raycast(next + Vector3.up, Vector3.down, 1.3f, blockers))
                            state.mount = next;
                    }
                }
            }
            horse.position = state.mount;
            if (!NearHorse || Mounted) cargoOpen = false;
        }
    }
}
