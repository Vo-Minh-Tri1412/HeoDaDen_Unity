using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;

namespace MochiGrove.Shell.Runtime
{
    // Route each press by the modifier state at its start. Releasing the modifier
    // ends a shifted hold without turning it into a plain press.
    public sealed class MochiUnmodified : InputBindingComposite<float>
    {
        [InputControl(layout = "Button")] public int modifier;
        [InputControl(layout = "Button")] public int binding;
        public bool shifted;
        private bool down;
        private bool accepted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Register()
        {
            InputSystem.RegisterBindingComposite<MochiUnmodified>();
            InputSystem.RegisterBindingComposite<MochiHoldToggle>();
            InputSystem.RegisterProcessor<MochiStickLook>();
        }

        public override float ReadValue(ref InputBindingCompositeContext context)
        {
            float value = context.ReadValue<float>(binding);
            bool pressed = context.ReadValueAsButton(binding);
            bool modifierDown = context.ReadValueAsButton(modifier);
            if (!pressed)
            {
                down = false;
                accepted = false;
                return 0;
            }
            if (!down) accepted = modifierDown == shifted;
            down = true;
            accepted &= modifierDown == shifted;
            return accepted ? value : 0;
        }

        public override float EvaluateMagnitude(ref InputBindingCompositeContext context) => ReadValue(ref context);
    }
}
