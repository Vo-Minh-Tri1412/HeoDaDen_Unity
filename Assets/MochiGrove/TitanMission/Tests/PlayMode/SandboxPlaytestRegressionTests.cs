using System;
using System.Collections;
using System.Diagnostics;
using MochiGrove.Environment.Integration;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.PlayerFoundation.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace MochiGrove.TitanMission.Tests.PlayMode
{
    public sealed class SandboxPlaytestRegressionTests
    {
        private readonly SandboxScenarioWorld world = new();

        private static double ElapsedMilliseconds(long start) =>
            (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;

        [UnityTearDown]
        public IEnumerator UnloadSandbox() => world.Unload();

        [UnityTest, Timeout(240000)]
        public IEnumerator ColdPlayerWarmsBesideAndInsideCampfire()
        {
            yield return world.Load(manual: true);
            var spawn = world.Host.Actor.transform.position;
            var ground = world.Ground(spawn);
            world.Egg.firePosition = ground + Vector3.up * .24f;
            world.Egg.fireSequence = 1;
            world.Egg.fireUntil = world.Mission.Data.clock + 36;
            yield return world.Reload();

            world.PlacePlayer(ground + Vector3.right * 1.6f);
            var vitals = world.Host.Vitals;
            var stats = ((IPlayerFoundation)world.Host).State.Stats;
            float secondsToChill = (vitals.Warmth - 8) * (1 + stats.Insulation * .08f) / 3;
            vitals.Tick(secondsToChill, false, 100, false, stats);
            Assert.That(vitals.Health, Is.GreaterThan(0), "The fixture must chill a living player.");
            float cold = vitals.Warmth;
            Assert.That(cold, Is.LessThan(15));

            world.Advance(6);
            Assert.That(vitals.Warmth, Is.GreaterThan(cold + 1), "Warmth should rise beside a burning campfire.");
            float beside = vitals.Warmth;
            world.PlacePlayer(ground);
            world.Advance(3);
            Assert.That(vitals.Warmth, Is.GreaterThan(beside), "Standing inside the flame also exposes the player to heat.");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator ColdCollapseKeepsItsCauseOnTheRecoveryScreen()
        {
            yield return world.Load(manual: true);
            var foundation = (IPlayerFoundation)world.Host;
            var stats = foundation.State.Stats;
            var vitals = world.Host.Vitals;
            float secondsToChill = (vitals.Warmth - .5f) * (1 + stats.Insulation * .08f) / 3;
            vitals.Tick(secondsToChill, false, 100, false, stats);
            vitals.ChangeHealth(.05f - vitals.Health, stats.MaxHealth);

            world.Advance(1);
            Assert.That(vitals.Warmth, Is.EqualTo(0));
            Assert.That(vitals.Health, Is.GreaterThan(0), "Critical warmth needs time to warn the player.");
            Assert.That(world.Host.Recovering, Is.False);
            world.Advance(2);
            Assert.That(world.Host.Recovering, Is.True);
            Assert.That(foundation.State.DeathCause, Is.EqualTo("Cause of death: exposure to cold"));
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator MeasureFirstAndRepeatedAimedCastsAndBursts()
        {
            yield return world.Load(manual: true);
            var host = world.Host;
            var actor = host.Actor;
            var environment = UnityEngine.Object.FindAnyObjectByType<EnvironmentWorldHost>();
            var aim = new GameplayInputFrame(Vector2.zero, Vector2.zero, true, true, false, false, false, false, false);
            var vitals = host.Vitals;
            float health = ((IPlayerFoundation)host).State.MaxHealth;
            int releases = 0;
            actor.ProjectileCommitted += (_, drawn) => { if (!drawn) releases++; };
            for (int slot = 1; slot <= 7; slot++)
            {
                Assert.That(host.ActivateHotbar(slot), Is.EqualTo(PlayerCommandResult.Ok));
                string element = host.CurrentElement.Id;
                for (int attempt = 1; attempt <= 3; attempt++)
                {
                    vitals.Revive(1, 100, 0, health);
                    actor.RestoreResources(actor.MaximumMana);
                    int expected = releases + 1;
                    long allocated = GC.GetAllocatedBytesForCurrentThread();
                    long candidates = environment.TotalIntegratedInfluenceSamples;
                    long start = Stopwatch.GetTimestamp();
                    actor.ProcessInput(aim, 0);
                    double inputMs = ElapsedMilliseconds(start);
                    Assert.That(releases, Is.EqualTo(expected), $"Aimed {element}, attempt {attempt}");
                    double peakStep = 0;
                    for (int tick = 0; tick < 30; tick++)
                    {
                        start = Stopwatch.GetTimestamp();
                        world.Advance(1.0 / 60);
                        peakStep = System.Math.Max(peakStep, ElapsedMilliseconds(start));
                    }
                    Debug.Log(FormattableString.Invariant($"[B1 timings] aimed {element} #{attempt} input={inputMs:F3} ms, peak tick={peakStep:F3} ms, candidates={environment.TotalIntegratedInfluenceSamples - candidates}, bytes={GC.GetAllocatedBytesForCurrentThread() - allocated}"));
                    world.Advance(1.6);
                    yield return null;
                }
            }

            for (int slot = 1; slot <= 7; slot++)
            {
                Assert.That(host.ActivateHotbar(slot), Is.EqualTo(PlayerCommandResult.Ok));
                string element = host.CurrentElement.Id;
                if (element == "water") world.PlacePlayer(host.Field.RiverBank(1));
                for (int attempt = 1; attempt <= 3; attempt++)
                {
                    vitals.Revive(1, 100, 0, health);
                    actor.RestoreResources(element == "earth" ? 14 : actor.MaximumMana);
                    float before = actor.Mana;
                    long allocated = GC.GetAllocatedBytesForCurrentThread();
                    long candidates = environment.TotalIntegratedInfluenceSamples;
                    long start = Stopwatch.GetTimestamp();
                    var result = host.RequestBurst(element);
                    double inputMs = ElapsedMilliseconds(start);
                    Assert.That(result, Is.EqualTo(AbilityFailure.None), $"Burst {element}, attempt {attempt}");
                    double peakStep = 0;
                    for (int tick = 0; tick < 24; tick++)
                    {
                        start = Stopwatch.GetTimestamp();
                        world.Advance(1.0 / 60);
                        peakStep = System.Math.Max(peakStep, ElapsedMilliseconds(start));
                    }
                    Debug.Log(FormattableString.Invariant($"[B1 timings] burst {element} #{attempt} input={inputMs:F3} ms, peak tick={peakStep:F3} ms, candidates={environment.TotalIntegratedInfluenceSamples - candidates}, bytes={GC.GetAllocatedBytesForCurrentThread() - allocated}, mana spent={before - actor.Mana:F1}"));
                    // An earth ring physically obstructs the next ring until it expires.
                    world.Advance(element switch { "earth" => 10.5, "darkness" => 8.5, "light" => 6.5, _ => 2.1 });
                    yield return null;
                }
            }
        }
    }
}
