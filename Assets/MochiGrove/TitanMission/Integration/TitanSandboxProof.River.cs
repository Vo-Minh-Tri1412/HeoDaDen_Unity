using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.Environment.Integration;
using MochiGrove.NpcReaction.Runtime;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanSandboxProof
    {
        private const string MealId = "mission.cooked-meat";
        private const string BoiledWaterId = "sandbox.boiled-water";

        private IEnumerator ProbeRiverSupplies(Vector3 at, Vector3 onward, Vector3 side, bool ice)
        {
            var job = host.Sandbox.RiverJob;
            if (!Check(job != null, "sandbox river supply job is bound")) yield break;
            Vector3 camp = Ground(at + onward);
            Vector3 meat = Ground(camp + side * .65f);
            Vector3 water = Ground(camp - side * .65f);
            yield return AimAndTap(Key.Z, camp);
            if (!Check(World.fireSequence == 1, "one campfire heats the preparations")) yield break;
            yield return AimAndTap(Key.X, meat);
            yield return AimAndTap(Key.V, water);
            if (!Check(World.portions.Any(portion => portion.recipeId == "cook-meat") &&
                World.portions.Any(portion => portion.recipeId == "boil-water"), "both ingredients became placed objects")) yield break;
            yield return Wait(() => World.portions.Count == 2 && World.portions.All(portion => portion.cooked), 24,
                "the shared thermal simulation completes meat and water recipes");
            if (failed) yield break;
            yield return WalkRiverLeg(meat, .5f, null);
            if (failed) yield break;
            yield return Tap(Key.E);
            yield return WalkRiverLeg(water, .48f, null);
            if (failed) yield break;
            yield return Tap(Key.E);
            if (!Check(host.SupplyCount(MealId) == 1 && host.SupplyCount(BoiledWaterId) == 1,
                "E collects one cooked meal and one boiled water")) yield break;

            yield return WalkRiverLeg(job.Depot, 1.35f, null);
            if (failed) yield break;
            yield return Tap(Key.E);
            if (!Check(World.riverSupply.carrying && !World.riverSupply.delivered, "E takes the designated supply chest")) yield break;
            yield return Tap(Key.T);
            if (!Check(World.riverSupply.dropped && !World.riverSupply.carrying, "T places the same chest on dry support")) yield break;
            yield return Tap(Key.E);
            if (!Check(World.riverSupply.carrying && !World.riverSupply.dropped, "E picks the same chest back up")) yield break;
            var field = host.Field;
            Vector3 nearBank = field.RiverBank(-1), farBank = field.RiverBank(1);
            Vector3 middle = (nearBank + farBank) * .5f;
            if (!Check(!field.AllowsPlayer(middle) && !field.AllowsTitan(middle), "the liquid channel denies both load profiles")) yield break;
            int dryRevision = field.RouteRevision;
            bool enteredChannel = false;
            void TrackCrossing() => enteredChannel |= field.InWetChannel(host.Actor.transform.position);

            if (ice)
            {
                yield return WalkRiverLeg(nearBank, .7f, null);
                if (failed) yield break;
                host.View.AlignHeading(farBank - nearBank);
                yield return null;
                yield return null;
                float manaBefore = host.Actor.Mana;
                if (!Check(host.Sandbox.CanCastRiverStroke, "faces down the surveyed channel from dry support")) yield break;
                yield return Tap(host.Field.UsesIslandRoute ? Key.Digit8 : Key.Y);
                if (!Check(host.Actor.Mana < manaBefore, "the crossing spell activates and spends mana")) yield break;
                yield return Wait(() => field.RouteRevision != dryRevision &&
                    field.CanNavigate(nearBank, farBank, false, .22f, host.SandboxBlockers), 30,
                    "a continuous ice passage exposes real support");
                LogIceTiles();
                if (failed) yield break;
                yield return Wait(() => field.CanNavigate(nearBank, farBank, true, 1.35f, host.SandboxBlockers), 8,
                    "the full ice lane also passes the Titan load check once frozen enough");
                if (failed) yield break;
                yield return WalkRiverLeg(farBank, .75f, TrackCrossing);
                if (failed) yield break;
                if (!Check(enteredChannel, "native movement crosses the full wet-channel footprint on ice")) yield break;
            }
            else
            {
                var route = new List<Vector3>();
                var start = host.Actor.transform.position;
                bool found = field.FindRoute(start, job.Destination,
                    (from, to) => field.CanNavigate(from, to, false, .22f, host.SandboxBlockers), route);
                File.AppendAllText(Path.Combine(output, "checks.txt"), "Detour " + string.Join(" -> ", route) + System.Environment.NewLine);
                if (!Check(found && route.Count > 1, "the shared navigator finds a surveyed walk around the liquid channel")) yield break;
                foreach (Vector3 waypoint in route)
                {
                    yield return WalkRiverLeg(waypoint, .5f, TrackCrossing);
                    if (failed) yield break;
                }
                if (!Check(!enteredChannel && !field.AllowsPlayer(middle), "native movement reaches the far side with the channel still liquid"))
                    yield break;
            }

            yield return WalkRiverLeg(job.Destination, 1.25f, null);
            if (failed) yield break;
            if (!Check(!World.riverSupply.delivered && World.riverSupply.carrying, "nearby station still awaits the actual handoff"))
                yield break;
            yield return Tap(Key.E);
            if (!Check(World.riverSupply.delivered && !World.riverSupply.carrying && host.SupplyCount(MealId) == 0 &&
                host.SupplyCount(BoiledWaterId) == 0, "E completes the same goal and consumes exactly the requested supplies")) yield break;

            if (ice)
            {
                int frozenRevision = field.RouteRevision;
                var environment = host.GetComponent<EnvironmentWorldHost>();
                if (!ApplyThermalPulse(environment, middle + Vector3.up * .75f, 430000, 1.7)) yield break;
                yield return Wait(() => field.RouteRevision != frozenRevision &&
                    !field.CanNavigate(nearBank, farBank, false, .22f, host.SandboxBlockers), 8,
                    "a melted segment invalidates the previously traversable ice lane");
                if (failed) yield break;
                var route = new List<Vector3>();
                Check(field.FindRoute(farBank, nearBank,
                    (from, to) => field.CanNavigate(from, to, false, .22f, host.SandboxBlockers), route) &&
                    route.Count > 1, "the route graph selects a detour after the direct lane melts");
            }
        }

        private IEnumerator WalkRiverLeg(Vector3 point, float tolerance, Action observe)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 35;
            while (PlanarDistanceSquared(host.Actor.transform.position, point) > tolerance * tolerance &&
                Time.realtimeSinceStartupAsDouble < deadline)
            {
                host.View.AlignHeading(point - host.Actor.transform.position);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                observe?.Invoke();
                yield return null;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Check(PlanarDistanceSquared(host.Actor.transform.position, point) <= (tolerance + .35f) * (tolerance + .35f),
                $"walked to x{point.x:0.0}, z{point.z:0.0} from the current position · reached {host.Actor.transform.position}");
        }

        private void LogIceTiles()
        {
            var field = host.GetComponent<EnvironmentWorldHost>();
            var tiles = field.GetComponentsInChildren<ThermalSupportTile>();
            var lines = new List<string>();
            foreach (var tile in tiles)
                if (field.TryReadBody(tile.GetComponent<EnvironmentBody>(), out var sample))
                    lines.Add($"{tile.transform.position}: {sample.TemperatureCelsius:F2} C, liquid {sample.LiquidFraction:F2}, active {sample.Active}");
            File.WriteAllLines(Path.Combine(output, "ice-tiles.txt"), lines);
        }

        private IEnumerator ProbeFieldSignals()
        {
            var reporter = host.Witnesses.Single(item => item.Identity == "guard-route");
            var recipient = host.Witnesses.Single(item => item.Identity == "guard-companion");
            var watch = Mission.Tuning.witnesses.Single(item => item.id == reporter.Identity);
            yield return Wait(() => reporter.Presence && recipient.Presence &&
                PlanarDistanceSquared(reporter.transform.position, watch.post) < .1f, 65, "guards attend their posts");
            if (failed) yield break;
            Vector3 away = reporter.transform.position - recipient.transform.position;
            away.y = 0;
            Vector3 sound = Ground(reporter.transform.position + away.normalized * 1.45f);
            Mission.Signal(MissionClue.Sound, sound, 4.25f, 4);
            yield return Wait(() => reporter.Memory.HasClue && reporter.Memory.ClueOrigin == ClueOrigin.Perceived &&
                recipient.Memory.HasClue && recipient.Memory.ClueOrigin == ClueOrigin.Reported &&
                recipient.Memory.ClueReporter == reporter.Identity && recipient.Objective == GuardObjective.Investigate,
                7, "a guard investigates an environmental sound and the companion knows who reported the location");
            if (failed) yield break;
            if (!Check(reporter.Memory.ConfirmedIdentity == null && recipient.Memory.ConfirmedIdentity == null &&
                Mission.Fact(reporter.Identity).reportedAt < 0 && Mission.Fact(recipient.Identity).reportedAt < 0,
                "an investigation or relay does not fabricate a confirmed sighting or city report")) yield break;
            yield return Wait(() => Mission.Data.clues.All(signal => signal.kind != MissionClue.Sound),
                8, "local sound expires on the simulation clock");
        }

        private IEnumerator ProbeRouteStreaming()
        {
            var field = host.Field;
            var world = field.World;
            Vector3 origin = host.Actor.transform.position;
            Vector3 destination = origin + Vector3.ProjectOnPlane(host.View.Forward, Vector3.up).normalized;
            if (!Check(field.CanNavigate(origin, destination, false, .22f, host.SandboxBlockers),
                "the local route has ground when its streamed region is ready")) yield break;
            if (!Check(host.SetPanel(PlayerPanel.WorldMap) == PlayerCommandResult.Ok, "pause actor simulation during the focus change"))
                yield break;
            var anchor = new GameObject("Streaming proof focus");
            anchor.transform.position = new Vector3(-origin.x, origin.y, -origin.z);
            int initialRevision = field.RouteRevision;
            try
            {
                world.SetFocus(anchor.transform);
                yield return Wait(() => !world.IsReadyAt(origin) && field.RouteRevision != initialRevision,
                    90, "the original cell unloads and invalidates cached routes");
                if (failed) yield break;
                if (!Check(!field.CanNavigate(origin, destination, false, .22f, host.SandboxBlockers),
                    "a path cannot use terrain while its cell is unloaded")) yield break;
                int unloadedRevision = field.RouteRevision;
                world.SetFocus(host.Actor.transform);
                yield return Wait(() => world.IsReadyAt(origin) && field.RouteRevision != unloadedRevision &&
                    field.CanNavigate(origin, destination, false, .22f, host.SandboxBlockers),
                    90, "returning focus reloads ground and restores the route");
            }
            finally
            {
                if (world) world.SetFocus(host.Actor.transform);
                Destroy(anchor);
                if (!failed) host.SetPanel(PlayerPanel.None);
            }
        }

        private static float PlanarDistanceSquared(Vector3 first, Vector3 second)
        {
            Vector3 offset = first - second;
            offset.y = 0;
            return offset.sqrMagnitude;
        }
    }
}
