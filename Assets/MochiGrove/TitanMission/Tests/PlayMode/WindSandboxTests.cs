using System;
using System.Collections;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.TitanMission.Integration;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;

namespace MochiGrove.TitanMission.Tests.PlayMode
{
    public sealed class WindSandboxTests
    {
        private readonly SandboxScenarioWorld world = new();

        [UnityTest]
        public IEnumerator CheckpointRestoresAmbientWindPhase()
        {
            yield return world.Load(manual: true);
            world.Advance(1.35);
            double savedClock = world.Mission.Data.clock;
            var before = world.Host.Sandbox.Wind.Field.Ambient;
            yield return world.Reload();
            world.Advance(1d / 60);
            Assert.That(world.Mission.Data.clock, Is.EqualTo(savedClock + 1d / 60).Within(.00001));
            Assert.That((world.Host.Sandbox.Wind.Field.Ambient - before).magnitude, Is.LessThan(.01f));
        }

        [UnityTest]
        public IEnumerator MeasureWindAndShelterOver120SandboxFrames()
        {
            if (System.Environment.GetEnvironmentVariable("MOCHIGROVE_WIND_PROFILE") != "1")
                Assert.Ignore("Set MOCHIGROVE_WIND_PROFILE=1 to collect per-frame CPU timings.");
            yield return world.Load(manual: true);
            var player = world.Host.Actor.transform.position;
            world.Egg.firePosition = world.Ground(player + Vector3.forward * 2) + Vector3.up * .3f;
            world.Egg.fireSequence = 1;
            world.Egg.fireUntil = world.Mission.Data.clock + 10;
            yield return world.Reload();
            world.Advance(.4);
            world.Host.Sandbox.Wind.Field.LabWind = Vector3.forward * 24;
            const ProfilerRecorderOptions options = ProfilerRecorderOptions.StartImmediately |
                ProfilerRecorderOptions.CollectOnlyOnCurrentThread | ProfilerRecorderOptions.SumAllSamplesInFrame |
                ProfilerRecorderOptions.WrapAroundWhenCapacityReached;
            using var step = new ProfilerRecorder(SandboxWind.StepMarker, 1, options);
            using var shelter = new ProfilerRecorder(SandboxWind.ShelterMarker, 1, options);
            using var fire = new ProfilerRecorder(SandboxWind.FireMarker, 1, options);
            var stepSamples = new double[120];
            var shelterSamples = new double[120];
            var fireSamples = new double[120];
            float before = world.Host.Actor.Mana;
            for (int i = 0; i < 120; i++)
            {
                if (i == 30) Assert.That(world.Host.RequestBurst("wind"), Is.EqualTo(AbilityFailure.None));
                world.Advance(1d / 60);
                yield return null;
                stepSamples[i] = step.LastValue / 1_000_000d;
                shelterSamples[i] = shelter.LastValue / 1_000_000d;
                fireSamples[i] = fire.LastValue / 1_000_000d;
            }
            Assert.That(step.Valid && shelter.Valid && fire.Valid, Is.True);
            Assert.That(world.Host.Actor.Mana, Is.LessThan(before));
            WriteTimings("step", stepSamples);
            WriteTimings("shelter (included in step)", shelterSamples);
            WriteTimings("fire directional query", fireSamples);
            for (int i = 0; i < stepSamples.Length; i++) stepSamples[i] += fireSamples[i];
            WriteTimings("step + fire", stepSamples);
        }

        private static void WriteTimings(string name, double[] samples)
        {
            double sum = 0;
            var ordered = (double[])samples.Clone();
            Array.Sort(ordered);
            foreach (double sample in ordered) sum += sample;
            Debug.Log(FormattableString.Invariant(
                $"[WIND1 CPU] {name}: mean {sum / ordered.Length:F4} ms, p95 {ordered[113]:F4} ms, max {ordered[^1]:F4} ms"));
        }

        [UnityTearDown]
        public IEnumerator Close() => world.Unload();
    }
}
