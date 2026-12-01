using System.Collections;
using System.IO;
using System.Linq;
using MochiGrove.Environment.Integration;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanSandboxProof
    {
        private IEnumerator ProbeWindGust()
        {
            const string wind = "wind-gust-v1";
            var slot = host.State.Hotbar[4];
            if (!Check(slot.Id == wind && slot.Icon, "the fresh Sandbox loadout has the wind spell and its sprite in slot five"))
                yield break;
            yield return Tap(Key.Digit5);
            if (!Check(host.Actor.RemainingCooldownTicks(wind) == 0, "wind can be selected from the hotbar")) yield break;
            var world = host.GetComponent<EnvironmentWorldHost>();
            var props = host.GetComponentsInChildren<MovableWorldObject>(true)
                .OrderBy(prop => prop.GetComponent<Rigidbody>().mass).ToArray();
            if (!Check(props.Length == 2 && props.All(prop => prop.Available), "two different authored props can receive force")) yield break;
            double joules = world.Simulation.AcceptedExternalJoules;
            var pushedSpeeds = new float[props.Length];

            var camera = host.View.Camera;
            for (int i = 0; i < props.Length; i++)
            {
                var target = props[i];
                Vector3 start = target.Center;
                Vector3 approach = Ground(start + Vector3.back * 3f);
                host.Place(approach + Vector3.up * .11f);
                host.Actor.transform.rotation = Quaternion.LookRotation(Vector3.forward);
                host.View.AlignHeading(Vector3.forward);
                yield return Wait(() => host.Actor.Motor.Grounded && target.Speed < .2f, 6, "stands close to an idle movable object");
                if (failed) yield break;

                float mana = host.Actor.Mana;
                float hp = target.TryGetComponent<HealthReceiver>(out var durability) ? durability.CurrentHealth : 0;
                MouseButtons(MouseButton.Right);
                yield return new WaitForSeconds(.35f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q));
                yield return Wait(() => host.Actor.Interaction.IsCapturing, 3, "the same drawing input starts wind");
                if (failed) yield break;
                Vector3 aim = camera.WorldToViewportPoint(start);
                Vector2 delta = new Vector2((aim.x - .5f) * 1080 * camera.aspect, (aim.y - .5f) * 1080);
                if (delta.magnitude < 32) delta.x += 36;
                InputSystem.QueueStateEvent(mouse, new MouseState { delta = delta }.WithButton(MouseButton.Right));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return Wait(() => host.Actor.Mana < mana && host.Actor.Interaction.LastFailure == AbilityFailure.None,
                    3, "release pays mana through the shared projectile cast");
                if (failed) yield break;
                yield return Wait(() => Vector3.ProjectOnPlane(target.Center - start, Vector3.up).sqrMagnitude > .12f,
                    3, "wind displaces the prop with a readable shove");
                if (failed) yield break;
                pushedSpeeds[i] = target.Speed;
                File.AppendAllText(Path.Combine(output, "checks.txt"), $"Wind on {target.name}: {pushedSpeeds[i]:F2} m/s\n");
                if (!Check(!durability || durability.CurrentHealth == hp, "wind moves the object without subtracting its durability")) yield break;
                yield return Wait(() => host.Actor.ActiveProjectiles == 0 && host.Actor.RemainingCooldownTicks(wind) == 0,
                    4, "the gust ends and releases its flight slot");
                if (failed) yield break;
            }
            if (!Check(pushedSpeeds[0] > pushedSpeeds[1] && world.Simulation.AcceptedExternalJoules == joules &&
                world.Simulation.ActiveSourceCount == 0, "the lighter prop reacts more and wind deposits no heat")) yield break;
            yield return Tap(Key.Digit1);
            yield return VerifyColdProjectiles();
        }
    }
}
