using MochiGrove.Shell.Runtime;
using NUnit.Framework;
using UnityEngine.InputSystem;

namespace MochiGrove.Shell.Tests.EditMode
{
    public sealed class ModifierBindingTests : InputTestFixture
    {
        [Test]
        public void ShiftedTriggerNeverStartsPlainAttackWhenShoulderIsReleasedFirst()
        {
            MochiUnmodified.Register();
            var pad = InputSystem.AddDevice<Gamepad>();
                using var attack = new InputAction(type: InputActionType.Button);
                attack.AddCompositeBinding("MochiUnmodified")
                    .With("Modifier", "<Gamepad>/rightShoulder")
                    .With("Binding", "<Gamepad>/rightTrigger");
                using var draw = new InputAction(type: InputActionType.Button);
                draw.AddCompositeBinding("MochiUnmodified(shifted=true)")
                    .With("Modifier", "<Gamepad>/rightShoulder")
                    .With("Binding", "<Gamepad>/rightTrigger");
                attack.Enable();
                draw.Enable();

                Press(pad.rightShoulder);
                Set(pad.rightTrigger, 1);
                Assert.That(draw.IsPressed(), Is.True);
                Assert.That(attack.IsPressed(), Is.False);

                Release(pad.rightShoulder);
                Assert.That(draw.IsPressed(), Is.False);
                Assert.That(attack.IsPressed(), Is.False);

                Set(pad.rightTrigger, 0);
                Set(pad.rightTrigger, 1);
                Assert.That(attack.IsPressed(), Is.True);
                Assert.That(draw.IsPressed(), Is.False);
        }
    }
}
