using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Audio.Runtime;
using MochiGrove.Audio.Runtime.Contracts;
using NUnit.Framework;
using UnityEngine;
using static MochiGrove.Audio.Tests.EditMode.AcousticFixture;

namespace MochiGrove.Audio.Tests.EditMode
{
    public sealed class AcousticSourceTests
    {
        [TestCase("fire")]
        [TestCase("water")]
        [TestCase("wind")]
        [TestCase("ice")]
        [TestCase("earth")]
        [TestCase("light")]
        [TestCase("shadow")]
        public void ReleaseAndCommittedPhenomenonEmitAtTheirOwnPoints(string element)
        {
            var field = new AgentTraceField();
            var audio = CreateAudio(field);
            var emissions = new List<SoundEmission>();
            audio.Emitted += emissions.Add;
            var worldPoint = new AgentWorldPoint("island", new Vector3(2, 0, 3));
            Assert.That(audio.CommitSource(Source("release", "cast." + element, 1)), Is.EqualTo(AcousticCommit.Committed));
            Assert.That(audio.CommitSource(Source("consequence", "world." + element, 1, point: worldPoint)),
                Is.EqualTo(AcousticCommit.Committed));
            Assert.That(emissions[0].Trace.Location.Position, Is.EqualTo(Origin.Position));
            Assert.That(emissions[0].CueStackId, Is.EqualTo("magic.cast." + element));
            Assert.That(emissions[1].Trace.Location.Position, Is.EqualTo(worldPoint.Position));
            Assert.That(emissions[1].CueStackId, Is.EqualTo("magic.impact." + element));
            Assert.That(Hear(field, 1).Count, Is.EqualTo(2));
        }

        [Test]
        public void QuietTransitionAndUnregisteredElementLeaveNoTrace()
        {
            var field = new AgentTraceField();
            var audio = CreateAudio(field);
            Assert.That(audio.CommitSource(Source("freeze", "freeze", 1)), Is.EqualTo(AcousticCommit.Quiet));
            Assert.That(audio.CommitSource(Source("zap", "cast.electricity", 1)), Is.EqualTo(AcousticCommit.Rejected));
            Assert.That(Hear(field, 1), Is.Empty);
        }

        [Test]
        public void MutedBodyCreatesNoCallAndDistinctCreatureCallsCanOverlap()
        {
            var field = new AgentTraceField();
            var audio = CreateAudio(field);
            var calls = new List<SoundEmission>();
            audio.Emitted += calls.Add;
            Assert.That(audio.CommitCall(Source("mouth-covered", "alarm", 1), false), Is.EqualTo(AcousticCommit.Quiet));
            Assert.That(audio.CommitCall(Source("mouth-covered", "alarm", 1), true), Is.EqualTo(AcousticCommit.Rejected));
            Assert.That(audio.CommitCall(Source("call-1", "roar", 1), true), Is.EqualTo(AcousticCommit.Committed));
            Assert.That(audio.CommitCall(Source("call-2", "alarm", 1), true), Is.EqualTo(AcousticCommit.Committed));
            Assert.That(calls[0].CueStackId, Is.EqualTo("titan.vocal_search"));
            Assert.That(calls[1].CueStackId, Is.EqualTo("witness.alert_guard"));
            Assert.That(Hear(field, 1).Count, Is.EqualTo(2));
            Assert.That(Hear(field, 1)[0].Trace.Source.IsValid, Is.False);
        }

