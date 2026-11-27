using System;
using System.Collections;
using System.Linq;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class MissionVerification
    {
        private const string RawId = "mission.raw-meat";
        private const string CookedId = "mission.cooked-meat";
        private const string HideId = "mission.hide";
        private static bool ForageRun => System.Environment.GetCommandLineArgs().Contains("-titanForage");

        private IEnumerator VerifyExpedition()
        {
            if (!Check(host.Session.Expedition != null && host.Wildlife.Length >= 2,
                "expedition authored content loaded")) yield break;

            host.Place(host.Horse.position + Vector3.left * 2 + Vector3.up * .1f);
            yield return new WaitForSecondsRealtime(.25f);
            yield return Tap(Key.H);
            if (!Check(host.Mounted, "mount near saddled horse")) yield break;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D, Key.LeftShift));
            yield return new WaitForSecondsRealtime(.75f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            if (!Check(host.Session.Expedition.State.mountStamina < 100, "mounted sprint spends stamina")) yield break;
            yield return Tap(Key.H);
            yield return Tap(Key.B);
            yield return Tap(Key.I);
            if (!Check(!host.Mounted && host.Backpack == BackpackLocation.Mount && !host.InventoryOpen && !host.Inventory.Any(),
                "backpack stowed on mount denies personal inventory")) yield break;

            var animal = host.Wildlife[0];
            yield return Fight(animal.transform, () => animal.Record.health == 0, 15, "native melee kills a live forager");
            if (failed) yield break;
            if (!Check(animal.Record.remaining.Length == 2 && host.SupplyCount(RawId) == 0,
                "corpse drops a finite food/material batch in world")) yield break;
            yield return Shot("01-corpse-drop.png");
            yield return Tap(Key.E);
            yield return Tap(Key.E);
            if (!Check(animal.Record.remaining.Length == 0 && host.SupplyCount(RawId) == 1 &&
                host.SupplyCount(HideId) == 1 && !host.InventoryOpen, "pickup without backpack and retry cannot duplicate"))
                yield break;
            yield return At(MissionSiteKind.Camp);
            yield return Tap(Key.Digit2);
            if (!Check(host.SupplyCount(RawId) == 0 && host.SupplyCount(CookedId) == 1,
                "camp atomically converts raw meat to edible item")) yield break;
            float hunger = host.Vitals.Hunger;
            yield return Tap(Key.Digit4);
            if (!Check(host.SupplyCount(CookedId) == 0 && host.Vitals.Hunger > hunger,
                "quick eat restores hunger even with backpack stowed")) yield break;
            yield return Shot("02-cooked-and-ate.png");

            host.Place(host.Horse.position + Vector3.left * 2 + Vector3.up * .1f);
            yield return new WaitForSecondsRealtime(.25f);
            yield return Tap(Key.O);
            yield return Tap(Key.J);
            if (!Check(host.CargoOpen && host.Cargo.Count == 0 && host.SupplyCount(HideId) == 1,
                "cargo opens independently but transfers cannot bypass backpack")) yield break;
            yield return Tap(Key.B);
            yield return Tap(Key.J);
            if (!Check(host.Cargo.Count == 1 && host.SupplyCount(HideId) == 0,
                "one material transferred to separate mount cargo")) yield break;
            yield return Tap(Key.K);
            if (!Check(host.Cargo.Count == 0 && host.SupplyCount(HideId) == 1,
                "atomic cargo withdrawal restores exactly one material")) yield break;
            yield return Tap(Key.J);
            yield return Tap(Key.B);
            yield return Shot("03-mount-cargo.png");

            var unclaimed = host.Wildlife[1];
            yield return Fight(unclaimed.transform, () => unclaimed.Record.health == 0, 15, "second finite corpse remains in world");
            if (failed) yield break;
            yield return VerifyExpeditionReactions();
            if (failed) yield break;
            Check(host.Save(), "save wildlife, retained drops, backpack and cargo together");
        }

        private IEnumerator VerifyExpeditionReactions()
        {
            var mission = host.Session;
            var expedition = mission.Expedition;
            Vector3 initialTitan = mission.Data.titan;
            Vector3 parked = expedition.State.mount;
            mission.SetTitan(parked + Vector3.forward * 12, false);
            yield return Wait(() => expedition.State.mountAlarmUntil > mission.Data.clock &&
                Vector3.Distance(expedition.State.mount, parked) > .4f, 4, "unmounted horse reacts to nearby Titan");
            if (failed) yield break;
            mission.SetTitan(initialTitan, false);

            const int fieldEgg = 2;
            var forager = host.Wildlife[2];
            Vector3 position = mission.Tuning.eggSlots[fieldEgg];
            forager.Record.position = position + Vector3.right * 7;
            forager.ApplyView();
            yield return At(MissionSiteKind.Egg, fieldEgg);
            yield return Tap(Key.E);
            host.Place(position + Vector3.left * 16 + Vector3.up * .1f);
            yield return Wait(() => expedition.State.eggsEatenByWildlife == 1 && mission.Data.eggSlot == -1, 9,
                "wildlife follows warm egg scent and eats the actual lure before Titan");
        }

        private bool VerifyReloadedExpedition()
        {
            if (!Check(host.Session.Capture().schemaVersion == MissionSnapshot.Version &&
                host.Wildlife.Length >= 2 && host.Wildlife[0].Record.health == 0 &&
                host.Wildlife[0].Record.remaining.Length == 0 &&
                host.Wildlife[1].Record.health == 0 && host.Wildlife[1].Record.remaining.Length == 2 &&
                host.Backpack == BackpackLocation.Mount && !host.Mounted &&
                host.Cargo.Count == 1 && host.Cargo[0].id == HideId && host.Cargo[0].quantity == 1 &&
                host.Session.Expedition.State.eggsEatenByWildlife == 1 &&
                host.SupplyCount(HideId) == 0 && host.SupplyCount(RawId) == 0 && host.SupplyCount(CookedId) == 0 &&
                !host.Inventory.Any(), "reload preserves looted and unlooted corpses and separates stores")) return false;
            return true;
        }
    }
}
