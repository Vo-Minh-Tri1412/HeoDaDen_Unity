using System.Collections.Generic;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.WorldObjects.Burst;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Gameplay.Tests.EditMode.WorldObjects.Burst
{
    public sealed class BurstRadialTests
    {
        private static readonly SubjectRef Caster = new(SubjectKind.Agent, "caster", 1);

        [Test]
        public void OppositeAndVerticalTargetsAreSampledOnceWithCoverAndOwnerExclusion()
        {
            var contacts = new List<BurstContact>
            {
                Hit("right", Vector3.right, exposed: false),
                Hit("right", 2 * Vector3.right),
                Hit("right", 1.5f * Vector3.right),
                Hit("left", -1.5f * Vector3.right),
                Hit("above", 1.5f * Vector3.up),
                Hit("below", -1.5f * Vector3.up),
                Hit("caster-body", Vector3.zero, attached: Caster),
                Hit("child-gear", Vector3.up, attached: Caster),
                Hit("rim", 3 * Vector3.up),
                Hit("outside", new Vector3(2, 2, 2)),
                Hit("screened", Vector3.left, exposed: false),
                Hit("wrong-layer", Vector3.one, eligible: false)
            };
            var first = new List<BurstHit>();
            var second = new List<BurstHit>();
            Assert.That(BurstRadial.Collect(Caster, Vector3.zero, 3, 1, contacts, true, false, first),
                Is.EqualTo(AbilityFailure.None));
            contacts.Reverse();
            BurstRadial.Collect(Caster, Vector3.zero, 3, 1, contacts, true, false, second);
            Assert.That(first, Is.EqualTo(second));
            Assert.That(first.Select(hit => hit.TargetId), Is.EqualTo(new[] { "above", "below", "left", "right" }));
            Assert.That(first.Select(hit => hit.Direction),
                Is.EqualTo(new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right }));
            foreach (var hit in first) Assert.That(hit.Weight, Is.EqualTo(0.5f));
        }

        [Test]
        public void CoincidentBodyGetsScalarDoseAndOnlyOneSurfaceDirectedImpulse()
        {
            var contacts = new[] { Hit("aligned", Vector3.zero, offset: Vector3.right), Hit("still", Vector3.zero) };
            var hits = new List<BurstHit>();
            BurstRadial.Collect(Caster, Vector3.zero, 3, 1, contacts, true, false, hits);
            var receiver = new BurstTestReceiver();
            Assert.That(hits.Select(hit => hit.Weight), Is.EqualTo(new[] { 1f, 1f }));
            Assert.That(BurstImpulseBatch.TryPrepare(hits, 10, _ => receiver, out var batch), Is.EqualTo(AbilityFailure.None));
            Assert.That(receiver.Impulses, Is.Empty);
            batch.Commit();
            batch.Commit();
            Assert.That(receiver.Impulses, Is.EqualTo(new[] { 10f * Vector3.right }));
        }

        [TestCase(false, false, AbilityFailure.InvalidTrajectory)]
        [TestCase(true, true, AbilityFailure.CapacityReached)]
        public void UnknownOrSaturatedReadNeverReturnsPartialHits(bool ready, bool saturated, AbilityFailure failure)
        {
            var hits = new List<BurstHit>();
            Assert.That(BurstRadial.Collect(Caster, Vector3.zero, 3, 1, new[] { Hit("target", Vector3.one) },
                ready, saturated, hits), Is.EqualTo(failure));
            Assert.That(hits, Is.Empty);
        }

        private static BurstContact Hit(string id, Vector3 position, Vector3 offset = default,
            bool exposed = true, bool eligible = true, SubjectRef? attached = null) =>
            new(id, attached, position, offset, eligible, exposed);
    }
}
