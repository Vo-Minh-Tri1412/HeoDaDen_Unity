using System;
using System.Reflection;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.EggCondition;
using MochiGrove.Agents.Tests.EditMode.Perception;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.EggCondition
{
    public sealed class EggConditionTests
    {
        private static readonly Guid Egg = EggTestWorld.Egg;

        [Test]
        public void ColdThenWarmAtDifferentHoldersKeepsTheSameFreshnessCursor()
        {
            var world = new EggTestWorld { ColdUntil = 60, WarmUntil = 120 };
            var egg = world.Open();
            var custody = new EggCustodyAdapter(world, egg);
            egg.Step(Egg, 60);
            Assert.That(egg.TryRead(Egg, out var cold), Is.True);
            Assert.That(cold.fresh01, Is.EqualTo(.875f));
            foreach (string holder in new[] { "pack", "saddle", "mother.socket", "nest" })
            {
                long revision = world.Revision;
                Assert.That(custody.TryMove(EggTestWorld.Key((int)revision), 60, Egg, revision, EggMove.Transfer,
                    holder, world.Position, out _), Is.True);
                Assert.That(world.TryRead(Egg, out var entry, out var subject, out _, out _, out _), Is.True);
                Assert.That(entry, Is.EqualTo(EggTestWorld.Entry));
                Assert.That(subject, Is.EqualTo(EggTestWorld.Subject));
            }
            egg.Step(Egg, 120);
            egg.TryRead(Egg, out var warm);
            Assert.That(warm.fresh01, Is.EqualTo(.375f));
            egg.Step(Egg, 121);
            egg.TryRead(Egg, out var hot);
            Assert.That(hot.fresh01, Is.LessThan(warm.fresh01));
        }

        [Test]
        public void LiveAndUnloadedCatchupSpoilAtSameTickEvenAfterReload()
        {
            var live = new EggTestWorld { ColdUntil = 60, WarmUntil = 120 };
            var unloaded = new EggTestWorld { ColdUntil = 60, WarmUntil = 120 };
            var a = live.Open();
            var b = unloaded.Open();
            for (int t = 1; t <= 250; t++) a.Step(Egg, t);
            b.Step(Egg, 100);
            var save = b.Capture();
            b = EggConditionSystem.Restore(unloaded, _ => EggTestWorld.Definition(), save);
            Assert.That(b.TryPlanThermal(Egg, 250, out long knownThrough, out long? spoilAt), Is.True);
            Assert.That(knownThrough, Is.EqualTo(165L));
            Assert.That(spoilAt, Is.EqualTo(165L));
            Assert.That(unloaded.Tombstone, Is.Null);
            int events = 0;
            b.Lost += loss =>
            {
                Assert.That(unloaded.Tombstone.Value.Tick, Is.EqualTo(loss.Tick));
                events++;
            };
            b.Step(Egg, 250);
            b.Step(Egg, 500);
            Assert.That(events, Is.EqualTo(1));
            Assert.That(unloaded.Tombstone.Value.Tick, Is.EqualTo(165));
            Assert.That(unloaded.Tombstone.Value.Tick, Is.EqualTo(live.Tombstone.Value.Tick));
        }

        [Test]
        public void ImpactRetriesAfterRestoreAndSeparateIncarnationsHaveIndependentReceipts()
        {
            var world = new EggTestWorld();
            var egg = world.Open();
            var first = EggTestWorld.Key(1);
            Assert.That(egg.TryImpact(Egg, first, 10, 60), Is.True);
            var save = egg.Capture();
            egg = EggConditionSystem.Restore(world, _ => EggTestWorld.Definition(), save);
            Assert.That(egg.TryImpact(Egg, first, 10, 60), Is.True);
            Assert.That(egg.TryImpact(Egg, first, 10, 120), Is.False);
            Assert.That(egg.TryImpact(Egg, EggTestWorld.Key(1, 2), 11, 60), Is.True);
            Assert.That(world.Tombstone.Value.Cause, Is.EqualTo(EggLoss.Broken));
            Assert.That(world.Tombstone.Value.Tick, Is.EqualTo(11));
        }

        [Test]
        public void MissingTemperatureDefersRatherThanInventingLoss()
        {
            var world = new EggTestWorld { MissingHeat = true };
            var egg = world.Open();
            egg.Step(Egg, 300);
            Assert.That(world.Tombstone, Is.Null);
            Assert.That(egg.TryImpact(Egg, EggTestWorld.Key(1), 300, 120), Is.False);
            world.MissingHeat = false;
            Assert.That(egg.TryImpact(Egg, EggTestWorld.Key(1), 120, 120), Is.False);
            Assert.That(world.Tombstone.Value.Cause, Is.EqualTo(EggLoss.Spoiled));
        }

        [Test]
        public void DifferentShellDefinitionsUseSameImpactRule()
        {
            var world = new EggTestWorld();
            var reinforced = world.Open(EggTestWorld.Definition("egg.shell.test", 240));
            Assert.That(reinforced.TryImpact(Egg, EggTestWorld.Key(1), 10, 120), Is.True);
            reinforced.TryRead(Egg, out var state);
            Assert.That(state.integrity01, Is.EqualTo(.5f));
            Assert.That(state.loss, Is.EqualTo(EggLoss.None));
        }

        [Test]
        public void CommittedConsumptionProducesExactlyOneEatenFact()
        {
            var world = new EggTestWorld();
            var egg = world.Open();
            var receipt = EggTestWorld.Key(3);
            int losses = 0;
            egg.Lost += _ => losses++;
            Assert.That(egg.ApplyCommittedConsumption(Egg, receipt, 1), Is.True);
            Assert.That(egg.ApplyCommittedConsumption(Egg, receipt, 1), Is.True);
            Assert.That(egg.TryImpact(Egg, receipt, 1, 0), Is.False);
            Assert.That(world.Tombstone.Value.Cause, Is.EqualTo(EggLoss.Eaten));
            Assert.That(losses, Is.EqualTo(1));
        }

        [Test]
        public void RejectedTombstoneKeepsTheEggLiveAndCanRetryAtTheSameTick()
        {
            var world = new EggTestWorld { RefuseLoss = true };
            var egg = world.Open();
            var receipt = EggTestWorld.Key(5);
            Assert.That(() => egg.TryImpact(Egg, receipt, 5, 120), Throws.InvalidOperationException);
            egg.TryRead(Egg, out var prior);
            Assert.That(prior.loss, Is.EqualTo(EggLoss.None));
            Assert.That(prior.integrity01, Is.EqualTo(1f));

            world.RefuseLoss = false;
            Assert.That(egg.TryImpact(Egg, receipt, 5, 120), Is.True);
            Assert.That(world.Tombstone.Value.Tick, Is.EqualTo(5));
        }

        [Test]
        public void EmissionUsesFreshnessTemperatureAndExposureAndFollowsCustody()
        {
            var world = new EggTestWorld { ColdUntil = 600 };
            var egg = world.Open();
            var custody = new EggCustodyAdapter(world, egg);
            var field = new AgentTraceField();
            var seam = new EggScentProjection(egg, custody, field, new StealthTraceEmitter(field));
            var definition = ScriptableObject.CreateInstance<AgentTraceDefinition>();
            try
            {
                Set(definition, "id", "scent.fixture");
                Set(definition, "channels", StimulusChannel.Scent);
                Set(definition, "rangeMeters", 10f);
                Set(definition, "lifetimeTicks", 20);
                Set(definition, "defaultIntensity", .5f);
                var profile = EggTestWorld.Definition();
                Assert.That(seam.Refresh(Egg, "egg-scent", definition, profile, 0, 1, -4, 1), Is.True);
                var cold = field.CaptureSnapshot().Traces[0].Trace;
                Assert.That(custody.TryMove(EggTestWorld.Key(1), 2, Egg, 0, EggMove.Transfer, "saddle",
                    new AgentWorldPoint("valley", Vector3.right), out _), Is.True);
                Assert.That(seam.Refresh(Egg, "egg-scent", definition, profile, 0, 2, 25, .5f), Is.True);
                var warm = field.CaptureSnapshot().Traces[0].Trace;
                Assert.That(warm.TraceId, Is.EqualTo(cold.TraceId));
                Assert.That(warm.Location.RegionId, Is.EqualTo("valley"));
                egg.TryRead(Egg, out var fresh);
                Assert.That(warm.Intensity, Is.EqualTo(.5f * fresh.fresh01).Within(.00001f));
                Assert.That(cold.Intensity, Is.EqualTo(.18f).Within(.00001f));
                Assert.That(warm.Cover01, Is.Zero);
                Assert.That(warm.Source.IsValid, Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(definition);
            }
        }

        [Test]
        public void RestoredCrossRegionScentAndFlareNeedAPathAndProduceAnonymizedClues()
        {
            var field = new AgentTraceField();
            var position = new AgentWorldPoint("across-border", new Vector3(19.37f, 0, 10.25f));
            var emitter = new AgentId("hidden.fixture");
            Assert.That(field.TryPublish(new AgentTrace("scent", "egg.fixture", position, emitter,
                0, 1, 20, StimulusChannel.Scent, .7f, 12, 0)), Is.True);
            Assert.That(field.TryPublish(new AgentTrace("flare", "flare.fixture", position, emitter,
                0, 1, 20, StimulusChannel.Sight, .8f, 12, 0)), Is.True);

            var reader = StealthPerceptionFixture.Guard;
            var fixture = new StealthPerceptionFixture();
            fixture.World.TracePathReady = false;
            var restored = AgentTraceField.Restore(field.CaptureSnapshot());
            var observed = new List<AgentEvidence>();
            fixture.Perception.Observed += observed.Add;
            foreach (var row in restored.CaptureSnapshot().Traces)
                fixture.Perception.SenseTrace(reader, new AgentTraceCandidate(row.Trace, 4, 12), 1);
            fixture.Perception.PublishObservations();
            Assert.That(observed, Is.Empty);

            fixture.World.TracePathReady = true;
            fixture.World.Masked = true;
            foreach (var row in restored.CaptureSnapshot().Traces)
                fixture.Perception.SenseTrace(reader, new AgentTraceCandidate(row.Trace, 4, 12), 2);
            fixture.Perception.PublishObservations();
            var scent = observed.Find(x => x.Channel == StimulusChannel.Scent);
            Assert.That(observed.Count, Is.EqualTo(2));
            Assert.That(scent.Location.RegionId, Is.EqualTo(position.RegionId));
            Assert.That(scent.Location.Position, Is.Not.EqualTo(position.Position));
            Assert.That(scent.UncertaintyMeters, Is.GreaterThan(0));
            Assert.That(scent.RecognizedSubject.IsValid, Is.False);
            Assert.That(fixture.World.LastPathTrace.Source.IsValid, Is.False);
            var reloaded = fixture.NewWriter();
            Assert.That(reloaded.TryRestore(fixture.Perception.CaptureSnapshot()), Is.True);
            Assert.That(reloaded.TryReadTraceEstimate(reader, "scent", 2, out var cursor), Is.True);
            Assert.That(cursor.ObservationId, Is.EqualTo(scent.ObservationId));
        }

        private static void Set(AgentTraceDefinition definition, string name, object value) =>
            typeof(AgentTraceDefinition).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(definition, value);
    }
}
