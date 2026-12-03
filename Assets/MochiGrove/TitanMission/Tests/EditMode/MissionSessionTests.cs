using System.IO;
using System.Linq;
using MochiGrove.TitanMission.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.TitanMission.Tests.EditMode
{
    public sealed class MissionSessionTests
    {
        private MissionTuning tuning;

        [SetUp]
        public void SetUp()
        {
            tuning = ScriptableObject.CreateInstance<MissionTuning>();
            tuning.witnesses = new[] { Route("a", WitnessRole.CivilianGroup, 25), Route("b", WitnessRole.CivilianGroup, 30),
                Route("c", WitnessRole.CivilianGroup, 42), Route("d", WitnessRole.CivilianGroup, 50),
                Route("small", WitnessRole.CivilianGroup, 24), Route("large", WitnessRole.CivilianGroup, 51),
                Route("trusted", WitnessRole.Trusted), Route("wall", WitnessRole.WallPublic),
                Route("guard1", WitnessRole.Guard), Route("guard2", WitnessRole.Guard), Route("guard3", WitnessRole.Guard),
                Route("senior", WitnessRole.SeniorGuard) };
        }

        [TearDown] public void TearDown() => Object.DestroyImmediate(tuning);

        private static WitnessSchedule Route(string id, WitnessRole role, int people = 1) =>
            new WitnessSchedule { id = id, label = id, role = role, people = people };

        private MissionSession Fresh() => new MissionSession(tuning, Vector3.zero, Vector3.zero);

        private MissionSession Campaign()
        {
            var mission = Fresh();
            mission.StartRouteSlice();
            return mission;
        }

        private static void Deliver(MissionSession mission, string id)
        {
            Assert.That(mission.Witness(id), Is.True);
            Assert.That(mission.Arrived(id), Is.True);
            Assert.That(mission.Report(id), Is.True);
        }

        [Test]
        public void TraceOwnerKeepsContinuationIdentityAndExpiryAfterReload()
        {
            var mission = Campaign();
            mission.Signal(MissionClue.Light, Vector3.zero, 10, 2);
            string id = mission.Capture().clues.Single().traceId;
            mission.Advance(.5);
            mission.Signal(MissionClue.Light, Vector3.one, 10, 2);
            var checkpoint = mission.Capture();
            checkpoint.clues.Clear();

            var restored = new MissionSession(tuning, default, default, checkpoint);
            var trace = restored.Capture().clues.Single();
            Assert.That(trace.traceId, Is.EqualTo(id));
            Assert.That(trace.position, Is.EqualTo(Vector3.zero));
            Assert.That(trace.expires, Is.EqualTo(2.5).Within(.0001));
            restored.Advance(2);
            Assert.That(restored.Capture().clues, Is.Empty);
        }

        [Test]
        public void SeenAndArrivedAndReportedAreDistinctWithUniqueIds()
        {
            var mission = Campaign();
            Assert.That(mission.Witness("a"), Is.True);
            Assert.That(mission.Witness("a"), Is.False);
            Assert.That(mission.Report("a"), Is.False);
            Assert.That(mission.SeenGroups, Is.EqualTo(1));
            Assert.That(mission.ReportedGroups, Is.Zero);
            Assert.That(mission.Arrived("a"), Is.True);
            Assert.That(mission.ReportedGroups, Is.Zero);
            Assert.That(mission.Report("a"), Is.True);
            Assert.That(mission.Report("a"), Is.False);
            Assert.That(mission.ReportedGroups, Is.EqualTo(1));
        }

        [TestCase(180, true)]
        [TestCase(180.001, false)]
        public void InRangeGroupsUseAnInclusiveWindowAndRejectSmallOrLargeGroups(double difference, bool expected)
        {
            var mission = Campaign();
            Deliver(mission, "a");
            mission.Advance(difference);
            foreach (string id in new[] { "b", "c", "small", "large", "d" }) Deliver(mission, id);
            Assert.That(mission.ReportedGroups, Is.EqualTo(6));
            Assert.That(mission.PublicKnown, Is.EqualTo(expected));
            Assert.That(mission.SearchActive, Is.False);
        }

        [Test]
        public void GuardEscapeAndTrustedReportCanCoexistAndPersist()
        {
            var mission = Campaign();
            mission.Witness("guard1");
            Assert.That(mission.SearchActive, Is.False);
            Assert.That(mission.Escape("guard1"), Is.True);
            Assert.That(mission.SearchActive, Is.True);
            Assert.That(mission.PublicKnown, Is.False);
            Deliver(mission, "trusted");
            var restored = new MissionSession(tuning, default, default, mission.Capture());
            Assert.That(restored.Capture().searchCause, Is.EqualTo(MissionCause.GuardEscape));
            Assert.That(restored.Capture().publicCause, Is.EqualTo(MissionCause.TrustedReport));
            Assert.That(restored.Report("trusted"), Is.False);
            Assert.That(restored.AnyGuardEscaped, Is.True);
        }

        [Test]
        public void OrdinaryDeathsRequireStrictlyMoreAndSeniorDeathHasImmediateCause()
        {
            var mission = Campaign();
            foreach (string id in new[] { "guard1", "guard2", "guard3" })
            {
                mission.Witness(id);
                Assert.That(mission.Kill(id, Vector3.zero), Is.True);
                Assert.That(mission.SearchActive, Is.EqualTo(id == "guard3"));
            }
            Assert.That(mission.Capture().searchCause, Is.EqualTo(MissionCause.GuardLosses));
            var senior = Campaign();
            senior.Witness("senior");
            Assert.That(senior.Kill("senior", Vector3.zero), Is.True);
            Assert.That(senior.Capture().searchCause, Is.EqualTo(MissionCause.SeniorLoss));
        }

        [Test]
        public void AnyCreatureCanDieAndFoundBodiesEscalateToSearch()
        {
            var mission = Campaign();
            Assert.That(mission.Kill("trusted", new Vector3(1, 0, 1)), Is.True, "civilians are not special-cased");
            Assert.That(mission.SearchActive, Is.False);
            Assert.That(mission.Kill("guard1", new Vector3(2, 0, 2)), Is.True, "no need to be spotted first");
            Assert.That(mission.SearchActive, Is.False);
            Assert.That(mission.DiscoverBody("trusted", "guard2"), Is.True);
            Assert.That(mission.DiscoverBody("trusted", "guard2"), Is.False);
            Assert.That(mission.SearchActive, Is.False);
            Assert.That(mission.DiscoverBody("guard1", "guard2"), Is.True);
            Assert.That(mission.Capture().searchCause, Is.EqualTo(MissionCause.BodiesFound));
            var restored = new MissionSession(tuning, default, default, mission.Capture());
            Assert.That(restored.Capture().searchCause, Is.EqualTo(MissionCause.BodiesFound));
        }

        [Test]
        public void FreshTracesAreNeverDroppedAndRepeatsRefresh()
        {
            var mission = Campaign();
            for (int i = 0; i < 70; i++) { mission.Advance(.1); mission.Signal(MissionClue.Light, new Vector3(i * 10, 0, 0), 5, 3 + i); }
            var clues = mission.Capture().clues;
            Assert.That(clues.Count, Is.EqualTo(64));
            Assert.That(clues.Exists(c => c.position.x == 690), Is.True, "newest sign kept");
            Assert.That(clues.Exists(c => c.position.x == 0), Is.False, "earliest-expiring sign made room");
            mission.Signal(MissionClue.Light, new Vector3(690.5f, 0, 0), 5, 100);
            Assert.That(mission.Capture().clues.Count, Is.EqualTo(64), "same sign at the same place refreshes");
        }

        [Test]
        public void WallNeedsSightToPublishWallCause()
        {
            var mission = Campaign();
            Assert.That(mission.Witness("wall"), Is.False);
            mission.SetTitan(new Vector3(0, 0, 130), true);
            Assert.That(mission.PublicKnown, Is.False);
            Assert.That(mission.Witness("wall"), Is.True);
            Assert.That(mission.PublicKnown, Is.True);
            Assert.That(mission.Capture().publicCause, Is.EqualTo(MissionCause.WallSight));
        }

        [Test]
        public void RestoreRejectsInconsistentOutcomeAndSnapshotAliasesAreIsolated()
        {
            var mission = Campaign();
            var shared = mission.Capture();
            var restored = new MissionSession(tuning, default, default, shared);
            shared.witnesses.Clear();
            restored.Capture().witnesses.Clear();
            Assert.That(restored.Capture().witnesses.Count, Is.EqualTo(tuning.witnesses.Length));
            var bogus = mission.Capture();
            bogus.publicCause = MissionCause.GuardEscape;
            Assert.Throws<InvalidDataException>(() => new MissionSession(tuning, default, default, bogus));
            bogus = mission.Capture();
            bogus.stage = MissionStage.Recorded;
            Assert.Throws<InvalidDataException>(() => new MissionSession(tuning, default, default, bogus));
            bogus = mission.Capture();
            bogus.witnesses[1].id = bogus.witnesses[0].id;
            Assert.Throws<InvalidDataException>(() => new MissionSession(tuning, default, default, bogus));
        }

        [Test]
        public void CluesExpireAndDoNotCreateWitnessesAndRestUsesSameClock()
        {
            var mission = Campaign();
            mission.Signal(MissionClue.Light, Vector3.zero, 15, 5);
            mission.Signal(MissionClue.Scent, Vector3.zero, 15, 20);
            Assert.That(mission.Capture().clues.Any(clue => clue.kind == MissionClue.Scent));
            Assert.That(mission.SeenGroups, Is.Zero);
            Assert.That(mission.RestAt(Vector3.zero), Is.False);
            Assert.That(mission.RestAt(new Vector3(0, 0, 25)), Is.True);
            double initial = mission.Capture().clock;
            mission.Advance(tuning.restDuration);
            Assert.That(mission.Capture().clock, Is.EqualTo(initial + tuning.restDuration));
            Assert.That(mission.Capture().clues.Any(clue => clue.kind == MissionClue.Light), Is.False);
            Assert.That(mission.Capture().clues.Any(clue => clue.kind == MissionClue.Scent), Is.True);
        }
    }
}
