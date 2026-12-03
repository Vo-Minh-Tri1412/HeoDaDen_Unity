using System.Collections.Generic;
using System.Reflection;
using MochiGrove.Agents.Runtime;
using MochiGrove.Dialogue.Runtime;
using MochiGrove.Dialogue.Runtime.Definitions;
using MochiGrove.Dialogue.Runtime.Ports;
using NUnit.Framework;
using UnityEngine;
using static MochiGrove.Dialogue.Tests.EditMode.Runtime.DialogueFixture;

namespace MochiGrove.Dialogue.Tests.EditMode.Runtime
{
    public sealed class DialogueTraceTests
    {
        [TestCase(false, 1)]
        [TestCase(true, 0)]
        [Category("RequiresUnity")]
        public void SpeechPublishesOnceAndHonorsTheExistingPublisher(bool legacyTrace, int expected)
        {
            var trace = ScriptableObject.CreateInstance<AgentTraceDefinition>();
            try
            {
                Set(trace, "id", "speech.fixture");
                Set(trace, "channels", StimulusChannel.Hearing);
                Set(trace, "defaultIntensity", 1f);
                Set(trace, "rangeMeters", 3f);
                Set(trace, "lifetimeTicks", 60);
                var world = new DialogueTestWorld();
                var field = new AgentTraceField();
                var runtime = new DialogueRuntime(Attempt, Catalog(new[] { Bark() }, trace: trace), world, field);
                var onsets = new List<DialogueLineStarted>();
                runtime.LineStarted += onsets.Add;
                runtime.Raise(Occurrence(world, legacyTrace: legacyTrace));
                runtime.Step(0);
                var view = View(runtime);

                Assert.That(runtime.TryReadSubtitle(view.Execution, world.Traveler, out _), Is.True);
                Assert.That(runtime.TryReadSubtitle(view.Execution, world.Traveler, out _), Is.True);
                runtime.Interrupt(world.Guard, 1);
                runtime.Step(2);
                var published = new List<AgentTrace>();
                field.CollectActive("region", 2, published);

                Assert.That(onsets, Has.Count.EqualTo(1));
                Assert.That(published, Has.Count.EqualTo(expected));
                if (!legacyTrace)
                {
                    Assert.That(published[0].Source.Value, Is.EqualTo(world.Guard.InstanceId));
                    Assert.That(published[0].Location, Is.EqualTo(onsets[0].Position));
                    Assert.That(published[0].ExpiresTick, Is.EqualTo(60));
                }
            }
            finally
            {
                Object.DestroyImmediate(trace);
            }
        }

        private static void Set(AgentTraceDefinition trace, string field, object value) =>
            typeof(AgentTraceDefinition).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(trace, value);
    }
}
