using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MochiGrove.Animation.Runtime.Contracts;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Movement;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Presentation;
using MochiGrove.Gameplay.Runtime.Timing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace MochiGrove.TitanMission.Tests.PlayMode
{
    public sealed class SandboxAnimationTests
    {
        private readonly SandboxScenarioWorld world = new();

        [UnityTearDown]
        public IEnumerator Close() => world.Unload();

        [UnityTest, Timeout(240000)]
        public IEnumerator DisabledGraphKeepsPlayerContactsAndAuthoritativeActionMarkers()
        {
            yield return world.Load(manual: true);
            var actor = world.Host.Actor;
            var presentation = actor.Presentation;
            Assert.That(presentation.Locomotion, Is.Not.Null);
            var contacts = new List<GroundContact>();
            var facts = new List<AnimationFact>();
            presentation.Locomotion.GroundContactCommitted += contacts.Add;
            world.Host.AnimationProjected += facts.Add;
            presentation.SetDetail(false);
            actor.ProcessInput(new GameplayInputFrame(Vector2.up, Vector2.zero, false, false, false, false, false, false, false), 0);
            for (int i = 0; i < 96; i++) world.Advance(SimulationClock.StepSeconds);
            actor.ProcessInput(new GameplayInputFrame(Vector2.zero, Vector2.zero, true, false, false, false, false, false, false), 0);
            for (int i = 0; i <= actor.MeleeTiming.Duration; i++) world.Advance(SimulationClock.StepSeconds);
            Assert.That(contacts.Count, Is.GreaterThan(0));
            Assert.That(contacts.Select(contact => contact.Key).Distinct().Count(), Is.EqualTo(contacts.Count));
            Assert.That(facts.Count(fact => fact.ActionId == actor.MeleeId && fact.Marker == MarkerKind.HitOpen), Is.EqualTo(1));
            Assert.That(facts.Count(fact => fact.ActionId == actor.MeleeId && fact.Marker == MarkerKind.HitClose), Is.EqualTo(1));
            int releases = 0;
            actor.ProjectileCommitted += (_, _) => releases++;
            actor.ProcessInput(new GameplayInputFrame(Vector2.zero, Vector2.zero, true, true, false, false, false, false, false), 0);
            world.Advance(.15);
            Assert.That(releases, Is.EqualTo(1));
            Assert.That(facts.Count(fact => fact.Marker == MarkerKind.Release), Is.EqualTo(1));
            presentation.SetDetail(true);
            actor.Present();
            world.Advance(.15);
            Assert.That(facts.Count(fact => fact.Marker == MarkerKind.Release), Is.EqualTo(1));
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator ProfileTwoHumanoidsInTheSandbox()
        {
            yield return world.Load(manual: true);
            var scout = world.ApproachWitness("guard-route");
            var guard = scout.GetComponentInChildren<CharacterPresentation>(true);
            Assert.That(guard, Is.Not.Null, "The scout needs the staged Humanoid view.");
            Assert.That(guard.Animator.avatar.isHuman, Is.True);
            yield return null;
            var actor = world.Host.Actor;
            var player = actor.Presentation;
            var idle = new CharacterPose(0, true, ActionKind.None, 0, 0);
            const int warmup = 24;
            const int samples = 180;
            foreach (bool near in new[] { true, false })
            {
                player.SetDetail(near);
                guard.SetDetail(near);
                var playerCosts = new double[samples];
                var scoutCosts = new double[samples];
                for (int index = -warmup; index < samples; index++)
                {
                    world.Advance(SimulationClock.StepSeconds);
                    long start = Stopwatch.GetTimestamp();
                    actor.Present();
                    long middle = Stopwatch.GetTimestamp();
                    guard.Evaluate(idle, world.Mission.Data.clock);
                    long end = Stopwatch.GetTimestamp();
                    if (index < 0) continue;
                    playerCosts[index] = (middle - start) * 1000d / Stopwatch.Frequency;
                    scoutCosts[index] = (end - middle) * 1000d / Stopwatch.Frequency;
                }
                Report(near, "tuxedo", playerCosts);
                Report(near, "route-scout", scoutCosts);
            }
            player.SetDetail(true);
            guard.SetDetail(true);
        }

        private static void Report(bool near, string agent, double[] costs)
        {
            Array.Sort(costs);
            double Percentile(double percentile) => costs[(int)Math.Ceiling(percentile * costs.Length) - 1];
            Debug.Log(FormattableString.Invariant($"ANIM-1 {agent} {(near ? "near" : "far")}, ms/call, n={costs.Length}, p50={Percentile(.5):F4}, p95={Percentile(.95):F4}, p99={Percentile(.99):F4}, max={costs[^1]:F4}"));
        }
    }
}
