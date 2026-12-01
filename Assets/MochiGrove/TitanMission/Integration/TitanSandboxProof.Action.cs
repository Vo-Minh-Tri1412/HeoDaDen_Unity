using System.Collections;
using MochiGrove.Gameplay.Runtime.Actions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanSandboxProof
    {
        private IEnumerator ProbeActionCombat()
        {
            var actor = host.Actor;
            Vector3 start = Ground(Mission.Data.titan + Vector3.back * 3.15f) + Vector3.up * .11f;
            host.Place(start);
            actor.transform.rotation = Quaternion.LookRotation(Vector3.forward);
            host.View.AlignHeading(Vector3.forward);
            yield return Wait(() => actor.Motor.Grounded, 4, "Tuxedo stands close enough to provoke The Blue");
            if (failed) yield break;
            float titanHp = Mission.Data.titanHp;
            float playerHp = host.Vitals.Health;
            MouseButtons(MouseButton.Left);
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return Wait(() => Mission.Data.titanHp < titanHp && World.titanPursuing, 4,
                "melee uses its active window, damages the Titan and starts pursuit");
            if (failed) yield break;
            yield return Wait(() => host.TitanStrikePhase == ActionPhase.Windup &&
                host.TitanStrikeTicksUntilContact <= 9 && host.TitanStrikeTicksUntilContact >= 4 &&
                actor.CurrentAction == ActionKind.Melee && actor.CurrentActionPhase == ActionPhase.Recovery, 5,
                "the Titan telegraphs a hit while the player's preceding attack is in recovery");
            if (failed) yield break;

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D, Key.LeftAlt));
            yield return Wait(() => actor.CurrentAction == ActionKind.Dodge && actor.EvadesHits, 2,
                "Alt cancels the authored melee recovery into a directional dodge");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            if (failed) yield break;
            yield return Wait(() => host.Message == "Dodged The Blue's strike.", 4,
                "a contact in the dodge window reaches the normal receiver and reports an evasion");
            if (failed) yield break;
            if (!Check(Mathf.Abs(host.Vitals.Health - playerHp) < .05f, "the evaded strike leaves health intact")) yield break;
            yield return Wait(() => actor.CurrentAction == ActionKind.None, 3, "the dodge finishes recovery");
            if (failed) yield break;
            Vector3 displacement = actor.transform.position - start;
            displacement.y = 0;
            if (!Check(displacement.magnitude > 1 && displacement.magnitude < 3.15f, "the dodge moves the body through the motor")) yield break;

            host.Place(start);
            yield return Wait(() => host.Vitals.Health < playerHp, 6,
                "the next attack deals damage when Tuxedo stays in reach without evading");
            if (failed) yield break;

            host.Place(Ground(new Vector3(2050, 0, 4772)) + Vector3.up * .11f);
            yield return Wait(() => actor.Motor.Grounded && !World.titanPursuing, 3, "Tuxedo reaches safe ground");
            if (failed) yield break;
            float mana = actor.Mana;
            MouseButtons(MouseButton.Right);
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q));
            yield return Wait(() => actor.Interaction.IsCapturing && host.View.IsFrozen, 3, "draw owns the camera and action slot");
            if (failed) yield break;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q, Key.LeftAlt));
            yield return Wait(() => actor.CurrentAction == ActionKind.Dodge && !actor.Interaction.IsCapturing &&
                !host.View.IsFrozen && Mathf.Abs(Time.timeScale - 1) < .001f, 3,
                "evasion during an uncommitted draw releases the camera and time leases");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.QueueStateEvent(mouse, new MouseState());
            if (failed) yield break;
            Check(actor.ActiveProjectiles == 0 && actor.Mana >= mana - .01f, "cancelled drawing commits neither projectile nor mana");
        }
    }
}
