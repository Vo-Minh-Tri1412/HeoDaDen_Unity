using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerMap.Runtime;
using MochiGrove.TitanMission.Integration;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MochiGrove.TitanMission.Tests.PlayMode
{
    public sealed class SandboxWaveThreeTests
    {
        private SandboxScenarioWorld world;

        [UnitySetUp]
        public IEnumerator Load()
        {
            world = new SandboxScenarioWorld();
            yield return world.Load(manual: true);
        }

        [UnityTearDown]
        public IEnumerator Unload() => world.Unload();

        [UnityTest]
        public IEnumerator ExplorerReceivesTheWaypointReportOnlyWhenTheOrbArrives()
        {
            var host = world.Host;
            world.Advance(.25);
            Vector3 from = world.Ground(host.TabbyPosition);
            Vector3 goal = world.Ground(from + Vector3.right * 3);
            world.PlacePlayer(from);
            Assert.That(host.SetWaypoint(host.Map.WorldToUv(goal)), Is.EqualTo(PlayerCommandResult.Ok));
            Assert.That(host.RequestTabbyScout(), Is.True);
            for (int i = 0; i < 180 && host.TabbyPacket == null; i++)
                world.Advance(SimulationClock.StepSeconds);
            Assert.That(host.TabbyPacket, Is.Not.Null);
            Assert.That(host.TabbyReceivedTick, Is.LessThan(0));
            var journal = new List<KnowledgeRead>();
            host.PlayerKnowledgeRead.Collect(host.AgentTick, journal);
            Assert.That(journal.Any(row => row.Entry.ReceiptId == host.TabbyPacket), Is.False);
            Assert.That(host.SetPanel(PlayerPanel.WorldMap), Is.EqualTo(PlayerCommandResult.Ok));
            Assert.That(GameObject.Find("KnowledgeJournal"), Is.Not.Null);
            Assert.That(GameObject.Find("OrbPackets"), Is.Not.Null);
            host.SetPanel(PlayerPanel.None);

            yield return world.Reload();
            host = world.Host;
            world.Advance(3);
            host.PlayerKnowledgeRead.Collect(host.AgentTick, journal);
            var entries = journal.Where(row => row.Entry.ReceiptId == host.TabbyPacket).ToArray();
            Assert.That(entries, Has.Length.EqualTo(1));
            Assert.That(entries[0].Entry.AcquiredTick, Is.EqualTo(host.TabbyReceivedTick));

            yield return world.Reload();
            world.Host.PlayerKnowledgeRead.Collect(world.Host.AgentTick, journal);
            Assert.That(journal.Count(row => row.Entry.ReceiptId == world.Host.TabbyPacket), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator TravellerChoosesTheShopThenContinueClosesTheConversation()
        {
            world.ApproachWitness("civilian-traders");
            world.Advance(.55);
            var host = world.Host;
            Assert.That(host.StartVendorDialogue(), Is.True);
            world.Advance(2.4);
            var panel = GameObject.Find("Dialogue");
            Assert.That(panel, Is.Not.Null);
            var choice = panel.GetComponentsInChildren<Button>().Single(button => button.name == "Option0");
            choice.onClick.Invoke();
            world.Advance(.1);
            Assert.That(GameObject.Find("Dialogue"), Is.Not.Null);
            choice.onClick.Invoke();
            world.Advance(.1);
            Assert.That(GameObject.Find("Dialogue"), Is.Null);
            Assert.That(GameObject.Find("Trade"), Is.Not.Null);
            Assert.That(host.Actor.ActionGate.IsBusy, Is.False);

            yield return world.Reload();
            Assert.That(GameObject.Find("Dialogue"), Is.Null);
            Assert.That(GameObject.Find("Trade"), Is.Null);
            Assert.That(world.Host.Actor.ActionGate.IsBusy, Is.False);
        }

        [UnityTest]
        public IEnumerator AStoneImpactNearThePostLeavesOneAudibleTraceAndContinueDoesNotReplayIt()
        {
            var witness = world.ApproachWitness("guard-route");
            var host = world.Host;
            world.Advance(.25);
            Vector3 point = world.Ground(witness.transform.position + witness.PostFacing * 2.8f);
            host.CommitWorldImpact("combat.hit_armor", point, "stone", 1);
            var rows = new List<AgentTrace>();
            host.Session.TraceField.CollectActive(host.Session.TraceRegion, host.AgentTick, rows);
            var impact = rows.Single(row => row.KindId == TitanMissionHost.SandboxNoise && row.Location.Position == point);
            world.Advance(.5);
            Assert.That(host.WitnessHeardTrace(witness, impact.TraceId), Is.True);

            yield return world.Reload();
            host = world.Host;
            rows.Clear();
            host.Session.TraceField.CollectActive(host.Session.TraceRegion, host.AgentTick, rows);
            Assert.That(rows.Count(row => row.TraceId == impact.TraceId), Is.EqualTo(1));
            world.Advance(1.6);
            Assert.That(host.Session.TraceField.IsActive(impact.TraceId, host.AgentTick), Is.False);
        }

        [UnityTest]
        public IEnumerator TravellerLearnsAGuidesPatrolWindowAndKeepsItAfterContinue()
        {
            world.ApproachWitness("trusted-route");
            world.Advance(.55);
            var host = world.Host;
            var rows = new List<KnowledgeRead>();
            host.PlayerKnowledgeRead.Collect(host.AgentTick, rows);
            Assert.That(rows.Any(row => row.Entry.Source == KnowledgeSource.LearnedRoutine), Is.False);
            Assert.That(host.LearnPatrolDisclosure(), Is.True);
            Assert.That(host.SetPanel(PlayerPanel.WorldMap), Is.EqualTo(PlayerCommandResult.Ok));
            var slider = GameObject.Find("DaySlider").GetComponent<Slider>();
            slider.value = 500;
            yield return null;
            Assert.That(GameObject.Find("KnowledgeMark"), Is.Not.Null);
            host.SetPanel(PlayerPanel.None);

            yield return world.Reload();
            host = world.Host;
            host.PlayerKnowledgeRead.Collect(host.AgentTick, rows);
            var schedule = rows.Single(row => row.Entry.Source == KnowledgeSource.LearnedRoutine).Entry;
            Assert.That(schedule.Routine.Value.ContainsMinute(500), Is.True);
            Assert.That(schedule.Routine.Value.ContainsMinute(600), Is.False);
            Assert.That(schedule.Details.Route.Points, Has.Count.EqualTo(2));
            Assert.That(host.LearnPatrolDisclosure(), Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SoldierUsesAVisibleReactionWhenHeSeesTuxedoNearTheBlue(bool actFrightened)
        {
            var host = world.Host;
            var witness = world.ApproachWitness("guard-route");
            if (actFrightened)
            {
                host.ToggleActing("<Keyboard>/tab");
                Assert.That(GameObject.Find("ActingPalette"), Is.Null);
                host.ToggleActing("<Keyboard>/f2");
                var palette = GameObject.Find("ActingPalette");
                Assert.That(palette, Is.Not.Null);
                palette.GetComponentsInChildren<Button>().Single(button => button.name == "frightened").onClick.Invoke();
            }

            Vector3 forward = witness.PostFacing;
            Vector3 side = Vector3.Cross(Vector3.up, forward);
            world.PlacePlayer(witness.transform.position + forward * 4 - side * 1.1f);
            world.PlaceTitan(witness.transform.position + forward * 8 + side * 1.3f);
            Physics.SyncTransforms();
            world.Advance(.32);
            Assert.That(witness.PlayerDecision.Attitude,
                actFrightened ? Is.LessThan(AgentAttitude.Suspicious) :
                    Is.GreaterThanOrEqualTo(AgentAttitude.Suspicious));
        }

        [Test]
        public void CivilianReportOnlyAppearsAfterTheCourierReachesTheGuards()
        {
            var host = world.Host;
            var groups = host.Session.Tuning.witnesses.Where(route => route.role == MochiGrove.TitanMission.Runtime.WitnessRole.CivilianGroup).ToArray();
            world.Advance(groups.Max(route => route.departure + route.transit) + .4);
            var notices = new List<CornerNotice>();
            world.PlaceTitan(groups[1].post + Vector3.right * 15);
            world.Advance(1.5);
            host.IncidentNotices.Collect(host.AgentTick, notices);
            Assert.That(notices, Is.Empty);
            for (int tick = 0; tick < 1200 && host.Session.ReportedGroups == 0; tick++)
                world.Advance(SimulationClock.StepSeconds);
            Assert.That(host.Session.ReportedGroups, Is.GreaterThan(0));
            host.IncidentNotices.Collect(host.AgentTick, notices);
            Assert.That(notices.Single().TextKey, Is.EqualTo("hud.notice.civilian_reported_to_guards"));
        }

        [UnityTest]
        public IEnumerator ProfileWaveThreeDuringTravelAndAnImpact()
        {
            var host = world.Host;
            var witness = world.ApproachWitness("guard-route");
            var markers = new[] { TitanMissionHost.KnowledgeMarker, TitanMissionHost.DialogueMarker,
                TitanMissionHost.AcousticMarker };
            var names = new[] { "Knowledge", "Dialogue", "Acoustics" };
            const ProfilerRecorderOptions options = ProfilerRecorderOptions.StartImmediately |
                ProfilerRecorderOptions.CollectOnlyOnCurrentThread | ProfilerRecorderOptions.SumAllSamplesInFrame;
            var recorders = markers.Select(marker => new ProfilerRecorder(marker, 2, options)).ToArray();
            try
            {
                yield return null;
                const int ticks = 90;
                host.SetPanel(PlayerPanel.WorldMap);
                host.SetPanel(PlayerPanel.None);
                host.CommitWorldImpact("combat.hit_armor", witness.transform.position + witness.PostFacing * 3.1f, "stone", 1);
                host.Actor.ProcessInput(new GameplayInputFrame(Vector2.up, Vector2.zero, false, false, false, false,
                    false, false, false), 0);
                world.Advance(ticks * SimulationClock.StepSeconds);
                var traces = new List<AgentTrace>();
                host.Session.TraceField.CollectActive(host.Session.TraceRegion, host.AgentTick, traces);
                Assert.That(traces.Any(trace => trace.TraceId.Contains("ground-contact") &&
                    trace.Source.Equals(TitanMissionHost.PlayerAgentId)), Is.True, "Walking should leave an audible foot contact.");
                yield return null;
                for (int i = 0; i < recorders.Length; i++)
                {
                    var recorder = recorders[i];
                    Assert.That(recorder.Valid && recorder.Count > 0, Is.True, names[i]);
                    var sample = recorder.GetSample(recorder.Count - 1);
                    Debug.Log(FormattableString.Invariant(
                        $"[I3 profile] {names[i]}: {sample.Value / 1_000_000d:F5} ms over {ticks} ticks, {sample.Count} samples"));
                }
            }
            finally
            {
                foreach (var recorder in recorders) recorder.Dispose();
            }
        }
    }
}
