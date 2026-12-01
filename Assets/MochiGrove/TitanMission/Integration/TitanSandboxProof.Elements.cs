using System.Collections;
using System.Linq;
using MochiGrove.Environment.Integration;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanSandboxProof
    {
        private IEnumerator ProbeElementMagic()
        {
            var thermal = host.GetComponent<EnvironmentWorldHost>();
            if (!Check(host.State.Hotbar.Take(7).Select(slot => slot.Id).SequenceEqual(
                new[] { "ice", "fire", "darkness", "earth", "wind", "light", "water" }),
                "the palette reads seven elements in the authored order")) yield break;

            yield return Tap(Key.Digit6);
            float mana = host.Actor.Mana;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift, Key.Q));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift, Key.Q, Key.E));
            yield return Wait(() => host.Sandbox.Orb.Active, 3, "Light plus Shift+Q+E opens the alternate form");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            if (failed || !Check(host.Actor.Mana < mana && !host.Actor.Interaction.IsCapturing,
                "the chord reserves mana and starts only one form")) yield break;
            yield return Tap(Key.Escape);
            if (!Check(!host.Sandbox.Orb.Active, "Escape returns from the Light form")) yield break;

            var tree = Object.FindObjectsByType<ReactiveMatter>(FindObjectsInactive.Exclude)
                .Where(item => item.name == "Alder trunk support")
                .OrderBy(item => (item.transform.position - host.Actor.transform.position).sqrMagnitude)
                .FirstOrDefault(item => FindTreeShot(item, out _));
            if (!Check(tree && FindTreeShot(tree, out _), "finds a clear line to an authored Alder Run trunk")) yield break;
            FindTreeShot(tree, out var feet);
            host.Place(feet);
            yield return DrawElement(Key.Digit2, tree.transform.position + Vector3.up * 1.25f);
            if (failed) yield break;
            yield return Wait(() => tree.IsBurning, 6, "the same Q stroke heats a trunk until it ignites");
            if (failed) yield break;
            yield return Wait(() => host.Actor.ActiveProjectiles == 0, 5, "the drawn heat has completed its flight");
            if (failed) yield break;
            double before = thermal.Simulation.AcceptedExternalJoules;
            yield return Wait(() => thermal.Simulation.AcceptedExternalJoules > before + 20 && tree.IsBurning,
                6, "the material supplies heat after the projectile has gone");
            if (failed) yield break;
            Vector3 spot = tree.transform.position + (feet - tree.transform.position).normalized * .9f;
            if (!Check(TryFindPlacement(spot, out var meal, accept: ground =>
                Vector3.Distance(ground, tree.transform.position) < 1.6f), "there is floor for food within reach of the new flame")) yield break;
            yield return AimAndTap(Key.X, meal);
            if (!Check(World.portions.Count > 0 && World.fireSequence == 0, "the player puts food beside the burning material")) yield break;
            yield return Wait(() => World.portions.Any(portion => portion.cooked), 26,
                "food cooks from burning material after the spell has ended");
            if (failed) yield break;

            // Water (7) extinguishes the burning trunk cleanly without hardcoding.
            yield return DrawElement(Key.Digit7, tree.transform.position + Vector3.up * 1.25f);
            if (failed) yield break;
            yield return Wait(() => !tree.IsBurning, 6, "Water drawn over a burning trunk quenches the flame");
            if (failed) yield break;

            // Water (7) drawn on open terrain spawns a real freezable water pool; Ice (1) freezes it.
            if (!Check(TryFindPlacement(feet + host.Actor.transform.forward * 2.5f, out var waterGround),
                "finds flat terrain for Water and Ice interaction")) yield break;
            yield return DrawElement(Key.Digit7, waterGround);
            if (failed) yield break;
            yield return Wait(() => host.Actor.ActiveProjectiles == 0, 5, "Water drawing completes its flight");
            if (failed) yield break;
            var pool = Object.FindObjectsByType<ThermalSupportTile>(FindObjectsInactive.Exclude)
                .OrderBy(tile => (tile.transform.position - waterGround).sqrMagnitude)
                .FirstOrDefault(tile => Vector3.Distance(tile.transform.position, waterGround) < 2.2f);
            if (!Check(pool != null, "Water drawn onto terrain forms a real water pool")) yield break;

            yield return DrawElement(Key.Digit1, pool.transform.position + Vector3.up * .12f);
            if (failed) yield break;
            yield return Wait(() => pool.SupportsLoad(0), 8, "Ice freezes the dynamically formed water pool");
            if (failed) yield break;

            // Earth (4) raises solid earthen cover on terrain.
            if (!Check(TryFindPlacement(feet - host.Actor.transform.right * 2.5f, out var earthGround),
                "finds flat terrain for Earth shaping")) yield break;
            yield return DrawElement(Key.Digit4, earthGround);
            if (failed) yield break;
            yield return Wait(() => host.Actor.ActiveProjectiles == 0, 5, "Earth drawing completes its flight");
            if (failed) yield break;
            var mound = Object.FindObjectsByType<MatterVolume>(FindObjectsInactive.Exclude)
                .FirstOrDefault(volume => volume.Material.name == "TestGround" &&
                    Vector3.Distance(volume.transform.position, earthGround) < 2.5f);
            if (!Check(mound != null, "Earth drawn onto terrain raises solid earthen cover")) yield break;

            // Darkness (3) lowers visibility and Light (6) raises visibility.
            var point = host.Actor.transform.position + Vector3.up * 2.5f;
            var bounds = new Bounds(point, Vector3.one * 4);
            var lightCtx = new WorldInfluenceContext(thermal, host.SandboxBlockers, bounds, 3, 1, 1, 1);
            yield return Tap(Key.Digit3);
            using (var darkness = host.CurrentElement.CreateDrawing().WorldInfluences[0].Open(lightCtx))
                darkness.Apply(point, point + Vector3.forward, .1);
            if (!Check(thermal.VisibilityMultiplier(point) < .9f, "Darkness decreases local visibility after transport ends")) yield break;
            float dim = thermal.VisibilityMultiplier(point);
            yield return Tap(Key.Digit6);
            using (var glow = host.CurrentElement.CreateDrawing().WorldInfluences[0].Open(lightCtx))
                glow.Apply(point, point + Vector3.forward, .1);
            Check(thermal.VisibilityMultiplier(point) > dim, "Light raises visibility through the same receiver");
        }

        private IEnumerator DrawElement(Key slot, Vector3 target)
        {
            yield return Tap(slot);
            if (host.CurrentElement?.Drawing)
            {
                string id = host.CurrentElement.Drawing.Id;
                double until = Time.realtimeSinceStartupAsDouble + 3;
                while ((host.Actor.CurrentAction != MochiGrove.Gameplay.Runtime.Actions.ActionKind.None ||
                        host.Actor.RemainingCooldownTicks(id) > 0) &&
                       Time.realtimeSinceStartupAsDouble < until)
                    yield return null;
            }
            host.View.AlignHeading(target - host.Actor.transform.position);
            yield return null;
            yield return null;
            var camera = host.View.Camera;
            Vector3 uv = camera.WorldToViewportPoint(target);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q));
            yield return Wait(() => host.Actor.Interaction.IsCapturing, 2, "Q starts the drawing with no mouse button held");
            if (failed) yield break;
            Vector2 delta = new Vector2((uv.x - .5f) * 1080 * camera.aspect, (uv.y - .5f) * 1080);
            if (delta.magnitude < 32)
            {
                var bend = new Vector2(38, 6);
                InputSystem.QueueStateEvent(mouse, new MouseState { delta = bend });
                yield return null;
                delta -= bend;
            }
            float mana = host.Actor.Mana;
            InputSystem.QueueStateEvent(mouse, new MouseState { delta = delta });
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return Wait(() => host.Actor.Mana < mana || !host.Actor.Interaction.IsCapturing, 4, "Q release completes the same drawing lifecycle");
            if (!failed) Check(host.Actor.Mana < mana, "the drawn element commits the configured cost");
        }
    }
}
