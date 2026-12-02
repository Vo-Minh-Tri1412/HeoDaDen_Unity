using System;
using UnityEngine;
namespace MochiGrove.PlayerFoundation.Contracts
{
    public interface IPlayerFoundation
    {
        PlayerViewState State { get; }
        IPlayerMapSource Map { get; }
        Texture EquipmentPreview { get; }
        event Action Changed;
        PlayerCommandResult SetPanel(PlayerPanel panel);
        PlayerCommandResult UseItem(string itemId);
        /// <summary>Use one unit of a specific placed item (inventory panel "Use" button).</summary>
        PlayerCommandResult UseInstance(string instanceId);
        /// <summary>One-key use from the Tab radial wheel; only body-pocket items.</summary>
        PlayerCommandResult QuickUse(string instanceId);
        /// <summary>Move (part of) a placed item to a cell of any visible container. Dropping onto an equal stack merges.</summary>
        PlayerCommandResult MoveItem(string instanceId, int quantity, string containerId, int x, int y, bool rotated);
        /// <summary>Put (part of) a placed item on the ground at the player's feet.</summary>
        PlayerCommandResult DropItem(string instanceId, int quantity);
        PlayerCommandResult Equip(string itemId);
        PlayerStats PreviewEquipment(string itemId);
        PlayerCommandResult Unequip(EquipmentSlot slot);
        PlayerCommandResult UnlockSpell(string spellId);
        PlayerCommandResult AssignHotbar(int slot, HotbarKind kind, string id);
        PlayerCommandResult ActivateHotbar(int slot);
        PlayerCommandResult TryRest();
        PlayerCommandResult SetWaypoint(Vector2 uv);
        PlayerCommandResult ClearWaypoint();
        void RotateEquipmentPreview(float degrees);
        void SetEquipmentPreviewZoom(float scale);
        void ResetEquipmentPreview();
        PlayerCommandResult Save();
    }
}
