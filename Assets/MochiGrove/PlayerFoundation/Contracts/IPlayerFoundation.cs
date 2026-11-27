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
