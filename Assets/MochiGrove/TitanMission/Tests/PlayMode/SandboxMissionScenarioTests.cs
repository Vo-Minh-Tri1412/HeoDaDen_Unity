using System.Collections;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.TitanMission.Integration;
using MochiGrove.TitanMission.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MochiGrove.TitanMission.Tests.PlayMode
{
    public sealed class SandboxMissionScenarioTests
    {
        private SandboxScenarioWorld world;

        [UnitySetUp]
        public IEnumerator LoadSandbox()
        {
            world = new SandboxScenarioWorld();
            yield return world.Load();
        }

        [UnityTearDown]
        public IEnumerator UnloadSandbox() => world.Unload();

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

            world.PlacePlayer(nest);
            world.Host.Interact();
            Assert.That(world.Egg.eggOwner, Is.EqualTo(SandboxEggOwner.Nest), "Awake Titan guards the egg.");
            world.PlacePlayer(world.Host.FieldStart);
            world.Advance(mission.Tuning.sandboxNestGuardSeconds + .2);
            Assert.That(mission.TitanRestingAtNest, Is.True);

            world.PlacePlayer(nest);
            world.Host.Interact();
            Assert.That(world.Egg.eggOwner, Is.EqualTo(SandboxEggOwner.Player));
            world.Advance(.1);
            var titan = world.Host.TitanTransform.GetComponent<TitanLure>();
            Assert.That(titan.Activity, Is.EqualTo("Searching for egg"));
            Assert.That(world.Egg.titanLastScent, Is.EqualTo(nest));
            Assert.That(world.Egg.titanHasDestination, Is.True);
            Assert.That(mission.Completed(mission.CurrentFlowStage.Objectives.Single(o => o.Id == "take-egg")), Is.True);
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
            Assert.That(mission.PublicKnown, Is.True, string.Join(", ", groups.Select(w =>
                $"{w.id} at {world.Witness(w.id).transform.position}: {mission.Fact(w.id).reportedAt}")));
            Assert.That(mission.Data.stage, Is.EqualTo(MissionStage.Recorded));
            var outcome = world.Host.State.Outcome;
            Assert.That(outcome, Is.Not.Null);
            Assert.That(outcome.CivilianGroupsSeen, Is.EqualTo(4));
            Assert.That(outcome.CivilianGroupsReported, Is.EqualTo(4));
            Assert.That(outcome.PublicCause, Is.EqualTo(nameof(MissionCause.GroupReports)));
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

            Assert.That(mission.Fact(route.id).escapedAt, Is.GreaterThanOrEqualTo(0));
            Assert.That(mission.SearchActive, Is.True);
            Assert.That(mission.Data.searchCause, Is.EqualTo(MissionCause.GuardEscape));
            Assert.That(mission.Data.stage, Is.EqualTo(MissionStage.Campaign));
            Assert.That(world.Host.State.Outcome, Is.Null);
        }
    }
}
