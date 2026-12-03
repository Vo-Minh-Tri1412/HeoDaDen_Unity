using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Footing;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.Footing
{
    public sealed class AgentFootingTests
    {
        [TestCase(1, 30, 100, 2, StepSupport.Ready, StepSupport.Ready)]
        [TestCase(.999f, 29.999f, 100.001f, 2.001f, StepSupport.Ready, StepSupport.Ready)]
        [TestCase(1.001f, 30, 100, 2, StepSupport.Ready, StepSupport.Blocked)]
        [TestCase(1, 30.001f, 100, 2, StepSupport.Ready, StepSupport.Blocked)]
        [TestCase(1, 30, 99.999f, 2, StepSupport.Ready, StepSupport.Blocked)]
        [TestCase(1, 30, 100, 1.999f, StepSupport.Ready, StepSupport.Blocked)]
        [TestCase(1, 30, 100, 2, StepSupport.Unknown, StepSupport.Unknown)]
        public void StepRequiresAllSweptSamplesToCarryTheLoad(float depth, float slope, float capacity, float clearance,
            StepSupport status, StepSupport expected)
        {
            var world = new FootingTestWorld
                { Depth = depth, Slope = slope, Capacity = capacity, Status = status, Clearance = clearance };
            var footing = new AgentFooting(world, 4);
            var from = new AgentWorldPoint("snow", Vector3.zero);
            var to = new AgentWorldPoint("snow", Vector3.forward);
            var actor = new SubjectRef(SubjectKind.Agent, "mount.test", 1);
            Assert.That(footing.Probe(actor, from, to, "walk.fixture", 200, 12, out var actual, out var revision),
                Is.EqualTo(expected));
            Assert.That(actual.Position, Is.EqualTo(expected == StepSupport.Ready ? to.Position : from.Position));
            Assert.That(revision, Is.EqualTo(3L));
        }
    }
}
