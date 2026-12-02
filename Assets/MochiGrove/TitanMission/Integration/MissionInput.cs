using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MochiGrove.TitanMission.Integration
{
    internal sealed class MissionInput : IDisposable
    {
        private const string MapName = "The Blue";
        private static readonly string[] DefaultPaths =
        {
            "<Keyboard>/e", "<Keyboard>/f", "<Keyboard>/m", "<Keyboard>/i", "<Keyboard>/f5",
            "<Keyboard>/1", "<Keyboard>/2", "<Keyboard>/3", "<Keyboard>/r", "<Keyboard>/4",
            "<Keyboard>/b", "<Keyboard>/o", "<Keyboard>/j", "<Keyboard>/k", "<Keyboard>/h",
            "<Keyboard>/g", "<Keyboard>/leftCtrl", "<Keyboard>/space", "<Keyboard>/x",
            "<Keyboard>/5", "<Keyboard>/6", "<Keyboard>/7", "<Keyboard>/8",
            "<Keyboard>/c", "<Keyboard>/v", "<Keyboard>/t",
            "<Keyboard>/tab", "<Keyboard>/z"
        };

        private readonly InputActionAsset ownedAsset;
        private readonly InputActionMap map;
        private readonly bool ownsMap;
        private readonly InputAction[] actions;
        private readonly InputAction shift, drawHeld;

        internal MissionInput(InputActionAsset asset = null)
        {
            var names = (MissionAction[])Enum.GetValues(typeof(MissionAction));
            actions = new InputAction[names.Length];

            if (asset != null)
            {
                ownedAsset = UnityEngine.Object.Instantiate(asset);
                map = ownedAsset.FindActionMap(MapName, throwIfNotFound: false)
                    ?? (ownedAsset.actionMaps.Count > 0 ? ownedAsset.actionMaps[0] : null);
            }

            if (map == null)
            {
                if (asset == null)
                    Debug.LogWarning("[Titan Mission] MissionControls InputActionAsset is not assigned; using built-in default bindings.");
                else
                    Debug.LogWarning($"[Titan Mission] Action map '{MapName}' not found in '{asset.name}'; using built-in default bindings.");
                map = new InputActionMap(MapName);
                ownsMap = true;
            }

            for (int i = 0; i < names.Length; ++i)
            {
                string actionName = names[i].ToString();
                actions[i] = map.FindAction(actionName, throwIfNotFound: false)
                    ?? map.AddAction(actionName, InputActionType.Button, DefaultPaths[i]);
            }

            shift = map.FindAction("AlternateModifier", throwIfNotFound: false)
                ?? map.FindAction("Alternate modifier", throwIfNotFound: false);
            if (shift == null)
            {
                shift = map.AddAction("AlternateModifier", InputActionType.Button, "<Keyboard>/leftShift");
                shift.AddBinding("<Keyboard>/rightShift");
            }

            drawHeld = map.FindAction("AlternateCastHold", throwIfNotFound: false)
                ?? map.FindAction("Alternate cast hold", throwIfNotFound: false)
                ?? map.AddAction("AlternateCastHold", InputActionType.Button, "<Keyboard>/q");

            map.Enable();
        }

        internal bool Pressed(MissionAction action) => actions[(int)action].WasPressedThisFrame();
        internal bool Held(MissionAction action) => actions[(int)action].IsPressed();
        internal bool AlternateModifier => shift.IsPressed();
        internal bool AlternateCast => AlternateModifier && drawHeld.IsPressed() && Pressed(MissionAction.Interact);

        internal string BindingDisplay(MissionAction action)
        {
            var input = actions[(int)action];
            string display = input.GetBindingDisplayString(InputBinding.DisplayStringOptions.DontIncludeInteractions);
            return string.IsNullOrWhiteSpace(display) ? action.ToString() : display;
        }

        internal int PressedHotbar()
        {
            for (int slot = 1; slot <= 8; slot++)
            {
                MissionAction key = slot switch
                {
                    1 => MissionAction.First, 2 => MissionAction.Second, 3 => MissionAction.Third, 4 => MissionAction.Hotbar4,
                    _ => MissionAction.Hotbar5 + (slot - 5)
                };
                if (Pressed(key)) return slot;
            }
            return 0;
        }

        internal float OrbVertical => (actions[(int)MissionAction.Rise].IsPressed() ? 1 : 0) -
            (actions[(int)MissionAction.Descend].IsPressed() ? 1 : 0);

        public void Dispose()
        {
            map?.Disable();
            if (ownsMap) map?.Dispose();
            if (ownedAsset != null) UnityEngine.Object.Destroy(ownedAsset);
        }
    }
}
