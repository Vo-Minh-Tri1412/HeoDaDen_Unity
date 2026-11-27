using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace MochiGrove.TitanMission.Integration
{
    public sealed class TitanV004Verification : MonoBehaviour
    {
        [SerializeField] private TitanMissionHost host;
        [SerializeField] private int[] shortEggs, bypassEggs;
        [SerializeField] private Vector3[] bypassWalk;
        [SerializeField] private Vector3 bridgeFrom, bridgeTo;
        private Keyboard keyboard;
        private Mouse mouse;
        private string output;
        private bool failed;
        private readonly HashSet<string> sawUnreported = new HashSet<string>(StringComparer.Ordinal);
        private MissionSession Mission => host.Session;

        private void Start()
        {
            output = TitanMissionHost.VerifyPath();
            if (output == null) return;
            Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            StartCoroutine(CheckRoute());
        }

        private IEnumerator CheckRoute()
        {
            var args = System.Environment.GetCommandLineArgs();
            bool resumed = args.Contains("-titanReload");
            bool detour = args.Contains("-v004Detour");
            bool guard = args.Contains("-v004Guard");
            var selected = detour ? bypassEggs : shortEggs;
            yield return WaitFor(() => host.Ready && host.Actor.Motor.Grounded, 125, "streaming creates TerrainCollider before entering the route");
            if (failed) yield break;
            if (!Check(host.Field.Settled && host.Field.World.LoadsStarted > 0 &&
                    host.Field.World.TryGetGround(host.Actor.transform.position, out var terrain) && terrain.collider is TerrainCollider &&
                    (host.Actor.transform.position - terrain.point).sqrMagnitude < .8f,
                "player grounded on streamed v004 TerrainCollider")) yield break;
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            host.ScopeDevices(keyboard, mouse);
            string sightPath = Path.Combine(output, "sight-events.csv");
            if (File.Exists(sightPath))
                foreach (string line in File.ReadLines(sightPath))
                    sawUnreported.Add(line.Split(',')[0]);
            Mission.Changed += RecordWitnessEvent;
            if (resumed)
            {
                if (!Check(Mission.IsField && Mission.Data.riverFrozen == !detour && Mission.Data.eggSlot == selected[0] &&
                    Mission.Data.clock > 0 && !Mission.Data.atWall, "reload keeps mid-route egg, clock and crossing state")) yield break;
                yield return Shot("Resumed.png");
            }
            else
            {
                if (!Check(selected != null && selected.Length > 1, "route egg sequence authored")) yield break;
                yield return Shot("Spawn-v004.png");
                yield return VerifyCrossing(detour);
                if (failed) yield break;
                yield return Hide(selected[0]);
                if (failed) yield break;
                yield return Tap(Key.F5);
                if (!Check(File.Exists(Path.Combine(output, "mission.json")), "F5 stores the v004 game")) yield break;
                Finish("mid");
                yield break;
            }

            host.Place(Support(Mission.Tuning.eggSlots[selected[0]] + SideOffset(15)));
            yield return WaitFor(() => NearXZ(Mission.Data.titan, Mission.Tuning.eggSlots[selected[0]], 1.6f),
                48, "The Blue follows the saved egg while keeping terrain support");
            if (failed) yield break;
            yield return Camp();
            if (failed) yield break;
            for (int i = 1; i < selected.Length; i++)
            {
                yield return Hide(selected[i]);
                if (failed) yield break;
                var target = Mission.Tuning.eggSlots[selected[i]];
                host.Place(Support(target + SideOffset(15)));
                yield return WaitFor(() => NearXZ(Mission.Data.titan, target, 1.6f), 48,
                    $"The Blue reaches authored lure point {selected[i]} on v004");
                if (failed) yield break;
            }

            var role = guard ? WitnessRole.Guard : WitnessRole.Trusted;
            yield return WaitFor(() => Mission.Data.witnesses.Any(entry => entry.role == role && entry.seenAt >= 0),
                48, "NPC sees The Blue via terrain-occluded line of sight");
            if (failed) yield break;
            var witness = Mission.Data.witnesses.First(entry => entry.role == role && entry.seenAt >= 0);
            if (!Check(sawUnreported.Contains(witness.id),
                "sight alone is neither arrival nor outcome")) yield break;
            yield return Shot("Witness.png");
            yield return WaitFor(() => witness.reportedAt > witness.seenAt && (guard ? Mission.SearchActive : Mission.PublicKnown),
                48, "witness travels, arrives and gives a report");
            if (failed) yield break;
            if (!Check(guard ? Mission.Data.searchCause is MissionCause.GuardEscape or MissionCause.GuardReport :
                    Mission.Data.publicCause == MissionCause.TrustedReport,
                "outcome has a source respected by the mission rules")) yield break;
            yield return Tap(Key.M);
            yield return Shot("Outcome.png");
            Finish("outcome");
        }

        private void RecordWitnessEvent(string message)
        {
            foreach (var witness in Mission.Data.witnesses)
            {
                if (witness.seenAt < 0 || witness.arrivedAt >= 0 || witness.escapedAt >= 0 || witness.reportedAt >= 0 ||
                    witness.seenAt != Mission.Data.clock || !sawUnreported.Add(witness.id)) continue;
                File.AppendAllText(Path.Combine(output, "sight-events.csv"), FormattableString.Invariant(
                    $"{witness.id},{witness.role},{witness.seenAt:F4},{witness.reportedAt},{Mission.Data.publicCause},{Mission.Data.searchCause}\n"));
            }
        }

        private IEnumerator VerifyCrossing(bool detour)
        {
            var middle = (bridgeFrom + bridgeTo) * .5f;
            if (!Check(host.Field.InWetChannel(middle) && !host.CanEnter(middle), "water blocks travel before freezing"))
                yield break;
            if (detour)
            {
                if (!Check(bypassWalk.Length >= 2, "covered bypass path authored")) yield break;
                host.Place(Support(bypassWalk[0]));
                for (int i = 1; i < bypassWalk.Length; i++)
                {
                    yield return WalkTo(bypassWalk[i], 35);
                    if (failed) yield break;
                }
                if (!Check(!Mission.Data.riverFrozen, "bypass route crosses without an ice bridge")) yield break;
                yield return Shot("Bypass.png");
            }
            else
            {
                var station = host.Sites.Single(value => value.Kind == MissionSiteKind.River);
                host.Place(Support(station.transform.position));
                yield return Tap(Key.E);
                yield return null;
                if (!Check(Mission.Data.riverFrozen && host.CanEnter(middle) &&
                        host.Field.TrySurface(middle, out var deck) && deck.collider is BoxCollider &&
                        Mission.Data.clues.Any(clue => clue.kind == MissionClue.IceBridge),
                    "ice collider opens the surveyed shortcut and leaves a clue")) yield break;
                host.Place(Support(bridgeFrom));
                yield return WalkTo(bridgeTo, 35);
                if (failed) yield break;
                yield return Shot("Ice-bridge.png");
            }
        }

        private IEnumerator Camp()
        {
            var camp = host.Sites.Single(value => value.Kind == MissionSiteKind.Camp);
            host.Place(Support(camp.transform.position));
            double start = Mission.Data.clock;
            var prior = host.Witnesses.Select(npc => npc.transform.position).ToArray();
            yield return Tap(Key.Digit2);
            yield return Tap(Key.R);
            if (!Check(Mission.Data.restUntil > Mission.Data.clock &&
                    Mission.Data.clues.Any(clue => clue.kind == MissionClue.Smoke) &&
                    Mission.Data.clues.Any(clue => clue.kind == MissionClue.Scent),
                "cooking produces smoke and scent, rest starts on the shared clock")) yield break;
            yield return Shot("Camp.png");
            yield return WaitFor(() => Mission.Data.clock >= Mission.Data.restUntil, 20, "world clock advances while resting");
            if (failed) yield break;
            bool moved = host.Witnesses.Where((npc, index) => !NearXZ(npc.transform.position, prior[index], .15f)).Any();
            Check(Mission.Data.clock >= start + Mission.Tuning.restDuration && moved,
                "NPC schedule runs during the rest interval");
        }

        private IEnumerator Hide(int index)
        {
            var point = Mission.Tuning.eggSlots[index];
            host.Place(Support(point));
            yield return Tap(Key.E);
            Check(Mission.Data.eggSlot == index, "native interaction places an egg " + index);
        }

        private IEnumerator WalkTo(Vector3 point, float timeout)
        {
            double until = Time.realtimeSinceStartupAsDouble + timeout;
            while (!NearXZ(host.Actor.transform.position, point, .75f) && Time.realtimeSinceStartupAsDouble < until)
            {
                host.View.AlignHeading(point - host.Actor.transform.position);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.LeftShift));
                yield return null;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            Check(NearXZ(host.Actor.transform.position, point, .75f), "native WASD crossing reaches the surveyed far side");
            yield return null;
        }

        private Vector3 Support(Vector3 point) => host.Field.TrySurface(point, out var ground)
            ? ground.point + Vector3.up * .11f : point;
        private Vector3 SideOffset(float amount) => Vector3.Cross(Vector3.up, host.Field.Heading.normalized) * amount;
        private static bool NearXZ(Vector3 first, Vector3 second, float tolerance)
        {
            Vector3 delta = first - second;
            return delta.x * delta.x + delta.z * delta.z <= tolerance * tolerance;
        }

        private IEnumerator Tap(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private IEnumerator Shot(string file)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(output, file));
            yield return null;
            yield return null;
        }

        private IEnumerator WaitFor(Func<bool> ready, float timeout, string label)
        {
            double until = Time.realtimeSinceStartupAsDouble + timeout;
            while (!ready() && Time.realtimeSinceStartupAsDouble < until) yield return null;
            Check(ready(), label);
        }

        private bool Check(bool condition, string label)
        {
            if (condition) return true;
            failed = true;
            File.WriteAllText(Path.Combine(output, "failed.txt"), label);
            Debug.LogError("[v004 Proof] " + label);
            Application.Quit(3);
            return false;
        }

        private void Finish(string marker)
        {
            if (!Check(host.Save(false), "save route payload")) return;
            File.WriteAllText(Path.Combine(output, marker + "-pass.txt"), FormattableString.Invariant(
                $"clock={Mission.Data.clock:F3} egg={Mission.Data.eggSlot} bridge={Mission.Data.riverFrozen} public={Mission.Data.publicCause} search={Mission.Data.searchCause} loaded={host.Field.World.ActiveCellCount}"));
            Application.Quit();
        }

        private void OnDestroy()
        {
            if (host && Mission != null) Mission.Changed -= RecordWitnessEvent;
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
        }
    }
}
