using System;
using UnityEngine.InputSystem;
namespace MochiGrove.TitanMission.Integration
{
    internal sealed class MissionInput : IDisposable
    {
        private readonly InputActionMap map = new InputActionMap("The Blue");
        private readonly InputAction[] actions;
        private readonly InputAction shift, drawHeld;

        internal MissionInput()
        {
            string[] keys = { "e", "f", "m", "i", "f5", "1", "2", "3", "r", "4", "b", "o", "j", "k", "h", "g", "leftCtrl", "space", "z", "x", "5", "6", "7", "8", "c", "v", "y", "t" };
            actions = new InputAction[keys.Length];
            for (int i = 0; i < keys.Length; ++i)
                actions[i] = map.AddAction(((MissionAction)i).ToString(), InputActionType.Button, "<Keyboard>/" + keys[i]);
            shift = map.AddAction("Alternate modifier", InputActionType.Button, "<Keyboard>/leftShift");
            shift.AddBinding("<Keyboard>/rightShift");
            drawHeld = map.AddAction("Alternate cast hold", InputActionType.Button, "<Keyboard>/q");
            map.Enable();
        }

        internal bool Pressed(MissionAction action) => actions[(int)action].WasPressedThisFrame();
        internal bool Held(MissionAction action) => actions[(int)action].IsPressed();
        internal bool AlternateModifier => shift.IsPressed();
        internal bool AlternateCast => AlternateModifier && drawHeld.IsPressed() && Pressed(MissionAction.Interact);
        internal int PressedHotbar()
        {
            for (int slot = 1; slot <= 8; slot++)
            {
                MissionAction key = slot switch
                {
                    1 => MissionAction.First, 2 => MissionAction.Second, 3 => MissionAction.Third, 4 => MissionAction.Eat,
                    _ => MissionAction.Hotbar5 + (slot - 5)
                };
                if (Pressed(key)) return slot;
            }
            return 0;
        }
        internal float OrbVertical => (actions[(int)MissionAction.Rise].IsPressed() ? 1 : 0) -
            (actions[(int)MissionAction.Descend].IsPressed() ? 1 : 0);
        internal void ScopeDevices(Keyboard keyboard, Mouse mouse) => map.devices = new InputDevice[] { keyboard, mouse };
        public void Dispose() { map.Disable(); map.Dispose(); }
    }
}
