using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Timing;
using NUnit.Framework;

namespace MochiGrove.Agents.Tests.EditMode
{
    public sealed class AgentSchedulerTests
    {
        private static readonly AgentScheduleProfile Profile = new()
        {
            near = new AgentCadence(5, 7),
            far = new AgentCadence(20, 30),
            unloaded = new AgentCadence(0, 120)
        };

        [Test]
        public void SchedulerUsesIndependentPeriodsAndPollsOncePerDeadline()
        {
            var clock = new SimulationClock();
            var agent = new AgentRecord(new AgentId("guard"), "scout");
            AgentScheduler.Wake(clock, agent, AgentUpdate.Scan | AgentUpdate.Evaluate);
            Assert.That(AgentScheduler.Poll(clock, agent, Profile, AgentDetail.Near), Is.EqualTo(AgentUpdate.Scan | AgentUpdate.Evaluate));
            Assert.That(AgentScheduler.Poll(clock, agent, Profile, AgentDetail.Near), Is.EqualTo(AgentUpdate.None));
            Advance(clock, 5);
            Assert.That(AgentScheduler.Poll(clock, agent, Profile, AgentDetail.Near), Is.EqualTo(AgentUpdate.Scan));
            Advance(clock, 2);
            Assert.That(AgentScheduler.Poll(clock, agent, Profile, AgentDetail.Near), Is.EqualTo(AgentUpdate.Evaluate));
            Advance(clock, 16);
            Assert.That(AgentScheduler.Poll(clock, agent, Profile, AgentDetail.Near), Is.EqualTo(AgentUpdate.Scan | AgentUpdate.Evaluate));
            Assert.That(agent.nextScanTick, Is.EqualTo(25));
            Assert.That(agent.nextEvaluateTick, Is.EqualTo(28));
        }

        [Test]
        public void SchedulerRetainsEarlierDeadlineOnDemotionAndCapsItOnPromotion()
        {
            var clock = new SimulationClock();
            var agent = new AgentRecord(new AgentId("guard"), "scout");
            AgentScheduler.Wake(clock, agent, AgentUpdate.Scan | AgentUpdate.Evaluate);
            AgentScheduler.Poll(clock, agent, Profile, AgentDetail.Near);
            Advance(clock, 1);
            Assert.That(AgentScheduler.Poll(clock, agent, Profile, AgentDetail.Far), Is.EqualTo(AgentUpdate.None));
            Assert.That(agent.nextScanTick, Is.EqualTo(5));
            Assert.That(agent.nextEvaluateTick, Is.EqualTo(7));
            AgentScheduler.Wake(clock, agent, AgentUpdate.Scan | AgentUpdate.Evaluate);
            Assert.That(AgentScheduler.Poll(clock, agent, Profile, AgentDetail.Unloaded), Is.EqualTo(AgentUpdate.Evaluate));
            Assert.That(agent.nextScanTick, Is.EqualTo(-1));
            Assert.That(agent.nextEvaluateTick, Is.EqualTo(121));

            Advance(clock, 1);
            AgentScheduler.Poll(clock, agent, Profile, AgentDetail.Near);
            Assert.That(agent.nextScanTick, Is.InRange(3, 7));
            Assert.That(agent.nextEvaluateTick, Is.EqualTo(9));
            AgentScheduler.Wake(clock, agent, AgentUpdate.Evaluate);
            Assert.That(AgentScheduler.Poll(clock, agent, Profile, AgentDetail.Near), Is.EqualTo(AgentUpdate.Evaluate));
        }

        [Test]
        public void InitialDeadlinesAreStaggeredByStableId()
        {
            var clock = new SimulationClock();
            var a = new AgentRecord(new AgentId("guard-a"), "scout");
            var b = new AgentRecord(new AgentId("guard-b"), "scout");
            var restored = new AgentRecord(a.Id, a.ArchetypeId);
            var first = AgentScheduler.Poll(clock, a, Profile, AgentDetail.Near);
            Assert.That(AgentScheduler.Poll(clock, restored, Profile, AgentDetail.Near), Is.EqualTo(first));
            Assert.That(restored.nextScanTick, Is.EqualTo(a.nextScanTick));
            Assert.That(restored.nextEvaluateTick, Is.EqualTo(a.nextEvaluateTick));
            AgentScheduler.Poll(clock, b, Profile, AgentDetail.Near);
            Assert.That(a.nextScanTick != b.nextScanTick || a.nextEvaluateTick != b.nextEvaluateTick, Is.True);
        }

        private static void Advance(SimulationClock clock, int ticks)
        {
            clock.Accumulate(ticks * SimulationClock.StepSeconds);
            while (clock.TryStep()) { }
        }
    }
}
