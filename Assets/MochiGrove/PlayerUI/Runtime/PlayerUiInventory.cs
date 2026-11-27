using System;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiInventory
    {
        private const int Columns = 9;
        private const int Rows = 5;
        private readonly PlayerUiSlot[] _slots = new PlayerUiSlot[Columns * Rows];
        private readonly PlayerUiItemDetails _details;
        private readonly PlayerUiControl _use, _equip, _prev, _next;
        private readonly PlayerUiBar _health, _mana;
        private readonly Text _pageText, _empty;
        private readonly PlayerUiBar[] _needs;
        private readonly Action<PlayerUiCommand> _command;
        private PlayerUiState _state;
        private string _selected;
        private int _page;

        internal PlayerUiInventory(PlayerUiLayout ui, RectTransform root, Action<PlayerUiCommand> command)
        {
            _command = command;
            ui.Heading(root, "I N V E N T O R Y", 42, 112, 850, 24);
            var bag = ui.Frame(root, "InventoryGrid", 41, 164, 1050, 615, true).transform;
            for (int i = 0; i < _slots.Length; i++)
            {
                int slot = i;
                _slots[i] = new PlayerUiSlot(ui, bag, "Item" + (i + 1), 15 + i % Columns * 113, 16 + i / Columns * 111,
                    104, 101, () => Select(slot));
            }
            _empty = ui.Label(bag, "EmptyInventory", "Inventory is empty", 170, 226, 710, 41, 20, TextAnchor.MiddleCenter);
            _prev = ui.Button(bag, "PreviousPage", "‹", 426, 572, 45, 30, () => Page(-1));
            _next = ui.Button(bag, "NextPage", "›", 580, 572, 45, 30, () => Page(1));
            _pageText = ui.Label(bag, "Page", "", 471, 572, 109, 30, 15, TextAnchor.MiddleCenter);
            var stats = ui.Frame(root, "InventoryVitals", 1126, 164, 505, 218).transform;
            _health = new PlayerUiBar(ui, stats, "HP", "stat_hp", "♥", 12, 12, 481, 42, ui.Pink);
            _mana = new PlayerUiBar(ui, stats, "MP", "stat_mp", "◆", 12, 61, 481, 42, ui.Cyan);
            _needs = PlayerUiHud.BuildNeeds(ui, stats, 12, 113, 232, 42, false);
            ui.Heading(root, "I T E M   D E T A I L S", 1126, 398, 505);
            _details = new PlayerUiItemDetails(ui, root, "ItemDetails", 1126, 429, 505, 350);
            _use = ui.Button(root, "UseItem", "Use", 1457, 732, 151, 33,
                () => command(new PlayerUiCommand(PlayerUiCommandKind.UseItem, _selected)));
            _equip = ui.Button(root, "EquipItem", "Equip", 1457, 732, 151, 33,
                () => command(new PlayerUiCommand(PlayerUiCommandKind.Equip, _selected)));
            PlayerUiLayout.Line(root, 39, 859, 1592, ui.Edge);
            ui.Label(root, "BackHint", "Esc   Back", 1341, 871, 289, 39, 15, TextAnchor.MiddleRight);
        }

        internal void Render(PlayerUiState state)
        {
            _state = state;
            int pages = Mathf.Max(1, Mathf.CeilToInt((float)state.Inventory.Length / _slots.Length));
            _page = Mathf.Clamp(_page, 0, pages - 1);
            _prev.interactable = _page > 0;
            _next.interactable = _page + 1 < pages;
            _pageText.text = $"{_page + 1} / {pages}";
            _empty.enabled = state.Inventory.Length == 0;
            PlayerUiHud.RenderVitals(_health, _mana, state);
            PlayerUiHud.RenderNeeds(_needs, state.Needs);
            PlayerUiEntry selected = null;
            for (int i = 0; i < _slots.Length; i++)
            {
                var item = At(i);
                bool picked = item != null && item.Id == _selected;
                if (picked) selected = item;
                _slots[i].Render(item, picked, item != null);
            }
            _details.Render(selected, "Select an item");
            _use.gameObject.SetActive(selected?.CanUse == true);
            _equip.gameObject.SetActive(selected?.CanEquip == true);
        }

        private PlayerUiEntry At(int slot)
        {
            int index = _page * _slots.Length + slot;
            return index < _state.Inventory.Length ? _state.Inventory[index] : null;
        }

        internal void Assign(int slot)
        {
            if (_state == null) return;
            var item = Array.Find(_state.Inventory, entry => entry != null && entry.Id == _selected);
            if (item?.CanUse == true)
                _command(new PlayerUiCommand(PlayerUiCommandKind.AssignItem, item.Id, slot));
        }

        private void Select(int slot)
        {
            _selected = At(slot)?.Id;
            Render(_state);
        }

        private void Page(int delta)
        {
            _page += delta;
            _selected = null;
            Render(_state);
        }
    }
}
