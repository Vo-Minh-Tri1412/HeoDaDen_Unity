using System;
using System.Collections;
using System.IO;
using System.Linq;
using MochiGrove.Environment.Integration;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanSandboxProof
    {
        private IEnumerator ProbeWorldProps()
        {
            var bodies = host.GetComponentsInChildren<MovableWorldObject>(true);
            if (!Check(bodies.Length == 2 && bodies.All(prop => prop.Available), "two authored movable props are ready")) yield break;
            var cargo = bodies.Single(body => !body.TryGetComponent<HealthReceiver>(out _));
            var supply = bodies.Single(body => body.TryGetComponent<HealthReceiver>(out _));
            var pad = host.Sandbox.DeliveryPoint;
            if (!Check(pad != default, "the receiving area is visible")) yield break;
            Vector3 direction = Vector3.ProjectOnPlane(pad - cargo.Center, Vector3.up).normalized;
            host.Place(Ground(cargo.Center - direction * 1.35f) + Vector3.up * .11f);
            yield return Wait(() => host.Actor.Motor.Grounded, 3, "player stands close enough to push");
            if (failed) yield break;
            float beforePush = Vector3.Dot(cargo.Center, direction);
            yield return Tap(Key.E);
            yield return Wait(() => Vector3.Dot(cargo.Center, direction) > beforePush + .3f, 4,
                "E pushes cargo using its rigidbody");
            if (failed) yield break;

            var camera = host.View.Camera.transform;
            Vector3 originalPosition = camera.position;
            Quaternion originalRotation = camera.rotation;
            bool deliveredByPush = World.cargoDelivered;
            using (host.View.Freeze())
            {
                camera.position = host.Actor.transform.position + Vector3.up * 1.45f;
                camera.rotation = Quaternion.LookRotation(cargo.Center - camera.position);
                float depth = Vector3.Distance(cargo.Center, camera.position);
                float mana = host.Actor.Mana;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.C));
                yield return Wait(() => host.Sandbox.IsControllingMatter && host.Actor.Mana < mana, 3,
                    "C reserves the infused cargo and pays mana");
                if (failed) yield break;
                if (!Check(!cargo.TryClaim(2, 100, out _) && !supply.TryClaim(2, 100, out _),
                    "a second controller and a noninfused object both reject the claim")) yield break;
                float beforeLift = cargo.Center.y;
                camera.rotation = Quaternion.LookRotation(cargo.Center + Vector3.up * 1.3f - camera.position);
                yield return Wait(() => cargo.Center.y > beforeLift + .35f, 4, "aim moves the cargo upward with physics");
                if (failed) yield break;
                if (!World.cargoDelivered)
                {
                    camera.SetPositionAndRotation(pad + Vector3.up * .55f - direction * depth,
                        Quaternion.LookRotation(direction));
                    yield return Wait(() => (Vector3.ProjectOnPlane(cargo.Center - pad, Vector3.up)).sqrMagnitude < .6f,
                        4, "aim brings the cargo over the receiving area");
                    if (failed) yield break;
                }
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return Wait(() => !host.Sandbox.IsControllingMatter, 2, "releasing C ends the lease");
                camera.SetPositionAndRotation(originalPosition, originalRotation);
            }
            if (failed) yield break;
            yield return Wait(() => World.cargoDelivered, 5, "the cargo goal completes when the object settles in the receiving area");
            if (failed) yield break;
            if (!Check(cargo.Available && host.Session.Data.clues.All(clue => clue.kind != MissionClue.Sound || clue.range <= 30),
                "collision feedback is local and cargo remains in the world")) yield break;
            yield return BreakSupplyCrate(supply);
            if (failed) yield break;
            if (!Check(host.Save(false) && World.props.Count == 2 && World.props.Any(item => item.hasDurability),
                "both object identities and physical state are saved")) yield break;
            File.WriteAllText(Path.Combine(output, "props.json"), JsonUtility.ToJson(Mission.Capture()));
            File.AppendAllText(Path.Combine(output, "checks.txt"), $"Delivery before C: {deliveredByPush}; after C: {World.cargoDelivered}\n");
        }

        private IEnumerator ProbePushDelivery()
        {
            var cargo = host.GetComponentsInChildren<MovableWorldObject>().Single(item => !item.TryGetComponent<HealthReceiver>(out _));
            Vector3 point = host.Sandbox.DeliveryPoint;
            for (int i = 0; i < 6 && !World.cargoDelivered; i++)
            {
                Vector3 direction = Vector3.ProjectOnPlane(point - cargo.Center, Vector3.up).normalized;
                host.Place(Ground(cargo.Center - direction * 1.3f) + Vector3.up * .11f);
                yield return Wait(() => host.Actor.Motor.Grounded, 3, "player stands behind cargo");
                if (failed) yield break;
                yield return Tap(Key.E);
                yield return new WaitForSeconds(1.4f);
            }
            Check(World.cargoDelivered && !host.Sandbox.IsControllingMatter, "the same cargo goal completes from physical pushes");
        }

        private IEnumerator BreakSupplyCrate(MovableWorldObject supply)
        {
            Vector3 here = supply.Center;
            var durability = supply.GetComponent<HealthReceiver>();
            host.Place(Ground(here - Vector3.forward * 1.3f) + Vector3.up * .11f);
            host.Actor.transform.rotation = Quaternion.LookRotation(Vector3.forward);
            host.View.AlignHeading(Vector3.forward);
            yield return Wait(() => host.Actor.Motor.Grounded, 3, "player stands next to the breakable crate");
            if (failed) yield break;
            for (int i = 0; i < 5 && durability.CurrentHealth > 0; ++i)
            {
                yield return Wait(() => host.Actor.CurrentAction == ActionKind.None, 3, "the previous melee attack has recovered");
                if (failed) yield break;
                MouseButtons(MouseButton.Left);
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return new WaitForSeconds(.65f);
            }
            Check(durability.CurrentHealth == 0 && !supply.gameObject.activeSelf &&
                Mission.Data.clues.Any(clue => clue.kind == MissionClue.Sound && (clue.position - here).sqrMagnitude < 1),
                "melee breaks the crate and emits an anonymous local sound");
        }

        private void RestoreWorldProps()
        {
            var reference = JsonUtility.FromJson<MissionSnapshot>(File.ReadAllText(Path.Combine(output, "props.json")));
            var loaded = World.props;
            Check(loaded.Count == reference.sandbox.props.Count && reference.sandbox.props.All(item => loaded.Any(restored =>
                item.id == restored.id && (item.position - restored.position).sqrMagnitude < .16f && item.health == restored.health &&
                item.hasDurability == restored.hasDurability)) && World.cargoDelivered == reference.sandbox.cargoDelivered,
                "same-version reload keeps both object identities, pose, durability and delivery progress");
        }

        private IEnumerator ProbeIceSupport()
        {
            var environment = host.GetComponent<EnvironmentWorldHost>();
            var tile = environment.GetComponentsInChildren<ThermalSupportTile>()
                .Where(item => host.Field.InWetChannel(item.transform.position) && host.Field.World.IsReadyAt(item.transform.position))
                .OrderByDescending(item => item.transform.position.y - Ground(item.transform.position).y).FirstOrDefault();
            if (!Check(tile, "a water tile is available in the streamed channel")) yield break;
            Vector3 point = tile.transform.position;
            var water = tile.GetComponent<EnvironmentBody>();
            Vector3 source = point + Vector3.up * .65f;
            File.AppendAllText(Path.Combine(output, "checks.txt"),
                $"Water center {point:F2}; bed y {Ground(point).y:F3}; source y {source.y:F3}\n");
            if (!Check(!host.Field.AllowsPlayer(point) && !tile.TrySurface(point, out _), "liquid water has no ice support")) yield break;
            if (!ApplyThermalPulse(environment, source, -140000, 1.2)) yield break;
            yield return new WaitForSeconds(.2f);
            if (environment.TryReadBody(water, out var cooled))
                File.AppendAllText(Path.Combine(output, "checks.txt"),
                    $"After cooling: {cooled.TemperatureCelsius:F3} C; liquid fraction {cooled.LiquidFraction:F3}; active {cooled.Active}\n");
            yield return Wait(() => host.Field.AllowsPlayer(point) && tile.TrySurface(point, out _), 6,
                "cold changes water phase and enables a real standing surface");
            if (failed) yield break;
            if (!Check(!Mission.Data.riverFrozen, "support follows the thermal reading with no scripted bridge flag")) yield break;
            if (!Check(tile.TrySurface(point, out var support), "frozen water exposes support through Unity Physics")) yield break;
            host.Place(support.point + Vector3.up * .11f);
            yield return Wait(() => host.Actor.Motor.Grounded && host.Field.InWetChannel(host.Actor.transform.position),
                3, "the player can stand on the solid tile");
            if (failed) yield break;
            if (!ApplyThermalPulse(environment, source, 325000, 1.8)) yield break;
            yield return Wait(() => !host.Field.AllowsPlayer(point) && !tile.TrySurface(point, out _) &&
                !host.Field.InWetChannel(host.Actor.transform.position), 6,
                "heat melts the ice, removes its collider and returns the player to dry support");
        }

        private bool ApplyThermalPulse(EnvironmentWorldHost environment, Vector3 point, double power, double seconds)
        {
            const float radius = 2.25f;
            var result = environment.Influences.TryOpen(new SourceIdentity(Guid.NewGuid(), 1), new ThermalSourceSnapshot(power, radius),
                new Bounds(point, Vector3.one * (radius * 2)), out var effect);
            if (!Check(result == ThermalFailure.None, "prepare a stationary thermal influence")) return false;
            using (effect)
            {
                double half = seconds * .5;
                return Check(effect.Apply(new SweptInfluenceInterval(point, point, half)) == ThermalFailure.None &&
                    effect.Apply(new SweptInfluenceInterval(point, point, half)) == ThermalFailure.None,
                    "submit the stationary influence through the shared thermal router");
            }
        }
    }
}
