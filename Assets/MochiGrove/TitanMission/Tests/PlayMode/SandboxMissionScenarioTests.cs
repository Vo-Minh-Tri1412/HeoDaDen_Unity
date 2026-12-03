using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Trade;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.TitanMission.Integration;
using MochiGrove.TitanMission.Runtime;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MochiGrove.TitanMission.Tests.PlayMode
{
    public sealed class SandboxMissionScenarioTests
    {
        private SandboxScenarioWorld world;

        [UnitySetUp]
        public IEnumerator LoadSandbox()
        {
            world = new SandboxScenarioWorld();
            yield return world.Load(manual: true);
        }

        [UnityTearDown]
        public IEnumerator UnloadSandbox() => world.Unload();

        [Test]
        public void FieldQueriesDistinguishReadyBlockedAndUnloaded()
        {
            MissionField field = world.Host.Field;
            Vector3 camp = world.Host.FieldStart;
            var unsupported = new Vector3(-20000, 0, -20000);
            var distantCell = new Vector3(-7500, 0, -7500);
            Assert.That(field.StreamAt(camp, includePresentation: true), Is.EqualTo(FieldReadiness.Ready));
            Assert.That(field.StreamAt(unsupported), Is.EqualTo(FieldReadiness.Blocked));
            Assert.That(field.StreamAt(distantCell), Is.EqualTo(FieldReadiness.Unknown));
            Assert.That(field.SupportAt(camp, heavy: false), Is.EqualTo(FieldReadiness.Ready));
            Assert.That(field.SupportAt(unsupported, heavy: true), Is.EqualTo(FieldReadiness.Blocked));
            Assert.That(field.TrySurface(camp, out var hit), Is.True);
            Assert.That(hit.point, Is.EqualTo(world.Ground(camp)));
        }

        [UnityTest]
        public IEnumerator RecordsAgentPhaseTimingsDuringGuardRecognition()
        {
            var route = world.Mission.Tuning.witnesses.Single(w => w.id == "guard-route");
            world.Advance(route.departure + route.transit + .4);
            var witness = world.Witness(route.id);
            var forward = Vector3.ProjectOnPlane(witness.transform.forward, Vector3.up).normalized;
            world.PlaceTitan(route.post + forward * 14);
            var phases = new[]
            {
                ("Agents.Step", TitanMissionHost.AgentStepMarker),
                ("TheBlue.Step", TitanLure.StepMarker),
                ("Witness.Step", MissionWitnessView.StepMarker),
                ("Witness.Scan", MissionWitnessView.ScanMarker),
                ("AgentAppraisal", TitanMissionHost.AppraisalMarker),
                ("Wildlife.Step", WildlifeActor.StepMarker),
                ("Wildlife.Scan", WildlifeActor.ScanMarker),
                ("Horse.Step", TitanMissionHost.HorseStepMarker)
            };
            const ProfilerRecorderOptions options = ProfilerRecorderOptions.StartImmediately |
                ProfilerRecorderOptions.CollectOnlyOnCurrentThread | ProfilerRecorderOptions.SumAllSamplesInFrame;
            var recorders = phases.Select(phase => new ProfilerRecorder(phase.Item2, 2, options)).ToArray();
            try
            {
                yield return null;
                const int ticks = 90;
                world.Advance(ticks * SimulationClock.StepSeconds);
                yield return null;
                Assert.That(world.Mission.Fact(route.id).seenAt, Is.GreaterThanOrEqualTo(0));
                for (int i = 0; i < recorders.Length; i++)
                {
                    var recorder = recorders[i];
                    Assert.That(recorder.Valid && recorder.Count > 0, Is.True, phases[i].Item1);
                    var sample = recorder.GetSample(recorder.Count - 1);
                    var totalMs = sample.Value / 1_000_000d;
                    Assert.That(totalMs, Is.GreaterThan(0), phases[i].Item1);
                    Debug.Log(FormattableString.Invariant(
                        $"[v004 agent profile] {phases[i].Item1} {totalMs:F3} ms total / {ticks} ticks ({totalMs / ticks:F4} ms/tick), {sample.Count} samples"));
                }
            }
            finally
            {
                foreach (var recorder in recorders) recorder.Dispose();
            }
        }

        [UnityTest]
        public IEnumerator SoldierQuestionsStrangerThenRaisesAlarmAfterSeeingCast()
        {
            var soldier = world.ApproachWitness("guard-route");
            var host = world.Host;
            var id = new AgentId(soldier.Identity);
            world.Advance(.45);
            yield return null;
            Assert.That(soldier.PlayerDecision.IntentId, Is.EqualTo("question"));
            Assert.That(soldier.SpokenToPlayer, Is.True);
            Assert.That(host.Attention.TryGetAttention(id, TitanMissionHost.PlayerAgentId, host.AgentTick, out var attention));
            Assert.That(attention.Attitude, Is.EqualTo(AgentAttitude.Normal));
            var arcs = UnityEngine.Object.FindObjectsByType<Image>()
                .Where(image => image.name == "Arc" && image.transform.parent?.parent?.name == "AwarenessEdge").ToArray();
            Assert.That(arcs.Any(image => image.color == Color.white), Is.True);

            host.RecordAgentCast("fire", CastDelivery.Placed);
            world.Advance(.85);
            yield return null;
            Assert.That(soldier.PlayerDecision.Attitude, Is.EqualTo(AgentAttitude.Alarmed));
            Assert.That(arcs.Any(image => image.gameObject.activeInHierarchy && image.color == Color.red), Is.True);
            Assert.That(world.Mission.Fact(soldier.Identity).seenAt, Is.LessThan(0));
        }

        [Test]
        public void CivilianGreetsTravellerThenPanicsOnVisibleCast()
        {
            var civilian = world.ApproachWitness("civilian-traders");
            world.Advance(.5);
            Assert.That(civilian.PlayerDecision.IntentId, Is.EqualTo("greet"));
            Assert.That(civilian.SpokenToPlayer, Is.True);
            world.Host.RecordAgentCast("ice", CastDelivery.Drawn);
            world.Advance(.5);
            Assert.That(civilian.Physical.fleeUntil, Is.GreaterThan(world.Host.AgentTick));
            Assert.That(world.Host.OpenAgentTrade(), Is.False);
        }

        [Test]
        public void ReleasedChokeholdLeavesSoldierUnconsciousThenSoldierWakes()
        {
            var soldier = world.ApproachWitness("guard-route");
            Assert.That(world.Host.TryStartSandboxVerb("sneak", null), Is.True);
            world.PlacePlayer(soldier.transform.position - soldier.PostFacing.normalized * 1.8f);
            world.Advance(.5);
            Assert.That(world.Host.TryStartSandboxVerb("chokehold", soldier), Is.True);
            world.Advance(1.55);
            Assert.That(soldier.Physical.wakeAt, Is.GreaterThan(world.Host.AgentTick));
            world.Host.ReleaseSandboxVerb();
            world.Advance(10.1);
            Assert.That(soldier.Physical.wakeAt, Is.EqualTo(-1));
            Assert.That(world.Mission.Fact(soldier.Identity).diedAt, Is.LessThan(0));
        }

        [Test]
        public void CirclingBirdsLeadToAnInvestigationAndExposedBodyIsReported()
        {
            var host = world.Host;
            var witness = world.ApproachWitness("guard-route");
            var mission = world.Mission;
            world.PlacePlayer(host.FieldStart);
            world.PlaceTitan(mission.Tuning.sandboxNest);
            Vector3 point = world.Ground(witness.transform.position + witness.PostFacing * 11);
            const string casualty = "guard-companion";
            Assert.That(mission.Kill(casualty, point), Is.True);
            host.AgentInformation.ScanDeaths();
            Assert.That(host.AgentInformation.Bodies.TryGetBody(SandboxInformation.BodyId(casualty), out var body), Is.True);
            Assert.That(host.MoveBody(body, false, point, "concealed"), Is.True);
            Assert.That(mission.SearchActive, Is.False);

            world.Advance(1);
            Assert.That(witness.HasLiveInvestigation(mission.Data.clock), Is.True);
            Assert.That(mission.Fact(casualty).bodyFoundAt, Is.LessThan(0));
            Assert.That(host.AgentInformation.Bodies.TryGetBody(SandboxInformation.BodyId(casualty), out body), Is.True);
            Vector3 heading = Vector3.ProjectOnPlane(witness.Eyes.forward, Vector3.up).normalized;
            Vector3 exposed = world.Ground(witness.transform.position + heading * 2.5f);
            Assert.That(((MissionField)host.Field).IsUnoccluded(witness.Eyes.position, exposed + Vector3.up * .3f,
                witness.OcclusionMask), Is.True, "The exposed body must be in the witness's line of sight.");
            Assert.That(host.MoveBody(body, false, exposed, "intact"), Is.True);
            world.Advance(.35);
            Assert.That(mission.Fact(casualty).bodyFoundAt, Is.GreaterThanOrEqualTo(0));
            Assert.That(mission.SearchActive, Is.False);
            world.Advance(witness.Route.transit + 6);
            Assert.That(mission.Fact(casualty).bodyReportedAt, Is.GreaterThanOrEqualTo(mission.Fact(casualty).bodyFoundAt));
            Assert.That(mission.Data.searchCause, Is.EqualTo(MissionCause.CasualtyReport));
        }

        [Test]
        public void TenDeathsInOneIncidentAndMissedCheckInStartSearch()
        {
            var mission = world.Mission;
            var host = world.Host;
            world.Advance(.05);
            var guard = world.Witness("guard-route");
            var point = host.AgentInformation.Point(guard.Route.post);
            string area = SandboxInformation.Area(point.Position);
            Assert.That(mission.Kill(guard.Identity, point.Position), Is.True);
            host.AgentInformation.ScanDeaths();
            Assert.That(host.AgentInformation.Bodies.TryGetBody(SandboxInformation.BodyId(guard.Identity), out var body), Is.True);
            // Remove the physical evidence so this fixture exercises the missed check-in, even with a living patrol nearby.
            Assert.That(host.AgentInformation.Bodies.TryUpdateBody(new BodyEvidence(body.BodyId, body.Deceased, body.Location,
                body.Rotation, body.MassKg, "burned", body.LootContainerId, BodyDisposition.Destroyed, default, null,
                body.Revision + 1), body.Revision), Is.True);
            // The playable layout has two patrol views. The remaining casualties supply an unloaded unit
            // to the same command store so the scenario does not add permanent actors to the sandbox.
            for (int i = 1; i < 10; i++)
                Assert.That(host.AgentInformation.Command.RecordCasualty(new CasualtyFact("fixture-death:" + i,
                    new AgentId("fixture-soldier:" + i), SandboxInformation.Unit, area, null, point, host.AgentTick)), Is.True);
            Assert.That(mission.SearchActive, Is.False);
            world.Advance(79);
            Assert.That(mission.SearchActive, Is.False);
            world.Advance(2);
            Assert.That(mission.Data.searchCause, Is.EqualTo(MissionCause.MassCasualties));
            Assert.That(mission.Data.searchTriggerTick, Is.LessThan(mission.Data.searchDecisionTick));
            Assert.That(mission.Data.searchDeploymentTick, Is.GreaterThanOrEqualTo(mission.Data.searchDecisionTick));
        }

        [Test]
        public void HerdTemplateFleesTheBlue()
        {
            var herd = world.Host.Wildlife.Single(animal => animal.Identity == "forager-plain-01");
            Vector3 start = herd.Record.position;
            world.PlacePlayer(world.Host.FieldStart);
            world.PlaceTitan(start + Vector3.right * 6);
            world.Advance(.25);
            Assert.That(herd.Objective, Is.EqualTo(WildlifeObjective.Flee));
            Assert.That(herd.Record.position.x, Is.LessThan(start.x));
        }

        [UnityTest]
        public IEnumerator CivilianTradesAndRemembersEncounterAfterSaveAndLoad()
        {
            var civilian = world.ApproachWitness("civilian-traders");
            var id = new AgentId(civilian.Identity);
            world.Advance(.5);
            var host = world.Host;
            Assert.That(host.OpenAgentTrade(), Is.True);
            var ration = host.AgentVendorStock.Entries.Single(entry => entry.ItemId == "food.travel-ration");
            Assert.That(host.TryQuoteAgentTrade(TradeDirection.BuyFromVendor, ration.Id, out var quote), Is.True);
            Assert.That(host.TryAgentTrade(TradeDirection.BuyFromVendor, ration.Id, quote, out var receipt), Is.True);
            Assert.That(ration.Quantity, Is.EqualTo(4));
            Assert.That(host.AgentVendorStock.CountOf(quote.CurrencyItemId), Is.EqualTo(14));
            var expectedId = receipt.VendorEncounter.EncounterId;
            var records = new List<AgentEncounter>();
            host.CollectAgentEncounters(id, records);
            Assert.That(records.Count(record => record.EncounterId == expectedId), Is.EqualTo(1));

            yield return world.Reload();
            world.Host.CollectAgentEncounters(id, records = new List<AgentEncounter>());
            var restored = records.Single(record => record.EncounterId == expectedId);
            Assert.That(restored.RecognizedTarget.IsValid, Is.False);
            Assert.That(world.Host.AgentVendorStock.CountOf("food.travel-ration"), Is.EqualTo(4));
            Assert.That(world.Host.AgentVendorStock.CountOf(quote.CurrencyItemId), Is.EqualTo(14));
        }

        [Test]
        public void SandboxBootsIntoCampaignWithAnEggAndFreshSave()
        {
            var mission = world.Mission;
            Assert.That(mission.Data.clock, Is.Zero);
            Assert.That(mission.Data.stage, Is.EqualTo(MissionStage.Campaign));
            Assert.That(mission.Data.schemaVersion, Is.EqualTo(MissionSnapshot.SandboxVersion));
            Assert.That(world.Egg.eggOwner, Is.EqualTo(SandboxEggOwner.Nest));
            Assert.That(world.Egg.eggPosition, Is.EqualTo(new Vector3(2130, 781.1055f, 4840)));
            Assert.That(world.Host.FieldStart, Is.EqualTo(new Vector3(2108.284f, 776.1808f, 4821.355f)));
            Assert.That(world.Host.Actor.transform.position, Is.EqualTo(world.Ground(world.Host.FieldStart) + Vector3.up * .11f));
            Assert.That(world.Host.State.BackpackWorn, Is.True);
            Assert.That(world.Host.SaveFromShell(), Is.True);
            world.Record("mission", "campaign v7");
            world.Record("egg", "Nest");
            world.Advance(SimulationClock.StepSeconds);
            Assert.That(mission.Data.clock, Is.EqualTo(SimulationClock.StepSeconds).Within(1e-7));
            world.Record("mission", "first step");
            world.AssertTrace(nameof(SandboxBootsIntoCampaignWithAnEggAndFreshSave),
                "0 mission campaign v7",
                "0 egg Nest",
                "1 mission first step");
        }

        [Test]
        public void RetrievedEggCanBeStolenWhileTitanRests_AndTitanSearchesFromNest()
        {
            var mission = world.Mission;
            var nest = mission.Tuning.sandboxNest;
            Assert.That(world.Host.State.Objectives.Single(o => o.Id == "take-egg").Complete, Is.False);
            world.PlaceEgg(nest);
            world.PlaceTitan(nest);
            world.Advance(.1);
            Assert.That(world.Egg.eggOwner, Is.EqualTo(SandboxEggOwner.Nest));
            world.Record("the-blue", "egg returned to nest");

            world.PlacePlayer(nest);
            world.Host.Interact();
            Assert.That(world.Egg.eggOwner, Is.EqualTo(SandboxEggOwner.Nest), "Awake Titan guards the egg.");
            world.Record("egg", "guarded");
            world.PlacePlayer(world.Host.FieldStart);
            world.Advance(mission.Tuning.sandboxNestGuardSeconds + .2);
            Assert.That(mission.TitanRestingAtNest, Is.True);
            world.Record("the-blue", "resting at nest");

            world.PlacePlayer(nest);
            world.Host.Interact();
            Assert.That(world.Egg.eggOwner, Is.EqualTo(SandboxEggOwner.Player));
            world.Record("tuxedo", "egg taken");
            world.Advance(.1);
            var titan = world.Host.TitanTransform.GetComponent<TitanLure>();
            Assert.That(titan.Activity, Is.EqualTo("Searching for egg"));
            Assert.That(world.Egg.titanLastScent, Is.EqualTo(nest));
            Assert.That(world.Egg.titanHasDestination, Is.True);
            Assert.That(mission.Completed(mission.CurrentFlowStage.Objectives.Single(o => o.Id == "take-egg")), Is.True);
            world.Record("the-blue", titan.Activity);
            world.PlacePlayer(nest + Vector3.right * 10);
            var bait = world.Ground(world.Host.Actor.transform.position);
            world.Host.View.Camera.transform.SetPositionAndRotation(bait + Vector3.up * 3,
                Quaternion.LookRotation(Vector3.down, Vector3.forward));
            world.Host.Sandbox.PlaceEgg();
            Assert.That(world.Egg.eggOwner, Is.EqualTo(SandboxEggOwner.Ground), world.Host.Message);
            world.Record("tuxedo", "egg placed");
            var placed = world.Egg.eggPosition;
            world.Advance(.2);
            Assert.That(world.Egg.titanLastScent, Is.EqualTo(placed));
            world.Record("the-blue", "new scent");
            world.PlaceTitan(placed);
            world.Advance(SimulationClock.StepSeconds);
            Assert.That(world.Egg.eggOwner, Is.EqualTo(SandboxEggOwner.TheBlue));
            world.Record("the-blue", "egg retrieved again");
            world.AssertTrace(nameof(RetrievedEggCanBeStolenWhileTitanRests_AndTitanSearchesFromNest),
                "6 the-blue egg returned to nest",
                "6 egg guarded",
                "738 the-blue resting at nest",
                "738 tuxedo egg taken",
                "744 the-blue Searching for egg",
                "744 tuxedo egg placed",
                "756 the-blue new scent",
                "757 the-blue egg retrieved again");
        }

        [Test]
        public void CivilianGroupsSeeTitanAndReturn_RecordingTheMissionOutcome()
        {
            var mission = world.Mission;
            var groups = mission.Tuning.witnesses.Where(w => w.role == WitnessRole.CivilianGroup).ToArray();
            Assert.That(groups, Has.Length.EqualTo(4));
            Assert.That(groups.All(w => w.people >= 25 && w.people <= 50), Is.True);
            var simultaneousVisit = groups.Max(w => w.departure + w.transit);
            world.Advance(simultaneousVisit + .4);
            foreach (var group in groups)
                Assert.That(world.Witness(group.id).Presence, Is.True, group.id);
            var companion = world.Witness("guard-companion");
            var hit = new HitRequest(1, 1, "scenario.contact", 100, companion.transform.position, Vector3.right);
            Assert.That(companion.GetComponent<Hurtbox>().Receiver.ReceiveHit(hit).RemainingHealth, Is.Zero);
            Assert.That(mission.Fact(companion.Identity).diedAt, Is.GreaterThanOrEqualTo(0));
            var center = groups[1].post + Vector3.right * 15;
            world.PlaceTitan(center);
            world.Advance(1.5);
            Assert.That(mission.SeenGroups, Is.EqualTo(4), "Four different groups should identify The Blue through sight.");
            Assert.That(mission.ReportedGroups, Is.Zero);
            Assert.That(mission.PublicKnown, Is.False, "Sighting alone is not a public report.");

            world.Advance(18);
            world.RecordWitnesses();
            world.AssertTrace(nameof(CivilianGroupsSeeTitanAndReturn_RecordingTheMissionOutcome),
                "2124 guard-companion died",
                "2157 civilian-farmers seen",
                "2157 civilian-herders seen",
                "2157 civilian-traders seen",
                "2157 civilian-fishing-party seen",
                "2502 civilian-farmers arrived",
                "2502 civilian-farmers reported",
                "2562 civilian-herders arrived",
                "2562 civilian-herders reported",
                "2622 civilian-traders arrived",
                "2622 civilian-traders reported",
                "2682 civilian-fishing-party arrived",
                "2682 civilian-fishing-party reported",
                "2682 civilian-fishing-party public GroupReports",
                "2682 mission recorded");
            Assert.That(mission.PublicKnown, Is.True, string.Join(", ", groups.Select(w =>
                $"{w.id} at {world.Witness(w.id).transform.position}: {mission.Fact(w.id).reportedAt}")));
            Assert.That(mission.Data.stage, Is.EqualTo(MissionStage.Recorded));
            var outcome = world.Host.State.Outcome;
            Assert.That(outcome, Is.Not.Null);
            Assert.That(outcome.CivilianGroupsSeen, Is.EqualTo(4));
            Assert.That(outcome.CivilianGroupsReported, Is.EqualTo(4));
            Assert.That(outcome.PublicCause, Is.EqualTo(nameof(MissionCause.GroupReports)));
            Assert.That(mission.Fact(mission.Data.publicSource).reportedAt, Is.EqualTo(mission.Data.publicAt));
            Assert.That(outcome.SearchCause, Is.EqualTo(nameof(MissionCause.None)));
            Assert.That(outcome.SoldiersKilled, Is.EqualTo(1));
            Assert.That(outcome.Witnesses.Single(w => w.Id == "guard-companion").Role, Is.EqualTo(nameof(WitnessRole.Guard)));
            Assert.That(outcome.Witnesses.Where(w => w.Role == nameof(WitnessRole.CivilianGroup))
                .All(w => w.ReportedAt >= w.ArrivedAt && w.ArrivedAt >= w.SeenAt && w.SeenAt >= 0), Is.True);
            Assert.That(outcome.DurationSeconds, Is.GreaterThan(simultaneousVisit));
            Assert.That(world.Host.State.Objectives.Single().Complete, Is.True);
            Assert.That(world.Host.State.Feedback, Does.Contain("outcome recorded"));
            Assert.DoesNotThrow(() => new MissionSession(mission.Tuning, default, default, mission.Capture()));
        }

        [Test]
        public void GuardIdentifiesTitanAndEscapes_StartingSearchDuringCampaign()
        {
            var mission = world.Mission;
            var route = mission.Tuning.witnesses.Single(w => w.id == "guard-route");
            world.Advance(route.departure + route.transit + .4);
            var witness = world.Witness(route.id);
            Vector3 forward = Vector3.ProjectOnPlane(witness.transform.forward, Vector3.up).normalized;
            world.PlaceTitan(route.post + forward * 14);
            world.Advance(1.5);
            Assert.That(mission.Fact(route.id).seenAt, Is.GreaterThanOrEqualTo(0));
            Assert.That(mission.SearchActive, Is.False, "Identification alone does not trigger the search.");
            // Leave the reporting route clear so the guard can reach the escape threshold.
            world.PlaceTitan(mission.Tuning.sandboxNest);
            world.Advance(route.reactionDelay + route.transit + 3);

            world.RecordWitnesses();
            world.AssertTrace(nameof(GuardIdentifiesTitanAndEscapes_StartingSearchDuringCampaign),
                "1917 guard-route seen",
                "1917 guard-companion seen",
                "2572 guard-companion escaped",
                "2572 guard-companion search GuardEscape",
                "2600 guard-route escaped",
                "2884 guard-companion arrived",
                "2884 guard-companion reported",
                "2949 guard-route arrived",
                "2949 guard-route reported");
            Assert.That(mission.Fact(route.id).escapedAt, Is.GreaterThanOrEqualTo(0));
            Assert.That(mission.SearchActive, Is.True);
            Assert.That(mission.Data.searchCause, Is.EqualTo(MissionCause.GuardEscape));
            Assert.That(mission.Data.searchSource, Is.EqualTo("guard-companion"));
            Assert.That(mission.Data.searchAt, Is.EqualTo(mission.Fact(mission.Data.searchSource).escapedAt));
            Assert.That(mission.Data.searchAt, Is.LessThan(mission.Fact(route.id).escapedAt));
            Assert.That(mission.Data.stage, Is.EqualTo(MissionStage.Campaign));
            Assert.That(world.Host.State.Outcome, Is.Null);
        }

        [Test]
        public void RestRecoversFatigueAndDeathRevivesAtTheRestPoint()
        {
            var host = world.Host;
            var mission = world.Mission;
            world.Advance(.2);
            var camp = host.Actor.transform.position;
            float tired = host.Vitals.Rest;
            Assert.That(host.TryRest(), Is.EqualTo(PlayerCommandResult.Ok));
            world.Record("tuxedo", "rest started");
            world.Advance(mission.Tuning.restDuration + .1);
            Assert.That(host.Vitals.Rest, Is.GreaterThan(tired));
            Assert.That(mission.Data.restUntil, Is.LessThan(mission.Data.clock));
            world.Record("tuxedo", "rested");

            world.PlacePlayer(world.Host.FieldStart + Vector3.right * 5);
            world.PlaceEgg(host.Actor.transform.position);
            host.Interact();
            Assert.That(world.Egg.eggOwner, Is.EqualTo(SandboxEggOwner.Player));
            var fellAt = host.Actor.transform.position;
            var before = mission.Data.clock;
            host.Vitals.ChangeHealth(-host.Vitals.Health, host.State.MaxHealth);
            world.Record("tuxedo", "fatal damage");
            world.Advance(600 + 4 * SimulationClock.StepSeconds);
            world.Record("tuxedo", "revived");
            world.AssertTrace(nameof(RestRecoversFatigueAndDeathRevivesAtTheRestPoint),
                "12 tuxedo rest started",
                "498 tuxedo rested",
                "498 tuxedo fatal damage",
                "36502 tuxedo revived");

            Assert.That(mission.Data.deaths, Is.EqualTo(1));
            Assert.That(host.Recovering, Is.False);
            Assert.That(host.Vitals.Health, Is.EqualTo(host.State.MaxHealth * .35f).Within(.01));
            Assert.That(host.Vitals.Rest, Is.EqualTo(10).Within(.1));
            Assert.That(Vector3.Distance(host.Actor.transform.position, camp), Is.LessThan(.2));
            Assert.That(world.Egg.eggOwner, Is.EqualTo(SandboxEggOwner.Ground));
            Assert.That(Vector3.Distance(world.Egg.eggPosition, world.Ground(fellAt)), Is.LessThan(.5));
            Assert.That(mission.Data.clock - before, Is.EqualTo(600).Within(.1));
        }

        [Test]
        public void WildlifeLootTransfersOnceAndBackpackCanBeRecoveredFromTheHorse()
        {
            var host = world.Host;
            var animal = host.Wildlife.First(candidate => candidate.CanReceiveHits);
            world.PlacePlayer(animal.Record.position);
            Assert.That(animal.ReceiveHit(new HitRequest(1, 1, "scenario.contact", 100,
                animal.Record.position, Vector3.forward)).RemainingHealth, Is.Zero);
            var loot = animal.Record.remaining.Select(row => (row.id, row.quantity, before: host.SupplyCount(row.id))).ToArray();
            Assert.That(loot, Is.Not.Empty);
            world.Record(animal.Identity, "died");
            host.Interact();
            world.Record(animal.Identity, "looted");
            Assert.That(animal.Record.remaining, Is.Empty);
            host.Interact();
            foreach (var row in loot) Assert.That(host.SupplyCount(row.id), Is.EqualTo(row.before + row.quantity), row.id);

            world.PlacePlayer(host.Horse.position);
            Assert.That(host.NearHorse, Is.True);
            world.ToggleBackpack();
            Assert.That(host.SetPanel(PlayerPanel.Inventory), Is.EqualTo(PlayerCommandResult.Ok));
            Assert.That(host.State.BackpackWorn, Is.False);
            Assert.That(host.State.Containers.Single(c => c.Id == "player.backpack").Personal, Is.False);
            world.Record("player.backpack", "on horse");
            Assert.That(host.SetPanel(PlayerPanel.None), Is.EqualTo(PlayerCommandResult.Ok));
            world.ToggleBackpack();
            Assert.That(host.SetPanel(PlayerPanel.Inventory), Is.EqualTo(PlayerCommandResult.Ok));
            Assert.That(host.State.BackpackWorn, Is.True);
            foreach (var row in loot) Assert.That(host.SupplyCount(row.id), Is.EqualTo(row.before + row.quantity), row.id);
            world.Record("player.backpack", "worn");
            world.AssertTrace(nameof(WildlifeLootTransfersOnceAndBackpackCanBeRecoveredFromTheHorse),
                "0 forager-snow-01 died",
                "0 forager-snow-01 looted",
                "0 player.backpack on horse",
                "0 player.backpack worn");
        }
    }
}
