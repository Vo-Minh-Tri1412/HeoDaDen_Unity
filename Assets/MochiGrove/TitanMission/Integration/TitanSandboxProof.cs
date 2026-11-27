using System;
using System.Collections;
using System.IO;
using System.Linq;
using MochiGrove.Gameplay.Runtime.View;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace MochiGrove.TitanMission.Integration
{
    public sealed class TitanSandboxProof : MonoBehaviour
    {
        [SerializeField] private TitanMissionHost host;
        private Keyboard keyboard;
        private Mouse mouse;
        private string output;
        private bool failed;
        private MissionSession Mission => host.Session;
        private SandboxState World => Mission.Data.sandbox;

        private IEnumerator Start()
        {
            output = TitanMissionHost.VerifyPath();
            if (output == null) yield break;
            Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            yield return Wait(() => host.Ready && host.Actor.Motor.Grounded, 110, "actor grounded after streaming");
            if (failed) yield break;
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            host.ScopeDevices(keyboard, mouse);
            var options = System.Environment.GetCommandLineArgs();
            if (options.Contains("-titanMigrationProbe"))
            {
                if (!Check(Mission.UpgradedSandbox && Mission.Data.schemaVersion == MissionSnapshot.SandboxVersion &&
                    World.eggOwner == SandboxEggOwner.Player && host.Sandbox.Eggs == 1 &&
                    host.State.Hotbar.Any(slot => slot.Id == TitanScoutOrb.SkillId) && World.foodCooked,
                    "real v3 save keeps its meal and migrates to one egg, a bound scout skill and v4")) yield break;
                Finish("migration");
                yield break;
            }
            if (options.Contains("-titanGuardProbe"))
            {
                yield return GuardAndEgg();
                if (!failed) Finish("guard");
                yield break;
            }
            if (Array.IndexOf(System.Environment.GetCommandLineArgs(), "-titanReload") >= 0)
            {
                var first = JsonUtility.FromJson<MissionSnapshot>(File.ReadAllText(Path.Combine(output, "proof-snapshot.json")));
                var remembered = World.Last("guard-route");
                var previous = first.sandbox.Last("guard-route");
                if (!Check(World.eggOwner == SandboxEggOwner.Nest && host.Sandbox.Eggs == 0 &&
                    remembered != null && previous != null && remembered.position == previous.position &&
                    remembered.observedAt == previous.observedAt, "reload holds egg ownership, guard position and its observation time")) yield break;
                yield return Tap(Key.M);
                if (!Check(host.State.Observations.Any(marker => marker.Id == "observed-guard-route"),
                    "reloaded marker is available to the open world map and HUD")) yield break;
                yield return Shot("Reload-map.png");
                Finish("reload");
                yield break;
            }

            if (!Check(host.FoundationViewBound && host.Map.Texture &&
                host.Field.World.TryGetGround(host.Actor.transform.position, out var ground) &&
                ground.collider is TerrainCollider, "Player Foundation view and streamed v004 terrain are bound")) yield break;
            var at = Ground(host.Actor.transform.position);
            var onward = Vector3.ProjectOnPlane(host.View.Forward, Vector3.up).normalized;
            var side = Vector3.Cross(Vector3.up, onward).normalized;
            yield return WarmAndCook(at, onward, side);
            if (failed) yield break;

            yield return Tap(Key.I);
            double clock = Mission.Data.clock;
            if (!Check(host.FoundationPanel == PlayerPanel.Inventory && host.State.Inventory.Any(item => item.Name == "Trứng của The Blue"),
                "I opens the existing inventory with the one named egg")) yield break;
            yield return null;
            if (!Check(Mission.Data.clock == clock, "inventory holds the shared pause lease")) yield break;
            yield return Tap(Key.Escape);
            if (!Check(host.FoundationPanel == PlayerPanel.None, "Esc returns from inventory to play")) yield break;
            host.Place(Ground(host.Horse.position) + Vector3.up * .11f);
            yield return Tap(Key.B);
            if (!Check(host.Backpack == BackpackLocation.Mount, "B stores the backpack at the mount")) yield break;
            yield return Tap(Key.I);
            if (!Check(host.FoundationPanel == PlayerPanel.None && host.State.Inventory.Count == 0,
                "inventory is hidden and cannot open while the backpack is off")) yield break;
            yield return Tap(Key.B);
            if (!Check(host.Backpack == BackpackLocation.Worn, "B restores access to the same backpack")) yield break;
            host.Place(at + Vector3.up * .11f);

            var firstBait = Ground(at + onward * 2.5f + side * 2);
            yield return AimAndTap(Key.G, firstBait);
            if (!Check(World.EggOnGround && host.Sandbox.Eggs == 0 && World.Last("the-blue-egg") != null,
                "G transfers the only egg to the ground and records Tuxedo's placement · " + host.Message)) yield break;
            yield return Wait(() => World.titanHasScent, 4, "The Blue detects the first placement");
            if (failed) yield break;
            host.Place(Ground(firstBait - onward * .9f) + Vector3.up * .11f);
            yield return Tap(Key.E);
            if (!Check(World.eggOwner == SandboxEggOwner.Player && host.Sandbox.Eggs == 1 && World.titanHasScent,
                "E retrieves the same egg and The Blue remembers the last clue")) yield break;

            yield return Melee();
            if (failed) yield break;
            yield return Wait(() => !World.titanPursuing, 3, "distance breaks pursuit while The Blue is still looking for the egg");
            if (failed) yield break;
            if (!Check(World.eggOwner == SandboxEggOwner.Player, "chase while searching leaves egg ownership unchanged")) yield break;

            host.Place(at + Vector3.up * .1f);
            yield return AimAndTap(Key.G, firstBait + side);
            if (!Check(World.EggOnGround, "the same egg can be placed again on other ground")) yield break;
            host.Place(Ground(at - side * 9) + Vector3.up * .11f);
            yield return Wait(() => World.eggOwner == SandboxEggOwner.TheBlue, 42, "The Blue takes the egg intact");
            if (failed) yield break;
            if (!Check(Mission.Data.expedition.eggsEatenByTitan == 0 && host.Sandbox.Eggs == 0,
                "recovering the egg does not consume or duplicate it")) yield break;
            yield return Spell();
            if (failed) yield break;
            yield return Wait(() => !World.titanPursuing && World.eggOwner is SandboxEggOwner.TheBlue or SandboxEggOwner.Nest,
                4, "distance breaks pursuit while carrying the egg");
            if (failed) yield break;
            yield return Wait(() => World.eggOwner == SandboxEggOwner.Nest, 50, "The Blue brings the same egg back to the snowy start");
            if (failed) yield break;
            if (!Check((World.eggPosition - Mission.Tuning.sandboxNest).sqrMagnitude < .02f &&
                host.Sandbox.Eggs == 0, "home anchor owns the only egg")) yield break;
            yield return ScoutAndMap();
            if (failed) yield break;
            yield return Tap(Key.F5);
            File.WriteAllText(Path.Combine(output, "proof-snapshot.json"), JsonUtility.ToJson(Mission.Capture()));
            Finish("play");
        }

        private IEnumerator WarmAndCook(Vector3 at, Vector3 onward, Vector3 side)
        {
            Vector3 fire = Ground(at + onward);
            Vector3 meal = Ground(fire + side * .65f);
            float warmth = host.Vitals.Warmth;
            yield return AimAndTap(Key.Z, fire);
            if (!Check(World.fireSequence == 1, "Z creates a heat source on selected ground")) yield break;
            yield return AimAndTap(Key.X, meal);
            yield return Wait(() => World.foodCooked && host.Sandbox.IsWarm && host.Vitals.Warmth > warmth,
                22, "the same heat source warms Tuxedo and cooks food");
            if (!failed) yield return Shot("Camp.png");
        }

        private IEnumerator Melee()
        {
            Vector3 oldTitan = Mission.Data.titan;
            host.Place(Ground(oldTitan + Vector3.back * 3.15f) + Vector3.up * .11f);
            host.Actor.transform.rotation = Quaternion.LookRotation(Vector3.forward);
            host.View.AlignHeading(Vector3.forward);
            yield return null;
            yield return null;
            float hp = Mission.Data.titanHp;
            float playerHp = host.Vitals.Health;
            MouseButtons(MouseButton.Left);
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return Wait(() => Mission.Data.titanHp < hp && World.titanPursuing, 3, "LMB damages The Blue in Campaign and starts pursuit");
            if (failed) yield break;
            yield return Wait(() => host.Vitals.Health < playerHp, 5, "The Blue strikes back inside its reach");
            if (failed) yield break;
            host.Place(Ground(new Vector3(2050, 0, 4772)) + Vector3.up * .11f);
        }

        private IEnumerator Spell()
        {
            Vector3 target = Mission.Data.titan;
            Vector3 course = Vector3.ProjectOnPlane(Mission.Tuning.sandboxNest - target, Vector3.up).normalized;
            host.Place(Ground(target + course * 7.5f) + Vector3.up * .11f);
            host.View.AlignHeading(Mission.Data.titan - host.Actor.transform.position);
            yield return Wait(() => host.Actor.Motor.Grounded, 4, "spell player is standing on the terrain");
            if (failed) yield break;
            MouseButtons(MouseButton.Right);
            yield return new WaitForSeconds(.4f);
            yield return Shot("Titan.png");
            float hp = Mission.Data.titanHp;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q));
            yield return Wait(() => host.Actor.Interaction.IsCapturing, 2, "RMB-Q enters the existing drawing interaction");
            if (failed) yield break;
            var camera = host.View.Camera;
            var hurtbox = host.GetComponentsInChildren<MochiGrove.Gameplay.Runtime.Damage.Hurtbox>()
                .First(box => box.GetComponent<MissionCombatTarget>() && box.transform.IsChildOf(host.TitanTransform));
            var collider = hurtbox.GetComponent<Collider>();
            Vector3 aim = camera.WorldToViewportPoint(collider.bounds.center);
            Vector2 delta = new Vector2((aim.x - .5f) * 1080 * camera.aspect, (aim.y - .5f) * 1080);
            if (delta.magnitude < 28)
            {
                aim = camera.WorldToViewportPoint(collider.bounds.center + Vector3.up * .8f);
                delta = new Vector2((aim.x - .5f) * 1080 * camera.aspect, (aim.y - .5f) * 1080);
            }
            File.AppendAllText(Path.Combine(output, "shot.txt"), $"viewport={aim} delta={delta} hp={hp}\n");
            var ray = host.View.Capture().ViewportRay(new Vector2(aim.x, aim.y));
            bool intercept = Physics.Raycast(ray, out var physicsHit, 26, ~0, QueryTriggerInteraction.Ignore);
            File.AppendAllText(Path.Combine(output, "shot.txt"),
                $"aimedRay={(intercept ? physicsHit.collider.name : "empty")} bound={collider.bounds.center} current={Mission.Data.titan}\n");
            host.Actor.ProjectileImpacted += DescribeImpact;
            InputSystem.QueueStateEvent(mouse, new MouseState { delta = delta }.WithButton(MouseButton.Right));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
            var interaction = host.Actor.Interaction;
            File.AppendAllText(Path.Combine(output, "shot.txt"),
                $"release={interaction.LastFailure} geometry={interaction.LastTrajectoryError} flights={host.Actor.ActiveProjectiles}\n");
            yield return Wait(() => Mission.Data.titanHp < hp && World.titanPursuing, 5, "RMB and Q hit the Titan hurtbox using the existing projectile");
            InputSystem.QueueStateEvent(mouse, new MouseState());
            host.Actor.ProjectileImpacted -= DescribeImpact;
            if (failed) yield break;
            host.Place(Ground(new Vector3(2050, 0, 4772)) + Vector3.up * .11f);
        }

        private void DescribeImpact(MochiGrove.Gameplay.Runtime.Trajectory.ProjectileImpact hit) =>
            File.AppendAllText(Path.Combine(output, "shot.txt"),
                $"impact={hit.Collider.name} at={hit.Point} titan={Mission.Data.titan}\n");

        private IEnumerator GuardAndEgg()
        {
            var route = Mission.Tuning.witnesses.First(entry => entry.id == "guard-route");
            var guard = host.Witnesses.First(witness => witness.Identity == route.id);
            var colleague = host.Witnesses.First(witness => witness.Identity == "guard-companion");
            yield return Wait(() => guard.Presence && Vector3.Distance(guard.transform.position, route.post) < .3f,
                44, "guard arrives at the scheduled v004 post");
            if (failed) yield break;
            var ground = Ground(guard.transform.position + guard.transform.forward * 4.5f);
            host.Place(Ground(ground + guard.transform.right * 1.4f) + Vector3.up * .11f);
            var colleagueStart = colleague.transform.position;
            yield return AimAndTap(Key.G, ground);
            if (!Check(World.EggOnGround, "player leaves an egg in the guard's line of sight")) yield break;
            yield return Wait(() => World.guardCheckedEgg && Vector3.Distance(colleagueStart, colleague.transform.position) > .35f,
                5, "guard sees an unfamiliar object and the colleague approaches");
            if (failed) yield break;
            if (!Check(Mission.Fact(route.id).seenAt < 0 && !Mission.SearchActive && !Mission.PublicKnown,
                "a seen egg never counts as Titan recognition or reporting")) yield break;
            yield return Tap(Key.E);
            if (!Check(World.eggOwner == SandboxEggOwner.Player, "Tuxedo retrieves the object before inspection ends")) yield break;
            yield return Wait(() => Vector3.Distance(guard.transform.position, route.post) < .32f, 10,
                "guard resumes the schedule after inspecting the former location");
        }

        private IEnumerator ScoutAndMap()
        {
            host.Place(Ground(new Vector3(2070.1f, 0, 4760)) + Vector3.up * .11f);
            host.View.AlignHeading(Vector3.back);
            yield return null;
            yield return null;
            double oldSight = World.Last("guard-route")?.observedAt ?? -1;
            float mana = host.Actor.Mana;
            yield return Tap(Key.Digit2);
            if (!Check(host.Sandbox.Orb.Active && host.Actor.Mana < mana, "hotbar slot 2 casts the authored Tuxedo skill and spends MP")) yield break;
            var initial = host.Sandbox.Orb.Position;
            yield return new WaitForSeconds(.42f);
            if (!Check((World.Last("guard-route")?.observedAt ?? -1) == oldSight,
                "the boulder blocks the initial scout view")) yield break;
            yield return Hold(Key.Space, .55f);
            if (!Check(host.Sandbox.Orb.Position.y > initial.y + 2, "orb climbs independently of the actor")) yield break;
            yield return Wait(() => (World.Last("guard-route")?.observedAt ?? -1) > oldSight, 3,
                "orb above the boulder records the guard only through visibility");
            if (failed) yield break;
            yield return Shot("Scout.png");
            yield return Tap(Key.Digit2);
            if (!Check(!host.Sandbox.Orb.Active && !host.View.IsFrozen, "same hotbar slot returns to Tuxedo")) yield break;
            host.View.AlignHeading(Vector3.forward);
            yield return null;
            yield return null;
            var seen = World.Last("guard-route").observedAt;
            yield return new WaitForSeconds(.5f);
            if (!Check(World.Last("guard-route").observedAt == seen, "loss of sight does not update guard marker")) yield break;
            yield return Tap(Key.M);
            if (!Check(host.FoundationPanel == PlayerPanel.WorldMap && host.State.Observations.Any(marker =>
                marker.Id == "observed-guard-route" && marker.ObservedAt == seen), "world map receives the same observed marker as the HUD")) yield break;
            yield return Shot("Map.png");
            yield return Tap(Key.M);
        }

        private IEnumerator Shot(string name)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(output, name));
            yield return null;
            yield return null;
        }

        private Vector3 Ground(Vector3 guess) => host.Field.World.TryGetGround(guess, out var hit) ? hit.point : guess;

        private IEnumerator AimAndTap(Key key, Vector3 aim)
        {
            // Some setups reposition the actor. Grounding updates on the next gameplay step.
            yield return Wait(() => host.Actor.Motor.Grounded, 4, "placement starts on grounded terrain");
            if (failed) yield break;
            var camera = host.View.Camera.transform;
            Vector3 before = camera.position;
            Quaternion facing = camera.rotation;
            CameraFreezeLease lease = host.View.Freeze();
            camera.position = host.Actor.transform.position + Vector3.up * 1.65f;
            camera.rotation = Quaternion.LookRotation(aim - camera.position);
            yield return Tap(key);
            camera.SetPositionAndRotation(before, facing);
            lease.Dispose();
        }

        private IEnumerator Tap(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private void MouseButtons(MouseButton button) => InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(button));

        private IEnumerator Hold(Key key, float seconds)
        {
            double until = Time.realtimeSinceStartupAsDouble + seconds;
            while (Time.realtimeSinceStartupAsDouble < until)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                yield return null;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private IEnumerator Wait(Func<bool> condition, float seconds, string message)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + seconds;
            while (!condition() && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Check(condition(), message);
        }

        private bool Check(bool condition, string message)
        {
            File.AppendAllText(Path.Combine(output, "checks.txt"), (condition ? "PASS " : "FAIL ") + message + "\n");
            if (condition) return true;
            failed = true;
            Debug.LogError("[Sandbox proof] " + message);
            File.WriteAllText(Path.Combine(output, "failed.txt"), message);
            Application.Quit(3);
            return false;
        }

        private void Finish(string phase)
        {
            if (!Check(host.Save(false), "save succeeds")) return;
            File.WriteAllText(Path.Combine(output, phase + "-pass.txt"), Mission.Data.clock.ToString("F2",
                System.Globalization.CultureInfo.InvariantCulture));
            Application.Quit();
        }

        private void OnDestroy()
        {
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
        }
    }
}
