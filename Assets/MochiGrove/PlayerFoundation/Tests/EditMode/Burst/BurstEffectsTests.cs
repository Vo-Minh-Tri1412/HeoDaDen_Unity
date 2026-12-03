using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.PlayerFoundation.Runtime.Burst;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MochiGrove.PlayerFoundation.Tests.EditMode.Burst
{
    public sealed class BurstEffectsTests
    {
        private static readonly SubjectRef Caster = new(SubjectKind.Agent, "caster", 7);
        private static readonly SubjectRef Mount = new(SubjectKind.Agent, "mount", 1);

        [Test]
        public void CloakStartsAtCommitExtendsOneIntervalAndEndsOnDeathOrExpiry()
        {
            var asset = ScriptableObject.CreateInstance<BurstCloakProfile>();
            try
            {
                BurstCastingTests.Set(asset, "id", "veil");
                var world = new BurstTestPreparation();
                var mask = new BurstEffects("attempt", _ => asset, world, _ => throw new InvalidOperationException());
                var changes = new List<(SubjectRef, long)>();
                mask.Changed += (subject, tick) => changes.Add((subject, tick));
                var first = Plan(1, 15, 315, "veil");
                Assert.That(mask.TryPrepare(first, out var pending), Is.EqualTo(AbilityFailure.None));
                Assert.That(mask.ConcealsBody(Caster, 15), Is.False);
                using (pending) pending.Activate();
                Assert.That(mask.ConcealsBody(Caster, 14), Is.False);
                Assert.That(mask.ConcealsBody(Caster, 15), Is.True);
                Assert.That(mask.ConcealsBody(Mount, 15), Is.False);

                Apply(mask, Plan(2, 20, 320, "veil"));
                Apply(mask, Plan(3, 25, 319, "veil"));
                Assert.That(changes, Is.EqualTo(new[] { (Caster, 15L) }));
                Assert.That(mask.ConcealsBody(Caster, 319), Is.True);
                mask.Advance(320);
                Assert.That(mask.ConcealsBody(Caster, 320), Is.False);
                Apply(mask, Plan(4, 330, 630, "veil"));
                mask.BreakCloak(Caster, 331);
                mask.BreakCloak(Caster, 332);
                Assert.That(mask.ConcealsBody(Caster, 331), Is.False);
                Assert.That(changes, Is.EqualTo(new[] { (Caster, 15L), (Caster, 320L), (Caster, 330L), (Caster, 331L) }));
                Assert.That(world.Opens, Is.Zero);
            }
            finally { Object.DestroyImmediate(asset); }
        }

        [Test]
        public void RoofRejectsFlareBeforeTraceReservationAndMissingHorizonCanRevalidate()
        {
            var plan = Plan(1, 0, 360, "light");
            var state = new BurstFlareState(plan, "signal", "glow", 45, 30, 350, 1);
            AbilityFailure readiness = AbilityFailure.SpawnBlocked;
            int claims = 0;
            var preflight = new BurstFlarePreparation((region, start, end) =>
            {
                Assert.That(region, Is.EqualTo("river"));
                Assert.That(end.y - start.y, Is.EqualTo(45));
                return readiness;
            }, _ =>
            {
                claims++;
                return (AbilityFailure.None, new BurstEffectLease(() => { }));
            });
            Assert.That(preflight.Prepare(state).Item1, Is.EqualTo(AbilityFailure.SpawnBlocked));
            Assert.That(claims, Is.Zero);
            readiness = AbilityFailure.None;
            var prepared = preflight.Prepare(state);
            readiness = AbilityFailure.InvalidTrajectory;
            using (prepared.Item2)
                Assert.That(((BurstEffectLease)prepared.Item2).Revalidate(), Is.EqualTo(readiness));
        }

        [Test]
        public void FlareSnapshotKeepsDistinctIdsAndTrajectoryAfterDefinitionsDisappear()
        {
            var asset = ScriptableObject.CreateInstance<BurstFlareProfile>();
            try
            {
                BurstCastingTests.Set(asset, "id", "glow");
                BurstCastingTests.Set(asset, "traceKindId", "white-test-signal");
                var world = new BurstTestPreparation();
                int releases = 0;
                var states = new BurstEffects("attempt", _ => asset, world,
                    _ => (AbilityFailure.None, new BurstEffectLease(() => releases++)));
                Apply(states, Plan(1, 0, 360, "glow"));
                Apply(states, Plan(2, 0, 360, "glow"));
                var before = states.Capture();
                Assert.That(before.Flares[0].TraceId, Is.Not.EqualTo(before.Flares[1].TraceId));
                Assert.That(before.Flares[0].PositionAt(30).y, Is.EqualTo(15).Within(0.0001));
                Assert.That(before.Flares[0].PositionAt(90).y, Is.EqualTo(45).Within(0.0001));

                var after = new BurstEffects("attempt", _ => null, world, _ => throw new InvalidOperationException());
                Assert.That(after.TryRestore(90, before), Is.True);
                var current = new List<BurstFlareState>();
                after.CollectFlares(90, current);
                Assert.That(current[0].TraceId, Is.EqualTo(before.Flares[0].TraceId));
                Assert.That(current[0].PositionAt(90), Is.EqualTo(before.Flares[0].PositionAt(90)));
                after.Advance(360);
                current.Clear();
                after.CollectFlares(360, current);
                Assert.That(current, Is.Empty);
                Assert.That(releases, Is.EqualTo(2));
                Assert.That(world.Opens, Is.Zero);
            }
            finally { Object.DestroyImmediate(asset); }
        }

        private static BurstPlan Plan(long sequence, long tick, long end, string profile) =>
            new(new ActionExecutionId(Caster, sequence), "example", "burst", profile, "river", Vector3.zero, tick, end, 0, 16);

        private static void Apply(BurstEffects effects, in BurstPlan plan)
        {
            Assert.That(effects.TryPrepare(plan, out var lease), Is.EqualTo(AbilityFailure.None));
            using (lease) lease.Activate();
        }
    }
}
