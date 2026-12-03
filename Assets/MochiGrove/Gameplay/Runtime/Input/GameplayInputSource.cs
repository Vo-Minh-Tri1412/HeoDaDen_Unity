using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
namespace MochiGrove.Gameplay.Runtime.Input
{
    public sealed class GameplayInputSource : IDisposable
    {
        private readonly InputModeRouter router;
        private readonly InputAction move, look, attack, aim, draw, jump, sprint, pause, dodge;
        private readonly InputActionMap gameplay;
        private bool releaseAttack, releaseDraw, releaseJump, releaseDodge;
        private bool disposed;
        public InputActionAsset Actions { get; }
        public bool DrawHeld => PhysicalHeld(draw);
        public bool DrawReleased => draw.WasReleasedThisFrame();

        public GameplayInputSource(GameplayInputBindings bindings, InputModeRouter inputRouter)
        {
            bindings.Validate(); router = inputRouter ?? throw new ArgumentNullException(nameof(inputRouter));
            Actions = UnityEngine.Object.Instantiate(bindings.Actions);
            move = Resolve(bindings.Move); look = Resolve(bindings.Look); attack = Resolve(bindings.Attack);
            aim = Resolve(bindings.Aim); draw = Resolve(bindings.Draw); jump = Resolve(bindings.Jump);
            sprint = Resolve(bindings.Sprint); pause = Resolve(bindings.Pause); gameplay = move.actionMap;
            dodge = bindings.Dodge ? Resolve(bindings.Dodge) : null;
            Actions.Disable(); gameplay.Enable(); pause.actionMap.Enable();
            router.Changed += ChangeMode;
            ChangeMode(router.Mode);
        }

        private InputAction Resolve(InputActionReference reference) => Actions.FindAction(reference.action.id.ToString(), true);

        private void ChangeMode(InputMode mode)
        {
            releaseAttack |= PhysicalHeld(attack); releaseDraw |= PhysicalHeld(draw); releaseJump |= PhysicalHeld(jump);
            releaseDodge |= PhysicalHeld(dodge);
            if (mode == InputMode.UI) gameplay.Disable(); else gameplay.Enable();
        }

        public GameplayInputFrame Read()
        {
            if (disposed) throw new ObjectDisposedException(nameof(GameplayInputSource));
            if (!PhysicalHeld(attack)) releaseAttack = false;
            if (!PhysicalHeld(draw)) releaseDraw = false;
            if (!PhysicalHeld(jump)) releaseJump = false;
            if (!PhysicalHeld(dodge)) releaseDodge = false;
            bool enabled = router.Mode != InputMode.UI;
            return new GameplayInputFrame(enabled ? move.ReadValue<Vector2>() : Vector2.zero,
                enabled ? look.ReadValue<Vector2>() : Vector2.zero,
                enabled && !releaseAttack && attack.WasPressedThisFrame(), enabled && aim.IsPressed(),
                enabled && !releaseDraw && draw.WasPressedThisFrame(),
                enabled && router.Mode == InputMode.Drawing && draw.WasReleasedThisFrame(),
                enabled && !releaseJump && jump.WasPressedThisFrame(), enabled && sprint.IsPressed(), pause.WasPressedThisFrame(),
                enabled && !releaseDodge && dodge?.WasPressedThisFrame() == true);
        }

        private static bool PhysicalHeld(InputAction action)
        {
            if (action == null) return false;
            // Action state is reset by disabling its map. Physical controls retain held-button state.
            foreach (var control in action.controls) if (control is ButtonControl button && button.isPressed) return true;
            return false;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true; router.Changed -= ChangeMode; Actions.Disable();
            if (Application.isPlaying) UnityEngine.Object.Destroy(Actions); else UnityEngine.Object.DestroyImmediate(Actions);
        }
    }
}
