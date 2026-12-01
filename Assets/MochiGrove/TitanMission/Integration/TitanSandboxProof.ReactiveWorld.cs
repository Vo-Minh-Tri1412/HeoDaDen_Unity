using System.Collections;
using System.IO;
using System.Linq;
using MochiGrove.Environment.Integration;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanSandboxProof
    {
        private ReactiveMatter FuelNamed(string name) =>
            host.GetComponentsInChildren<ReactiveMatter>(true).Single(item => item.name == name);

        private ToppleableObject StructureNamed(string name) =>
            host.GetComponentsInChildren<ToppleableObject>(true).Single(item => item.name == name);

        private IEnumerator ProbeOtherFuel()
        {
            var brush = FuelNamed("field-shrub");
            var log = FuelNamed("field-log");
            var at = log.transform.position;
            host.Place(Ground(at + Vector3.forward * 3.1f) + Vector3.up * .11f);
            yield return AimAndTap(Key.Z, at + Vector3.up * .32f);
            if (failed) yield break;
            yield return Wait(() => log.IsBurning && brush.IsBurning, 14,
                "a log and a dry shrub both use the fuel mechanic");
            if (failed) yield break;
            yield return Wait(() => log.IsSpent && brush.IsSpent, 20, "brush is consumed and the log stays as charred wood");
        }

        private IEnumerator ProbeReactiveWorld()
        {
            var tree = FuelNamed("field-sapling");
            var grass = FuelNamed("field-grass-near");
            var stone = host.GetComponentsInChildren<Collider>(true).Single(item => item.name == "field-rock");
            var sway = tree.GetComponent<ImpulseSway>();
            var treeAt = tree.transform.position;
            if (!Check(tree.isActiveAndEnabled && grass.isActiveAndEnabled &&
                host.Field.TrySurface(treeAt, out var support) &&
                Mathf.Abs(support.point.y - treeAt.y) < .02f, "reactive scenery is registered on the real v004 terrain")) yield break;
            if (!Check(!stone.GetComponent<CombustibleBody>() && !stone.GetComponent<ToppleableObject>() &&
                (stone.GetComponent<ReactiveMatter>() is var sm && (!sm || !sm.Profile || !sm.Profile.CanBurn)),
                "the boulder stays solid without either authored reaction")) yield break;

            const string wind = "wind-gust-v1";
            host.Place(Ground(treeAt + Vector3.right * 3.3f) + Vector3.up * .11f);
            host.Actor.transform.rotation = Quaternion.LookRotation(Vector3.left);
            host.View.AlignHeading(Vector3.left);
            yield return Wait(() => host.Actor.Motor.Grounded, 4, "the player stands beside a rooted sapling");
            if (failed) yield break;
            yield return Tap(Key.Digit5);
            MouseButtons(MouseButton.Right);
            yield return new WaitForSeconds(.35f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q));
            yield return Wait(() => host.Actor.Interaction.IsCapturing, 3, "the same wind input opens a draw");
            if (failed) yield break;
            var camera = host.View.Camera;
            Vector3 aim = camera.WorldToViewportPoint(treeAt + Vector3.up * 1.15f);
            Vector2 delta = new Vector2((aim.x - .5f) * 1080 * camera.aspect, (aim.y - .5f) * 1080);
            if (delta.magnitude < 32) delta.y += 36;
            InputSystem.QueueStateEvent(mouse, new MouseState { delta = delta }.WithButton(MouseButton.Right));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return Wait(() => sway.IsSwaying && host.Actor.Interaction.LastFailure == AbilityFailure.None, 3,
                "a drawn gust reaches and bends a rooted recipient");
            if (failed) yield break;
            if (!Check(tree.transform.position == treeAt && !tree.GetComponent<ToppleableObject>().HasToppled,
                "the gust bends the visual without displacing the tree collider")) yield break;
            yield return Wait(() => !sway.IsSwaying && host.Actor.RemainingCooldownTicks(wind) == 0, 4,
                "the sapling settles again");
            if (failed) yield break;

            yield return AimAndTap(Key.Z, treeAt + Vector3.up * .72f);
            yield return Wait(() => tree.IsBurning && grass.IsBurning, 13,
                "one player fire ignites a tree and nearby dry grass through thermal exposure");
            if (failed) yield break;
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "vegetation-burning.png"));
            yield return Wait(() => tree.IsSpent && grass.IsSpent, 20, "grass is consumed and the wood is left charred");
            if (failed) yield break;
            if (!Check(!grass.VolumeCollider.enabled && tree.VolumeCollider.enabled,
                "consumed grass drops its proxy while charred timber remains solid")) yield break;

            var small = StructureNamed("grove-small");
            var large = StructureNamed("grove-large");
            Vector3 contact = small.transform.position;
            host.Place(Ground(contact + Vector3.forward * 7) + Vector3.up * .11f);
            yield return Wait(() => small.gameObject.activeInHierarchy && host.Actor.Motor.Grounded, 8,
                "the playable grove is active in the streamed field");
            if (failed) yield break;
            var start = Ground(contact - Vector3.forward * 2.5f);
            Mission.SetTitan(start, false);
            World.titanPursuing = true;
            yield return Wait(() => small.HasToppled, 7, "Titan pursuit contact fells the yielding trunk");
            if (failed) yield break;
            World.titanPursuing = false;
            if (!Check(Mathf.Abs(small.transform.up.y) < .4f && !large.HasToppled,
                "the fallen trunk has a real horizontal collider and the mature tree stands")) yield break;
            if (!Check(!large.TryTopple(Vector3.forward * 150, host.Field.DryGroundForFall, host.SandboxBlockers),
                "the same impulse cannot fell a tree with higher resistance")) yield break;
            yield return null;
        }
    }
}
