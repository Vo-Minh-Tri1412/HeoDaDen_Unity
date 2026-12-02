using MochiGrove.Agents.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode
{
    public sealed class WildlifeBehaviourTests
    {
        [Test]
        public void ForagerWaitsForSafeTerrainAndRollsViableEggOnce()
        {
            using var scenario = new WildlifeScenario("forager");
            var egg = scenario.Opportunity("site.egg", StimulusChannel.Scent, "egg.scent");
            scenario.World.SafeEggLanding = false;
            scenario.Step(0, egg);
            Assert.That(scenario.Actor.action.Phase, Is.EqualTo(AgentActionPhase.Idle));
            Assert.That(scenario.World.EggLocation.Position, Is.EqualTo(Vector3.left));

            scenario.World.SafeEggLanding = true;
            scenario.Step(1, egg);
            scenario.Step(1, egg);
            Assert.That(scenario.Actor.action.Phase, Is.EqualTo(AgentActionPhase.Entry));
            scenario.Step(2, egg);
            scenario.Step(3, egg);
            scenario.Step(3, egg);
            scenario.Step(2, egg);
            scenario.Step(4, egg);

            Assert.That(scenario.World.CommitAttempts, Is.EqualTo(1));
            Assert.That(scenario.World.Commits[0].WorldEffectId, Is.EqualTo("egg.roll"));
            Assert.That(scenario.World.EggLocation.Position, Is.EqualTo(WildlifeTestWorld.CommittedLocation.Position));
            Assert.That(scenario.World.EggViable, Is.True);
        }

        [TestCase("forager", "site.egg", StimulusChannel.Scent, "egg.scent", "move.flee")]
        [TestCase("herd", "site.routine", StimulusChannel.Sight, "route", "herd.flee")]
        [TestCase("predator", "site.body", StimulusChannel.Scent, "blood.scent", "move.flee")]
        [TestCase("birds", "site.body", StimulusChannel.Sight, "body.visible", "move.flee")]
        public void PerceivedTitanDangerInterruptsHungryWildlifeBeforeItsEffect(string template, string handle,
            StimulusChannel channel, string tag, string expectedFlight)
        {
            using var scenario = new WildlifeScenario(template);
            var ordinary = scenario.Opportunity(handle, channel, tag);
            var danger = scenario.Opportunity("site.escape", StimulusChannel.Sight, WildlifeScenario.Danger, "intruder");
            scenario.Step(0, ordinary);
            scenario.Step(1, ordinary);
            Assert.That(scenario.Actor.action.Phase, Is.EqualTo(AgentActionPhase.Execute));

            scenario.Step(2, ordinary, danger);
            Assert.That(scenario.Actor.action.IntentId, Is.EqualTo("avoid"));
            Assert.That(scenario.Actor.action.Execution, Is.EqualTo(2));
            Assert.That(scenario.World.Commits, Is.Empty);
            scenario.Step(3, danger, ordinary);
            scenario.Step(4, ordinary, danger);
            Assert.That(scenario.World.Commits, Has.Count.EqualTo(1));
            Assert.That(scenario.World.Commits[0].WorldEffectId, Is.EqualTo(expectedFlight));
            Assert.That(scenario.World.Portions, Is.EqualTo(1));
        }

        [TestCase("site.without.exit")]
        [TestCase(null)]
        public void UnreachableFlightSuppressesFeedingAndTerritorialAttack(string escapeHandle)
        {
            using var scenario = new WildlifeScenario("predator");
            var blood = scenario.Opportunity("site.body", StimulusChannel.Scent, "blood.scent");
            var spoor = scenario.Opportunity(escapeHandle, StimulusChannel.Hearing, WildlifeScenario.Danger);
            var intruder = scenario.Opportunity("site.escape", StimulusChannel.Sight, "intruder");
            scenario.Step(0, blood);
            scenario.Step(1, blood);
            scenario.Step(2, blood, spoor, intruder);
            scenario.Step(3, blood, spoor, intruder);
            Assert.That(scenario.Actor.action.Phase, Is.EqualTo(AgentActionPhase.Interrupt));
            Assert.That(scenario.World.CommitAttempts, Is.Zero);
        }

        [Test]
        public void HerdLeavesSeparateLocalCluesAndItsWorldEffectObscuresExistingTracks()
        {
            using var scenario = new WildlifeScenario("herd");
            var track = new AgentTrace("track", "clue.tracks", WildlifeTestWorld.CommittedLocation,
                new AgentId("hidden.actor"), 0, 0, 20, StimulusChannel.Sight, 1, 20, 0);
            scenario.Traces.Publish(track);
            Assert.That(scenario.ReadTraces(StimulusChannel.Sight, 0), Has.Count.EqualTo(1));

            var danger = scenario.Opportunity("site.escape", StimulusChannel.Hearing, WildlifeScenario.Danger);
            for (int tick = 0; tick <= 5; tick++) scenario.Step(tick, danger);

            var clues = scenario.ReadTraces(StimulusChannel.Hearing, 5);
            Assert.That(clues, Has.Count.EqualTo(2));
            Assert.That(clues[0].TraceId, Is.Not.EqualTo(clues[1].TraceId));
            foreach (var clue in clues)
            {
                Assert.That(clue.KindId, Is.EqualTo(WildlifeScenario.Stampede));
                Assert.That(clue.Location.Position, Is.EqualTo(WildlifeTestWorld.CommittedLocation.Position));
                Assert.That(clue.Source.IsValid, Is.False);
            }
            Assert.That(scenario.ReadTraces(StimulusChannel.Sight, 5), Has.Count.EqualTo(2));
            Assert.That(scenario.ReadTraces(StimulusChannel.Scent, 5), Is.Empty);
        }

        [TestCase(3, 1)]
        [TestCase(2, 0)]
        public void PredatorFeedsOnlyWhileBloodEvidenceIsFresh(long expiresTick, int expectedCommits)
        {
            using var scenario = new WildlifeScenario("predator");
            var blood = scenario.Opportunity("site.body", StimulusChannel.Scent, expiresTick, "blood.scent");
            scenario.Step(0, blood);
            scenario.Step(1, blood);
            scenario.Step(2, blood);
            Assert.That(scenario.World.Commits, Has.Count.EqualTo(expectedCommits));
            Assert.That(scenario.World.Portions, Is.EqualTo(1 - expectedCommits));
        }

        [TestCase(.1f, "routine.move")]
        [TestCase(.9f, "body.feed")]
        public void AuthoredHungerCurveCompetesWithTravel(float hunger, string effect)
        {
            using var scenario = new WildlifeScenario("predator");
            scenario.Actor.needs.hunger = hunger;
            var blood = scenario.Opportunity("site.body", StimulusChannel.Scent, "blood.scent");
            var route = scenario.Opportunity("site.routine", StimulusChannel.Sight, "route");
            scenario.Step(0, blood, route);
            scenario.Step(1, route, blood);
            scenario.Step(2, blood, route);
            Assert.That(scenario.World.Commits, Has.Count.EqualTo(1));
            Assert.That(scenario.World.Commits[0].WorldEffectId, Is.EqualTo(effect));
        }

        [Test]
        public void PredatorLosesFeedingEligibilityWhenBodyIsCarriedAway()
        {
            using var scenario = new WildlifeScenario("predator");
            var blood = scenario.Opportunity("site.body", StimulusChannel.Scent, "blood.scent");
            scenario.Step(0, blood);
            scenario.Step(1, blood);
            scenario.World.CarryBody();
            scenario.Step(2, blood);
            Assert.That(scenario.Actor.action.Phase, Is.EqualTo(AgentActionPhase.Interrupt));
            Assert.That(scenario.World.CommitAttempts, Is.Zero);
            Assert.That(scenario.World.Portions, Is.EqualTo(1));
        }

        [Test]
        public void CirclingRefreshesOneVisibleClueUntilItExpires()
        {
            using var scenario = new WildlifeScenario("birds");
            var body = scenario.Opportunity("site.body", StimulusChannel.Sight, "body.visible");
            for (int tick = 0; tick <= 5; tick++) scenario.Step(tick, body);
            scenario.Step(6);

            var first = scenario.Traces.Publications[0];
            var latest = scenario.ReadTraces(StimulusChannel.Sight, 10);
            Assert.That(scenario.Traces.Publications, Has.Count.EqualTo(2));
            Assert.That(latest, Has.Count.EqualTo(1));
            Assert.That(latest[0].TraceId, Is.EqualTo(first.TraceId));
            Assert.That(latest[0].CreatedTick, Is.EqualTo(2));
            Assert.That(latest[0].RefreshedTick, Is.EqualTo(5));
            Assert.That(latest[0].Location.Position, Is.EqualTo(scenario.World.Body.Location.Position));
            Assert.That(latest[0].Source.IsValid, Is.False);
            Assert.That(scenario.ReadTraces(StimulusChannel.Hearing, 10), Is.Empty);
            Assert.That(scenario.ReadTraces(StimulusChannel.Sight, 11), Is.Empty);

            scenario.Step(11, body);
            scenario.Step(12, body);
            scenario.Step(13, body);
            Assert.That(scenario.Traces.Publications[2].TraceId, Is.Not.EqualTo(first.TraceId));
            Assert.That(scenario.Traces.Publications[2].CreatedTick, Is.EqualTo(13));
        }

        [Test]
        public void WorldRejectsCommitWithoutPublishingClueOrRetryingExecution()
        {
            using var scenario = new WildlifeScenario("birds");
            var body = scenario.Opportunity("site.body", StimulusChannel.Sight, "body.visible");
            scenario.Step(0, body);
            scenario.Step(1, body);
            scenario.World.RejectCommit = true;
            scenario.Step(2, body);
            scenario.Step(2, body);
            Assert.That(scenario.Actor.action.Phase, Is.EqualTo(AgentActionPhase.Interrupt));
            Assert.That(scenario.World.CommitAttempts, Is.EqualTo(1));
            Assert.That(scenario.Traces.Publications, Is.Empty);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ChangedRoutineDiscardsPreviousExecution(bool interrupted)
        {
            using var scenario = new WildlifeScenario("predator");
            var blood = scenario.Opportunity("site.body", StimulusChannel.Scent, "blood.scent");
            scenario.Routine = new RoutineActivity("day", "first", "activity", 0, 0, false);
            scenario.Step(0, blood);
            scenario.Step(1, blood);
            scenario.Routine = interrupted
                ? new RoutineActivity("day", "first", "activity", 0, 0, true)
                : new RoutineActivity("day", "next", "activity", 0, 2, false);
            scenario.Step(2, blood);
            Assert.That(scenario.World.Commits, Is.Empty);
            if (interrupted)
                Assert.That(scenario.Actor.action.Phase, Is.EqualTo(AgentActionPhase.Interrupt));
            else
            {
                Assert.That(scenario.Actor.action.Phase, Is.EqualTo(AgentActionPhase.Entry));
                Assert.That(scenario.Actor.action.Execution, Is.EqualTo(2));
            }
        }

        [TestCase("bound")]
        [TestCase("unconscious")]
        [TestCase("carried")]
        [TestCase("dead")]
        public void ChangedPhysicalConditionStopsAnAlreadySelectedFlight(string condition)
        {
            using var scenario = new WildlifeScenario("herd");
            var danger = scenario.Opportunity("site.escape", StimulusChannel.Hearing, WildlifeScenario.Danger);
            scenario.Step(0, danger);
            scenario.Step(1, danger);
            scenario.Condition = new PhysicalActorCondition(condition == "dead", condition == "unconscious" ? 10 : null,
                condition == "bound", false, false, condition == "carried" ? new AgentId("carrier") : default,
                condition == "carried" ? "socket" : null);
            scenario.Step(2, danger);
            Assert.That(scenario.Actor.action.Phase, Is.EqualTo(AgentActionPhase.Interrupt));
            Assert.That(scenario.World.CommitAttempts, Is.Zero);
            Assert.That(scenario.Traces.Publications, Is.Empty);
        }
    }
}
