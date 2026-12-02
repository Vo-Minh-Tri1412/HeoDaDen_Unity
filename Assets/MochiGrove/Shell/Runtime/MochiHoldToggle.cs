using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;

namespace MochiGrove.Shell.Runtime
{
    public sealed class MochiHoldToggle : InputBindingComposite<float>
    {
        [InputControl(layout = "Button")] public int binding;
        public bool toggle;
        private bool wasPressed, active;

        public override float ReadValue(ref InputBindingCompositeContext context)
        {
            bool pressed = context.ReadValueAsButton(binding);
            if (!toggle) return pressed ? 1 : 0;
            if (pressed && !wasPressed) active = !active;
            wasPressed = pressed;
            return active ? 1 : 0;
        }

        public override float EvaluateMagnitude(ref InputBindingCompositeContext context) => ReadValue(ref context);
    }
}
