using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.Information
{
    public sealed class TraceFieldTests
    {
        private static readonly AgentWorldPoint Center = new("region", Vector3.zero);
        private static readonly AgentId Source = new("source");

        [Test]
        public void QueryAppendsClosestLocalTracesAndHidesSource()
        {
            IAgentTraceField field = new AgentTraceField();
            field.Publish(Trace("far", 9));
            field.Publish(Trace("wrong-region", 1, region: "elsewhere"));
            field.Publish(Trace("other-sense", 1, channel: StimulusChannel.Hearing));
            field.Publish(Trace("out-of-trace-range", 5, range: 4));
            field.Publish(Trace("covered", 4, cover: .75f));
            field.Publish(Trace("future", 1, tick: 7));
            field.Publish(Trace("footprint-b", 3));
            field.Publish(Trace("footprint-a", 3));
            field.Publish(Trace("out-of-query-range", 15, range: 20));

            var results = new List<AgentTrace> { Trace("existing", 0) };
            field.Collect(new AgentTraceQuery(Center, 10, StimulusChannel.Sight, 5, 2), results);

            Assert.That(results.ConvertAll(trace => trace.TraceId),
                Is.EqualTo(new[] { "existing", "footprint-a", "footprint-b" }));
            Assert.That(results[1].Source.IsValid, Is.False);
        }

        [Test]
        public void ContinuingTraceUsesAuthoredDefaultsAndKeepsOriginThroughRefresh()
        {
            var definition = ScriptableObject.CreateInstance<AgentTraceDefinition>();
            try
            {
                JsonUtility.FromJsonOverwrite(
                    "{\"id\":\"trace\",\"channels\":1,\"defaultIntensity\":2,\"rangeMeters\":8,\"lifetimeTicks\":6}",
                    definition);
                var field = new AgentTraceField(new[] { definition });
                var moved = new AgentWorldPoint("region", Vector3.right);
                Assert.That(field.TryPublishDefined("ongoing", "trace", Center, Source, 2, 0), Is.True);
                Assert.That(field.TryPublishDefined("ongoing", "trace", moved, Source, 7, 0), Is.True);
                Assert.That(field.TryPublishDefined("ongoing", "trace", Center, Source, 2, 0), Is.False);

                var results = new List<AgentTrace>();
                field.Collect(new AgentTraceQuery(Center, 10, StimulusChannel.Sight, 12, 1), results);
                Assert.That(results.Count, Is.EqualTo(1));
                Assert.That(results[0].CreatedTick, Is.EqualTo(2));
                Assert.That(results[0].RefreshedTick, Is.EqualTo(7));
                Assert.That(results[0].ExpiresTick, Is.EqualTo(13));
                Assert.That(results[0].Location.Position, Is.EqualTo(moved.Position));
                Assert.That(results[0].Intensity, Is.EqualTo(2));

                results.Clear();
                field.Collect(new AgentTraceQuery(Center, 10, StimulusChannel.Sight, 13, 1), results);
                Assert.That(results, Is.Empty);
            }
            finally { Object.DestroyImmediate(definition); }
        }

        [Test]
        public void ConcealmentBlocksNewDiscoveryAndRemovalRetiresTraceId()
        {
            var field = new AgentTraceField();
            field.Publish(Trace("body-trace", 2));
            var query = new AgentTraceQuery(Center, 10, StimulusChannel.Sight, 5, 4);
            var observer = new AgentId("finder");

            Assert.That(field.TrySetCover("body-trace", 1, 5), Is.True);
            Assert.That(field.TryObserve("body-trace", query, "hidden", observer, Center, 2, .9f, out _), Is.False);
            Assert.That(field.TrySetCover("body-trace", 0, 5), Is.True);
            Assert.That(field.TryObserve("body-trace", query, "seen", observer, Center, 2, .9f, out var clue), Is.True);
            Assert.That(clue.Kind, Is.EqualTo(AgentEvidenceKind.IndirectClue));
            Assert.That(clue.RecognizedSubject.IsValid, Is.False);
            Assert.That(clue.ObservedTick, Is.EqualTo(5));
            Assert.That(field.TryRemove("body-trace", 6), Is.True);
            Assert.That(field.TryPublish(Trace("body-trace", 2, tick: 7)), Is.False);

            var restored = AgentTraceField.Restore(field.CaptureSnapshot());
            Assert.That(restored.TryPublish(Trace("body-trace", 2, tick: 7)), Is.False);
        }

        private static AgentTrace Trace(string id, float x, string region = "region",
            StimulusChannel channel = StimulusChannel.Sight, float range = 10, float cover = 0, long tick = 1) =>
            new(id, "trace", new AgentWorldPoint(region, new Vector3(x, 0, 0)), Source,
                tick, tick, tick + 10, channel, 1, range, cover);
    }
}
