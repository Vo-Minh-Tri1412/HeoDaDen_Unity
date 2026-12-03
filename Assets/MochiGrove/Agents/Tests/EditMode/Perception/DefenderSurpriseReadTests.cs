using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Tests.EditMode.Schedule;
using NUnit.Framework;
using static MochiGrove.Agents.Tests.EditMode.Perception.StealthPerceptionFixture;

namespace MochiGrove.Agents.Tests.EditMode.Perception
{
    public sealed class DefenderSurpriseReadTests
    {
        [Test]
        public void OnlyFreshNearSightInDefenderDirectionQualifiesIncludingVerifiedOutsideTheCone()
        {
            using var routines = new RoutineFixture();
            var search = new AgentSearchRoutine(routines.Service, routines.World, new SearchRoutineTestWorld(),
                new SearchRoutineProfile(10, 4, 1, 1, 2, 1, 10, 0.2f));
            var perception = new StealthPerceptionFixture();
            var appraisal = new AgentAppraisal(new AgentSignalSource(), new EncounterMemory(), new AppraisalEpisodePolicy(5));
            var read = new DefenderSurpriseRead(perception.Perception, appraisal, search,
                subject => new AgentId(subject.InstanceId), (_, _) => AgentAttitude.Normal, AgentAttitude.Suspicious);

            perception.World.Points[0] = Point(2, 179, 0);
            perception.Perception.Scan(Target, Guard, 0, 2);
            Assert.That(read.TryReadDefenderWindow(Guard, Target, 0, out _, out _), Is.False);
            perception.Perception.Scan(Guard, Target, 0, 2);
            Assert.That(read.TryReadDefenderWindow(Guard, Target, 0, out var behind, out var normal), Is.True);
            Assert.That(behind.Status, Is.EqualTo(SightStatus.NotVisible));
            Assert.That(normal, Is.EqualTo(AgentAttitude.Normal));
            Assert.That(read.TryReadDefenderWindow(Guard, Target, 2, out _, out _), Is.False);

            perception.World.Points[0] = Point(2, 0, 0, ready: false);
            perception.Perception.Scan(Guard, Target, 2, 4);
            Assert.That(read.TryReadDefenderWindow(Guard, Target, 2, out _, out _), Is.False);
            perception.Detail = AgentDetail.Far;
            perception.World.Points[0] = Point(2, 179, 0);
            perception.Perception.Scan(Guard, Target, 3, 6);
            Assert.That(read.TryReadDefenderWindow(Guard, Target, 3, out _, out _), Is.False);
            perception.Detail = AgentDetail.Near;
            Assert.That(read.TryReadDefenderWindow(Guard, Target, 3, out _, out _), Is.False);
            perception.Perception.Scan(Guard, Target, 3, 6);
            Assert.That(read.TryReadDefenderWindow(Guard, Target, 3, out _, out _), Is.True);
        }

        [Test]
        public void AHeardClueChangesDefenderAlertBeforeContactWhileSightIsStillMasked()
        {
            using var assets = new AppraisalTestAssets();
            using var routines = new RoutineFixture();
            var profile = assets.Profile("guard", new[] { AppraisalTestAssets.Rule(2, channels: StimulusChannel.Hearing) });
            var search = new AgentSearchRoutine(routines.Service, routines.World, new SearchRoutineTestWorld(),
                new SearchRoutineProfile(10, 4, 1, 1, 2, 1, 10, 0.2f));
            var fixture = new StealthPerceptionFixture();
            var appraisal = new AgentAppraisal(new AgentSignalSource(), new EncounterMemory(), new AppraisalEpisodePolicy(5));
            var read = new DefenderSurpriseRead(fixture.Perception, appraisal, search,
                subject => new AgentId(subject.InstanceId), (_, _) => AgentAttitude.Normal, AgentAttitude.Suspicious);
            var clues = new List<AgentEvidence>();
            fixture.Perception.Observed += clues.Add;
            fixture.World.Masked = true;
            fixture.Perception.Scan(Guard, Target, 0, 6);
            Assert.That(read.TryReadDefenderWindow(Guard, Target, 0, out _, out var before), Is.True);
            Assert.That(before, Is.EqualTo(AgentAttitude.Normal));
            fixture.Perception.SenseTrace(Guard, fixture.Trace("foot", StimulusChannel.Hearing, 1), 1);
            fixture.Perception.PublishObservations();
            Assert.That(appraisal.AcceptObservation(clues[0]), Is.True);
            appraisal.EvaluateClue(new AgentId(Guard.InstanceId), 1, clues[0], default, profile, null);

            Assert.That(read.TryReadDefenderWindow(Guard, Target, 1, out var sight, out var after), Is.True);
            Assert.That(sight.Status, Is.EqualTo(SightStatus.NotVisible));
            Assert.That(after, Is.EqualTo(AgentAttitude.Suspicious));
            Assert.That(appraisal.TryGetAttention(new AgentId(Guard.InstanceId), new AgentId(Target.InstanceId), 1,
                out _), Is.False);
        }
    }
}
