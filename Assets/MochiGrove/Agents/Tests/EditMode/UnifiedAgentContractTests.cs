using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using NUnit.Framework;

namespace MochiGrove.Agents.Tests.EditMode
{
    public sealed class UnifiedAgentContractTests
    {
        [Test]
        public void TypedPhysicalRequestPreservesIncarnationsAndLegacyProjections()
        {
            var driver = new SubjectRef(SubjectKind.Agent, "driver", 2);
            var body = new SubjectRef(SubjectKind.Body, "body", 3);
            var execution = new ActionExecutionId(driver, 17);
            var request = new PhysicalActionRequest(execution, new PhysicalActionTarget(body), "drag", 9);

            Assert.That(request.ExecutionId, Is.EqualTo(execution));
            Assert.That(request.Actor, Is.EqualTo(new AgentId("driver")));
            Assert.That(request.Execution, Is.EqualTo(17));
            Assert.That(request.Target.Subject, Is.EqualTo(body));
            Assert.That(request.Target.BodyId, Is.EqualTo("body"));
            Assert.That(request.Target.Actor.IsValid, Is.False);
            Assert.Throws<ArgumentException>(() =>
                new PhysicalActionRequest(new ActionExecutionId(body, 1), request.Target, "drag", 9));
        }

        [Test]
        public void LegacyReleaseDoesNotClaimVoluntaryCause()
        {
            var legacy = new PhysicalActionOutcome(default, null, null);
            var release = new PhysicalActionOutcome(default, null, null, PhysicalReleaseCause.Voluntary);

            Assert.That(legacy.ReleaseCause, Is.EqualTo(PhysicalReleaseCause.None));
            Assert.That(release.ReleaseCause, Is.EqualTo(PhysicalReleaseCause.Voluntary));
        }

        [Test]
        public void CommittedContactDoesNotRetainCallerEquipmentBuffer()
        {
            var tags = new List<string> { "helmet" };
            var contact = new PhysicalContact("hand", "head", null, tags);
            tags[0] = "changed";
            tags.Add("extra");

            Assert.That(contact.ProtectiveEquipmentTags, Is.EqualTo(new[] { "helmet" }));
            Assert.Throws<NotSupportedException>(() => ((IList<string>)contact.ProtectiveEquipmentTags)[0] = "changed");
        }

        [Test]
        public void KnownNotVisibleSightIsDifferentFromAnUnknownSample()
        {
            var known = new SightReading(SightStatus.NotVisible, default, 0, 0, 0, null, null);

            Assert.That(default(SightReading).Status, Is.EqualTo(SightStatus.Unknown));
            Assert.That(known, Is.Not.EqualTo(default(SightReading)));
        }

        [Test]
        public void DefaultTraceDefinitionUsesLocalLaneAndVerbsDoNotRequireSurprise()
        {
            var trace = UnityEngine.ScriptableObject.CreateInstance<AgentTraceDefinition>();
            var verb = UnityEngine.ScriptableObject.CreateInstance<PhysicalVerbDefinition>();
            try
            {
                Assert.That(trace.QueryLane, Is.EqualTo(TraceQueryLane.Local));
                Assert.That(verb.RequiresFreshSurprise, Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(trace);
                UnityEngine.Object.DestroyImmediate(verb);
            }
        }
    }
}
