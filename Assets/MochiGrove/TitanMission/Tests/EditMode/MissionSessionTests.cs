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
            tuning.eggSlots = new[] { new Vector3(0, 0, 30) };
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
            mission.Learn(MissionLesson.All);
            Assert.That(mission.MeetTabby(), Is.True);
            mission.ObserveByScout(new Vector3(0, 0, 6));
            mission.ReadMap();
            Assert.That(mission.AcceptPreparation(), Is.True);
            Assert.That(mission.StartCampaign(), Is.True);
            return mission;
        }

        private static void Deliver(MissionSession mission, string id)
        {
            Assert.That(mission.Witness(id), Is.True);
            Assert.That(mission.Arrived(id), Is.True);
            Assert.That(mission.Report(id), Is.True);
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
                Assert.That(mission.DecideGuard(id, false), Is.True);
                Assert.That(mission.KillGuard(id), Is.True);
                Assert.That(mission.SearchActive, Is.EqualTo(id == "guard3"));
            }
            Assert.That(mission.Capture().searchCause, Is.EqualTo(MissionCause.GuardLosses));
            var senior = Campaign();
            senior.Witness("senior");
            senior.DecideGuard("senior", false);
            senior.KillGuard("senior");
            Assert.That(senior.Capture().searchCause, Is.EqualTo(MissionCause.SeniorLoss));
        }

        [Test]
        public void WallNeedsSightAndCannotConsumeAnUnresolvedGuardChoice()
        {
            var mission = Campaign();
            Assert.That(mission.Witness("wall"), Is.False);
            mission.SetTitan(new Vector3(0, 0, 130), true);
            Assert.That(mission.PublicKnown, Is.False);
            mission.Witness("wall");
            mission.Witness("guard1");
            Assert.That(mission.BeginIntercept(true), Is.False);
            mission.DecideGuard("guard1", false);
            mission.KillGuard("guard1");
            Assert.That(mission.BeginIntercept(true), Is.True);
            Assert.That(mission.Capture().publicCause, Is.EqualTo(MissionCause.WallSight));
        }

        [Test]
        public void SpareBranchResurrectsAndCanFightWithKingdomBeforePublicity()
        {
            var mission = Campaign();
            mission.Witness("guard1");
            Assert.That(mission.DecideGuard("guard1", true), Is.True);
            mission.PlayerDefeated();
            Assert.That(mission.Capture().duelLosses, Is.EqualTo(1));
            Assert.That(mission.Respawn(), Is.True);
            mission.DamageTabby(tuning.duelHp);
            Assert.That(mission.JoinKingdom(), Is.True);
            Assert.That(mission.PublicKnown, Is.False);
            Assert.That(mission.BeginIntercept(true), Is.True);
            Assert.That(mission.Capture().hasSummoning, Is.False);
            mission.DamageTitan(tuning.titanHp);
            var recorded = mission.Capture();
            Assert.That(recorded.hasSummoning, Is.True);
            Assert.That(recorded.stage, Is.EqualTo(MissionStage.Recorded));
            mission.DamageTitan(100);
            Assert.That(mission.Capture().duelLosses, Is.EqualTo(1));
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
        public void ReturnToKingdomRequiresAResolvedWinningDuelOnResume()
        {
            var mission = Campaign();
            Assert.That(mission.JoinKingdom(), Is.False);
            var bypass = mission.Capture();
            bypass.stage = MissionStage.ReturnToKingdom;
            Assert.Throws<InvalidDataException>(() => new MissionSession(tuning, default, default, bypass));
            bypass.wonDuel = true;
            Assert.Throws<InvalidDataException>(() => new MissionSession(tuning, default, default, bypass));

            mission.Witness("guard1");
            mission.DecideGuard("guard1", true);
            mission.DamageTabby(tuning.duelHp);
            var winner = new MissionSession(tuning, default, default, mission.Capture());
            Assert.That(winner.JoinKingdom(), Is.True);
            Assert.That(winner.JoinKingdom(), Is.False);
        }

        [Test]
        public void CluesAndCoverDoNotCreateWitnessesAndRestUsesSameClock()
        {
            var mission = Campaign();
            mission.FireAt(Vector3.zero, true);
            Assert.That(mission.Capture().clues.Any(clue => clue.kind == MissionClue.Scent));
            Assert.That(mission.Cover(Vector3.zero));
            Assert.That(mission.Capture().clues.Single(clue => clue.kind == MissionClue.Light).covered);
            Assert.That(mission.Capture().clues.Single(clue => clue.kind == MissionClue.Scent).covered, Is.False);
            Assert.That(mission.SeenGroups, Is.Zero);
            Assert.That(mission.RestAt(Vector3.zero), Is.False);
            Assert.That(mission.RestAt(new Vector3(0, 0, 25)), Is.True);
            double initial = mission.Capture().clock;
            mission.Advance(tuning.restDuration);
            Assert.That(mission.Capture().clock, Is.EqualTo(initial + tuning.restDuration));
        }
    }
}