        [Test]
        public void LoopRefreshMovesLeaseAndStopWithdrawsItWithoutAnEndCue()
        {
            var field = new AgentTraceField();
            var audio = CreateAudio(field);
            var emissions = new List<SoundEmission>();
            var ended = new List<SoundEnded>();
            audio.Emitted += emissions.Add;
            audio.Ended += ended.Add;
            string fire = AcousticIdentity.Generation("campfire", 4);
            Assert.That(audio.CommitSource(Source(fire, "burning", 3)), Is.EqualTo(AcousticCommit.Committed));
            Assert.That(audio.CommitSource(Source(fire, "burning", 12)), Is.EqualTo(AcousticCommit.Committed));
            Assert.That(emissions.Count, Is.EqualTo(1));

            var moved = new AgentWorldPoint("island", new Vector3(1, 0, 0));
            Assert.That(audio.CommitSource(Source(fire, "burning", 33, point: moved)), Is.EqualTo(AcousticCommit.Committed));
            var refreshed = emissions[1];
            Assert.That(refreshed.Sustained, Is.True);
            Assert.That(refreshed.Trace.TraceId, Is.EqualTo(emissions[0].Trace.TraceId));
            Assert.That(refreshed.Trace.Location.Position, Is.EqualTo(moved.Position));
            Assert.That(refreshed.Trace.CreatedTick, Is.EqualTo(3));
            Assert.That(refreshed.Trace.ExpiresTick, Is.EqualTo(94));

            Assert.That(audio.StopSource(fire, 34), Is.EqualTo(AcousticCommit.Committed));
            Assert.That(audio.StopSource(fire, 34), Is.EqualTo(AcousticCommit.AlreadyCommitted));
            Assert.That(audio.CommitSource(Source(fire, "burning", 35)), Is.EqualTo(AcousticCommit.Rejected));
            Assert.That(Hear(field, 35), Is.Empty);
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].TraceId, Is.EqualTo(refreshed.Trace.TraceId));
            Assert.That(emissions.Count, Is.EqualTo(2));
        }

        [Test]
        public void LoopResumesFromC05WithoutReplayingPulseOrChangingCreatedTick()
        {
            var originalField = new AgentTraceField();
            var original = CreateAudio(originalField);
            SoundEmission sustained = default;
            original.Emitted += e => { if (e.Sustained) sustained = e; };
            original.CommitSource(Source("fire", "burning", 3));
            original.CommitSource(Source("ignition", "world.fire", 3));
            original.SealTick(3);

            var restoredField = AgentTraceField.Restore(originalField.CaptureSnapshot());
            var restored = CreateAudio(restoredField, 3);
            var projections = new List<SoundEmission>();
            restored.Emitted += projections.Add;
            Assert.That(restored.TryResumeSource("fire", "burning", sustained.Trace), Is.True);
            Assert.That(restored.TryReadActiveLoop(sustained.Trace.TraceId, 3, out var liveLoop), Is.True);
            Assert.That(liveLoop.CueStackId, Is.EqualTo("magic.campfire_loop"));
            Assert.That(restored.TryReadActiveLoop(sustained.Trace.TraceId, 64, out _), Is.False);
            Assert.That(restored.CommitSource(Source("ignition", "world.fire", 3)), Is.EqualTo(AcousticCommit.Rejected));
            Assert.That(projections, Is.Empty);
            Assert.That(restored.CommitSource(Source("fire", "burning", 33)), Is.EqualTo(AcousticCommit.Committed));
            Assert.That(projections[0].Trace.CreatedTick, Is.EqualTo(3));
        }

        [Test]
        public void ALoopGapPastExpiryRequiresAWorldOwnerGenerationChange()
        {
            var field = new AgentTraceField();
            var audio = CreateAudio(field);
            string oldFire = AcousticIdentity.Generation("campfire", 1);
            string newFire = AcousticIdentity.Generation("campfire", 2);
            audio.CommitSource(Source(oldFire, "burning", 1));

            Assert.That(audio.CommitSource(Source(oldFire, "burning", 62)), Is.EqualTo(AcousticCommit.Rejected));
            Assert.That(Hear(field, 62), Is.Empty);
            Assert.That(audio.CommitSource(Source(newFire, "burning", 62)), Is.EqualTo(AcousticCommit.Committed));
            Assert.That(Hear(field, 62)[0].Trace.CreatedTick, Is.EqualTo(62));
        }

        [Test]
        public void AmbienceBlendsByBiomeAndWrapsMidnightThenOpensWeatherGeneration()
        {
            var field = new AgentTraceField();
            var audio = CreateAudio(field);
            var emissions = new List<SoundEmission>();
            var ended = new List<SoundEnded>();
            audio.Emitted += emissions.Add;
            audio.Ended += ended.Add;
            Assert.That(audio.CommitAmbience(Ambience(1, 23, blend: .25f)), Is.EqualTo(AcousticCommit.Committed));
            Assert.That(emissions[0].CueStackId, Is.EqualTo("amb.plains_night"));
            Assert.That(emissions[0].Trace.Intensity, Is.EqualTo(.75f));
            Assert.That(emissions[1].CueStackId, Is.EqualTo("amb.snow_wind"));
            Assert.That(emissions[1].Trace.Intensity, Is.EqualTo(.25f));

            Assert.That(audio.CommitAmbience(Ambience(31, 0, blend: .25f)), Is.EqualTo(AcousticCommit.Committed));
            Assert.That(emissions[2].Trace.TraceId, Is.EqualTo(emissions[0].Trace.TraceId));
            Assert.That(audio.CommitAmbience(Ambience(32, 0, "rain", .5f)), Is.EqualTo(AcousticCommit.Committed));
            Assert.That(emissions[4].CueStackId, Is.EqualTo("amb.river_water"));
            Assert.That(emissions[4].Trace.Intensity, Is.EqualTo(.5f));
            Assert.That(ended.Count, Is.EqualTo(2));
            Assert.That(Hear(field, 32).Count, Is.EqualTo(1));

            audio.RetireExpiredLoops(93);
            Assert.That(Hear(field, 93), Is.Empty);
            Assert.That(ended.Count, Is.EqualTo(3));
        }

        [Test]
        public void AmbienceRestoresSameLayerGenerationAcrossCheckpoint()
        {
            var field = new AgentTraceField();
            var audio = CreateAudio(field);
            SoundEmission layer = default;
            audio.Emitted += e => layer = e;
            audio.CommitAmbience(Ambience(1, 12));
            string id = layer.Trace.TraceId;

            var restored = CreateAudio(AgentTraceField.Restore(field.CaptureSnapshot()), 1);
            Assert.That(restored.TryResumeAmbience("valley", "day", layer.Trace), Is.True);
            restored.Emitted += e => layer = e;
            Assert.That(restored.CommitAmbience(Ambience(31, 13)), Is.EqualTo(AcousticCommit.Committed));
            Assert.That(layer.Trace.TraceId, Is.EqualTo(id));
            Assert.That(layer.Trace.RefreshedTick, Is.EqualTo(31));
        }

        [Test]
        public void PartialAmbienceWriteMustRetrySameSampleBeforePresentingOrSealing()
        {
            var field = new AcousticTestField { RejectPublishNumber = 2 };
            var audio = CreateAudio(field);
            var emitted = new List<SoundEmission>();
            audio.Emitted += e =>
            {
                Assert.That(Hear(field.Field, 1).Count, Is.EqualTo(2));
                emitted.Add(e);
            };
            var blend = Ambience(1, 12, blend: .25f);
            Assert.That(audio.CommitAmbience(blend), Is.EqualTo(AcousticCommit.Rejected));
            Assert.That(emitted, Is.Empty);
            Assert.That(audio.CommitAmbience(Ambience(1, 12, blend: .5f)), Is.EqualTo(AcousticCommit.Rejected));
            Assert.That(audio.CommitSource(Source("later", "cast.fire", 2)), Is.EqualTo(AcousticCommit.Rejected));
            Assert.Throws<InvalidOperationException>(() => audio.SealTick(1));

            Assert.That(audio.CommitAmbience(blend), Is.EqualTo(AcousticCommit.Committed));
            Assert.That(audio.CommitAmbience(blend), Is.EqualTo(AcousticCommit.AlreadyCommitted));
            Assert.That(emitted.Count, Is.EqualTo(2));
            audio.SealTick(1);
        }

        [Test]
        public void AmbienceTransitionDeliversPreviousEndOnlyAfterReplacementIsAccepted()
        {
            var field = new AcousticTestField { RejectPublishNumber = 2 };
            var audio = CreateAudio(field);
            var emissions = new List<SoundEmission>();
            var ended = new List<SoundEnded>();
            audio.Emitted += emissions.Add;
            audio.Ended += ended.Add;
            audio.CommitAmbience(Ambience(1, 12));
            string previousId = emissions[0].Trace.TraceId;

            var night = Ambience(2, 18);
            Assert.That(audio.CommitAmbience(night), Is.EqualTo(AcousticCommit.Rejected));
            Assert.That(ended, Is.Empty);
            Assert.That(emissions.Count, Is.EqualTo(1));
            Assert.That(audio.CommitAmbience(night), Is.EqualTo(AcousticCommit.Committed));
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].TraceId, Is.EqualTo(previousId));
            Assert.That(emissions[1].CueStackId, Is.EqualTo("amb.plains_night"));
        }
    }
}
