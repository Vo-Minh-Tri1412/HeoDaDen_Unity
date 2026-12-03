using UnityEngine.InputSystem;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiActionBindings
    {
        private static readonly string[] HotbarNames =
            { "First", "Second", "Third", "Hotbar4", "Hotbar5", "Hotbar6", "Hotbar7", "Hotbar8" };

        internal InputActionMap Map { get; }
        internal readonly InputAction CancelDrag, Secondary, RotateItem, Split, Unequip, PreviousTab, NextTab;
        internal readonly InputAction RotateAvatar, Point, QuickWheel, Navigate, CenterMap, MapWaypoint, MapFilters;
        private readonly InputAction[] hotbar = new InputAction[HotbarNames.Length];

        internal PlayerUiActionBindings(InputActionAsset training, InputActionAsset mission)
        {
            Map = training.FindActionMap("UI", true);
            CancelDrag = Map.FindAction("CancelInventoryDrag", true);
            Secondary = Map.FindAction("Secondary", true);
            RotateItem = Map.FindAction("RotateItem", true);
            Split = Map.FindAction("Split", true);
            Unequip = Map.FindAction("Unequip", true);
            PreviousTab = Map.FindAction("PreviousTab", true);
            NextTab = Map.FindAction("NextTab", true);
            RotateAvatar = Map.FindAction("RotateAvatar", true);
            Point = Map.FindAction("Point", true);
            Navigate = Map.FindAction("Navigate", true);
            CenterMap = Map.FindAction("CenterMap", true);
            MapWaypoint = Map.FindAction("MapWaypoint", true);
            MapFilters = Map.FindAction("MapFilters", true);
            QuickWheel = mission?.FindAction("QuickWheel");
            for (int i = 0; i < hotbar.Length; i++) hotbar[i] = mission?.FindAction(HotbarNames[i]);
        }

        internal int PressedHotbar()
        {
            for (int i = 0; i < hotbar.Length; i++)
                if (hotbar[i]?.WasPerformedThisFrame() == true) return i;
            return -1;
        }
    }
}
