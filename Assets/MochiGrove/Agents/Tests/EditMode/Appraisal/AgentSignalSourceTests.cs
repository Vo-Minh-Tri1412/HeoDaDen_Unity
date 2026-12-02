using System;
using MochiGrove.Agents.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode
{
    public sealed class AgentSignalSourceTests
    {
        [Test]
        public void PublishedFrameOwnsItsSignalsAndIsReadableOnlyAtItsTick()
        {
            using var assets = new AppraisalTestAssets();
            var source = new AgentSignalSource();
            var cast = assets.Signal("casting", StimulusChannel.Sight | StimulusChannel.Hearing);
            source.Register(cast);
            Assert.That(source.TryGetDefinition("casting", out var definition), Is.True);
            Assert.That(definition.Channels, Is.EqualTo(StimulusChannel.Sight | StimulusChannel.Hearing));

            var actor = new AgentId("actor");
            var position = new AgentWorldPoint("area", Vector3.zero);
            var qualifiers = new[] { "heat", "gesture" };
            var buffer = new[] { new AgentSignalValue("casting", 2, qualifiers) };
            Assert.That(source.TryPublish(new AgentSignalFrame(actor, position, 4, buffer)), Is.True);
            qualifiers[0] = "cold";
            buffer[0] = default;

            IAgentSignalSource sampler = source;
            Assert.That(sampler.TryRead(actor, 3, out _), Is.False);
            Assert.That(sampler.TryRead(actor, 4, out var saved), Is.True);
            Assert.That(saved.Signals[0].SignalId, Is.EqualTo("casting"));
            Assert.That(saved.Signals[0].Strength, Is.EqualTo(2));
            Assert.That(saved.Signals[0].QualifierIds, Is.EqualTo(new[] { "heat", "gesture" }));
            Assert.That(sampler.TryRead(actor, 5, out _), Is.False);
            Assert.That(source.TryPublish(new AgentSignalFrame(actor, position, 5, null)), Is.True);
            Assert.That(sampler.TryRead(actor, 5, out var quiet), Is.True);
            Assert.That(quiet.Signals, Is.Empty);
        }

        [Test]
        public void InvalidAndRetriedFramesDoNotReplaceTheAcceptedFrame()
        {
            using var assets = new AppraisalTestAssets();
            var source = new AgentSignalSource();
            source.Register(assets.Signal("blood", StimulusChannel.Sight | StimulusChannel.Scent));
            Assert.Throws<InvalidOperationException>(() => source.Register(assets.Signal("blood", StimulusChannel.Hearing)));

            var actor = new AgentId("actor");
            var position = new AgentWorldPoint("area", Vector3.zero);
            var values = new[] { new AgentSignalValue("blood", 1, null) };
            Assert.That(source.TryPublish(new AgentSignalFrame(actor, position, 4, values)), Is.True);
            Assert.That(source.TryPublish(new AgentSignalFrame(actor, position, 4, null)), Is.False);
            Assert.That(source.TryPublish(new AgentSignalFrame(actor, position, 3, null)), Is.False);
            var unknown = new[] { new AgentSignalValue("unknown", 1, null) };
            Assert.That(source.TryPublish(new AgentSignalFrame(actor, position, 5, unknown)), Is.False);
            var invalid = new[] { new AgentSignalValue("blood", float.PositiveInfinity, null) };
            Assert.That(source.TryPublish(new AgentSignalFrame(actor, position, 5, invalid)), Is.False);
            Assert.That(source.TryRead(actor, 4, out var saved), Is.True);
            Assert.That(saved.Signals.Count, Is.EqualTo(1));
        }
    }
}
