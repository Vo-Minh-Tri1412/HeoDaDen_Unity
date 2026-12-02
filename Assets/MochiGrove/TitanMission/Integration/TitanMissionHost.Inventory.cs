using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Interaction;
using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.Inventory;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerFoundation.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    /// <summary>Grid inventory commands for the UI. Every command re-checks that the containers involved are reachable.</summary>
    public sealed partial class TitanMissionHost
    {
        [SerializeField, Min(.5f)] private float containerReach = 2.5f;
        private readonly List<ContainerView> containerViews = new();

        internal float ContainerReach => containerReach;

        private IReadOnlyList<GridContainer> ReachableContainers() =>
            inventory.Bag.Reachable(actor.transform.position, containerReach, HorseReachable);

        private bool Reachable(GridContainer container)
        {
            foreach (var reachable in ReachableContainers()) if (reachable == container) return true;
            return false;
        }

        private bool TryEntry(string instanceId, out ItemEntry entry)
        {
            entry = Guid.TryParse(instanceId, out var id) ? inventory.Bag.Ledger.Find(id) : null;
            return entry?.Container != null && Reachable(entry.Container);
        }

        public PlayerCommandResult UseInstance(string instanceId)
        {
            if (!TryEntry(instanceId, out var entry)) return PlayerCommandResult.Missing;
            return UseEntry(entry);
        }

        public PlayerCommandResult QuickUse(string instanceId)
        {
            if (!TryEntry(instanceId, out var entry)) return PlayerCommandResult.Missing;
            if (entry.Container != inventory.Bag.Body) return PlayerCommandResult.Locked; // quick use reaches pockets only
            return UseEntry(entry);
        }

        private PlayerCommandResult UseEntry(ItemEntry entry)
        {
            if (!Ready || sandbox.Orb.Active || actor.Interaction.IsCapturing || recovering) return PlayerCommandResult.Busy;
            if (!inventory.Items.TryGetValue(entry.ItemId, out var item) || item.Kind is not (ItemKind.Food or ItemKind.Drink))
                return PlayerCommandResult.Invalid;
            if (!inventory.Bag.Ledger.TryTake(entry, 1)) return PlayerCommandResult.Missing;
            vitals.Consume(item, inventory.Stats);
            Say(GameStrings.Format(item.Kind == ItemKind.Food ? "notice.ate_item" : "notice.drank_item", item.View(1).Name));
            PublishFoundationView();
            return PlayerCommandResult.Ok;
        }

        public PlayerCommandResult MoveItem(string instanceId, int quantity, string containerId, int x, int y, bool rotated)
        {
            if (!Ready || !TryEntry(instanceId, out var entry)) return PlayerCommandResult.Missing;
            if (!inventory.Bag.Ledger.TryGet(containerId, out var target) || !Reachable(target)) return PlayerCommandResult.Locked;
            if (!inventory.Bag.Ledger.TryMove(entry, Mathf.Clamp(quantity, 1, entry.Quantity), target, x, y, rotated))
                return PlayerCommandResult.Full;
            inventory.Bag.Ledger.PruneEmptyPiles();
            PublishFoundationView();
            return PlayerCommandResult.Ok;
        }

        public PlayerCommandResult DropItem(string instanceId, int quantity)
        {
            if (!Ready || !TryEntry(instanceId, out var entry)) return PlayerCommandResult.Missing;
            if (entry.ItemId == TitanSandbox.EggItemId) return PlayerCommandResult.Invalid; // the egg is placed with its own action
            bool ok = inventory.Bag.Drop(entry, Mathf.Clamp(quantity, 1, entry.Quantity), actor.transform.position);
            PublishFoundationView();
            return ok ? PlayerCommandResult.Ok : PlayerCommandResult.Full;
        }

        private IReadOnlyList<ContainerView> BuildContainerViews()
        {
            containerViews.Clear();
            var bag = inventory.Bag;
            var ledger = bag.Ledger;
            foreach (var container in ReachableContainers())
            {
                var location = ledger.LocationOf(container);
                bool personal = location.IsHeldBy(PlayerInventory.Holder);
                if (container.Kind == InventoryKinds.Backpack && personal && panel != PlayerPanel.Inventory) continue;
                var cells = new List<InventoryCellView>(container.Entries.Count);
                foreach (var entry in container.Entries)
                {
                    if (!inventory.Items.TryGetValue(entry.ItemId, out var item)) continue;
                    var spec = ledger.Spec(entry.ItemId);
                    cells.Add(new InventoryCellView(entry.Id.ToString("N"), item.View(entry.Quantity), entry.X, entry.Y,
                        spec.WidthWhen(entry.Rotated), spec.HeightWhen(entry.Rotated), entry.Rotated,
                        item.Kind is ItemKind.Food or ItemKind.Drink));
                }
                containerViews.Add(new ContainerView(container.Id, container.Kind, ContainerTitle(container, location, personal),
                    container.Width, container.Height, personal, cells));
            }
            // Body pockets first so the radial wheel can rely on index 0.
            containerViews.Sort((a, b) => (b.Kind == InventoryKinds.Body).CompareTo(a.Kind == InventoryKinds.Body));
            return containerViews.ToArray();
        }

        internal void AddContainerInteractions(List<WorldInteraction> actions)
        {
            var ledger = inventory?.Bag?.Ledger;
            if (ledger == null) return;
            foreach (var container in ledger.Containers)
            {
                var location = ledger.LocationOf(container);
                if (location.IsHeldBy(PlayerInventory.Holder)) continue;
                var target = container;
                actions.Add(new WorldInteraction(
                    "open.container." + target.Kind,
                    "interact.open_container",
                    () => ContainerInteractionPosition(target),
                    () => !Mounted && SetPanel(PlayerPanel.Inventory) == PlayerCommandResult.Ok,
                    promptArg: () => ContainerTitle(target, ledger.LocationOf(target), false)));
            }
        }

        private Vector3? ContainerInteractionPosition(GridContainer container)
        {
            var ledger = inventory?.Bag?.Ledger;
            if (ledger == null || !ledger.Owns(container) || Mounted) return null;
            var location = ledger.LocationOf(container);
            if (location.IsHeldBy(PlayerInventory.Holder)) return null;
            if (location.InWorld) return location.Position;
            if (location.IsHeldBy(ExpeditionSupplies.HorseHolder) && horse && horse.gameObject.activeSelf)
                return horse.position;
            return null;
        }

        internal static string ContainerTitle(GridContainer container, ContainerLocation location, bool personal) => container.Kind switch
        {
            InventoryKinds.Body => GameStrings.Get("container.body"),
            InventoryKinds.Backpack => GameStrings.Get(personal ? "container.backpack" :
                location.InWorld ? "container.backpack_ground" : "container.backpack_horse"),
            InventoryKinds.Saddlebag => GameStrings.Get("container.saddlebag"),
            InventoryKinds.Pile => GameStrings.Get("container.pile"),
            _ => container.Kind
        };
    }
}
