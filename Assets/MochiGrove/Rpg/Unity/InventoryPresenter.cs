using System.Collections.Generic;
using MochiGrove.Rpg.Runtime;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.Rpg.Unity
{
    public sealed class InventoryPresenter : MonoBehaviour
    {
        [SerializeField] private Transform rowsRoot;
        [SerializeField] private InventoryRow rowPrefab;
        [SerializeField] private Text summary;
        private readonly List<InventoryRow> rows = new List<InventoryRow>();
        private PlayerProfile profile;
        private IReadOnlyDictionary<string, ItemDefinition> catalog;
        private int capacity;

        public void Open(PlayerProfile next, IReadOnlyDictionary<string, ItemDefinition> items, int slotCount)
        {
            Close();
            profile = next;
            catalog = items;
            capacity = slotCount;
            gameObject.SetActive(true);
            Refresh();
            profile.Changed += Refresh;
        }

        public void Close()
        {
            Unsubscribe();
            gameObject.SetActive(false);
        }

        private void OnDisable() => Unsubscribe();

        private void Unsubscribe()
        {
            if (profile != null) profile.Changed -= Refresh;
            profile = null;
            catalog = null;
        }

        private void Refresh()
        {
            var slots = profile.Slots;
            summary.text = slots.Count == 0 ? "Túi trống" : $"Đã dùng {slots.Count}/{capacity} ô";
            for (int i = 0; i < slots.Count; i++)
            {
                if (i == rows.Count) rows.Add(Instantiate(rowPrefab, rowsRoot));
                rows[i].Show(catalog[slots[i].ItemId], slots[i].Quantity);
            }
            for (int i = slots.Count; i < rows.Count; i++) rows[i].gameObject.SetActive(false);
        }
    }
}
