using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.TitanMission.Runtime;

namespace MochiGrove.TitanMission.Integration
{
    internal sealed class ExpeditionSupplies
    {
        private readonly FoundationProgress bag;
        private readonly ExpeditionRules rules;

        internal ExpeditionSupplies(FoundationProgress bag, ExpeditionRules rules, ExpeditionTuning profile)
        {
            this.bag = bag;
            this.rules = rules;
            foreach (var row in rules.State.cargo)
                if (!bag.Items.ContainsKey(row.id)) throw new InvalidDataException("Unrecognized mount cargo item " + row.id);
            foreach (var spawn in profile.wildlife)
                foreach (var row in spawn.species.loot)
                    if (!bag.Items.ContainsKey(row.id)) throw new InvalidOperationException("Loot table item not in the mission catalog " + row.id);
        }

        internal bool PersonalAccess => rules.WearingBackpack;
        internal IEnumerable<KeyValuePair<string, int>> Personal => PersonalAccess
            ? bag.Inventory : Array.Empty<KeyValuePair<string, int>>();
        internal IReadOnlyList<SupplyStack> Cargo => rules.State.cargo;
        internal int Count(string id) => bag.Count(id);

        internal bool Pickup(WildlifeRecord animal) => rules.TransferLoot(animal, rows =>
            bag.TryExchange(Array.Empty<FoundationStack>(), rows.Select(row => new FoundationStack(row.id, row.quantity)).ToArray()) ==
            PlayerCommandResult.Ok);

        internal PlayerCommandResult Cook(FoundationItem ingredient, FoundationItem meal) =>
            bag.TryExchange(new[] { new FoundationStack(ingredient.Id, 1) }, new[] { new FoundationStack(meal.Id, 1) });

        internal bool UseQuick(FoundationItem item, FoundationVitals vitals)
        {
            if (!bag.Consume(item.Id)) return false;
            vitals.Consume(item, bag.Stats);
            return true;
        }

        internal bool Transfer(string itemId, bool toMount)
        {
            if (!PersonalAccess || !bag.Items.ContainsKey(itemId)) return false;
            var proposed = new List<SupplyStack>(rules.State.cargo);
            int index = proposed.FindIndex(row => row.id == itemId);
            if (toMount && rules.CargoUnits >= rules.CargoCapacity || !toMount && index < 0) return false;
            int old = index < 0 ? 0 : proposed[index].quantity;
            int amount = old + (toMount ? 1 : -1);
            if (amount == 0) proposed.RemoveAt(index);
            else if (index < 0) proposed.Add(new SupplyStack(itemId, amount));
            else proposed[index] = new SupplyStack(itemId, amount);
            var cargo = proposed.ToArray();
            var item = new[] { new FoundationStack(itemId, 1) };
            var empty = Array.Empty<FoundationStack>();
            if (bag.TryExchange(toMount ? item : empty, toMount ? empty : item) != PlayerCommandResult.Ok) return false;
            rules.State.cargo = cargo;
            return true;
        }
    }
}
