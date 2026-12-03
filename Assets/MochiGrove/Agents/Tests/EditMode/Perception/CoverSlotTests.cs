using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using NUnit.Framework;
using UnityEngine;
using static MochiGrove.Agents.Tests.EditMode.Perception.StealthPerceptionFixture;

namespace MochiGrove.Agents.Tests.EditMode.Perception
{
    public sealed class CoverSlotTests
    {
        [Test]
        public void ClosingDoorCancelsEntryWithoutChangingCustodyAndFreesLeaseForRetry()
        {
            var slot = new CoverSlot(new CoverSlotDefinition("fixture.slot", Vector2.one, 2, 80));
            var first = new ActionEffectKey(new ActionExecutionId(Guard, 1), "enter", 0, Target);
            var second = new ActionEffectKey(new ActionExecutionId(Civilian, 1), "enter", 0, Civilian);

            Assert.That(slot.TryReserve(first, Target, false, 0, 10, true, true, Vector2.one, 2, 80), Is.True);
            Assert.That(slot.TryReserve(second, Civilian, false, 1, 10, true, true, Vector2.one, 1, 60), Is.False);
            int commits = 0;
            Assert.That(slot.TryCommit(first, 2, false, true, () => ++commits > 0), Is.False);
            Assert.That(slot.Occupant, Is.Null);
            Assert.That(commits, Is.Zero);

            Assert.That(slot.TryReserve(second, Civilian, false, 3, 10, true, true, Vector2.one, 1, 81), Is.False);
            Assert.That(slot.TryReserve(second, Civilian, false, 3, 10, true, true, Vector2.one, 1, 60), Is.True);
            Assert.That(slot.TryCommit(second, 4, true, true, () => false), Is.False);
            Assert.That(slot.Occupant, Is.Null);
            Assert.That(slot.TryCommit(second, 5, true, true, () => ++commits > 0), Is.True);
            Assert.That(slot.TryCommit(second, 5, true, true, () => ++commits > 0), Is.False);
            Assert.That(slot.Occupant, Is.EqualTo(Civilian));
            Assert.That(commits, Is.EqualTo(1));
        }

        [Test]
        public void RestoredEntryMustRecheckDoorAndSupportBeforeCustodyCommit()
        {
            var definition = new CoverSlotDefinition("fixture.slot", Vector2.one, 2, 80);
            var slot = new CoverSlot(definition);
            var key = new ActionEffectKey(new ActionExecutionId(Guard, 1), "enter", 0, Target);
            Assert.That(slot.TryReserve(key, Target, false, 0, 10, true, true, Vector2.one, 2, 80), Is.True);

            var loaded = new CoverSlot(definition);
            Assert.That(loaded.TryRestore(slot.CaptureSnapshot(), 2), Is.True);
            Assert.That(loaded.TryCommit(key, 2, true, false, () => true), Is.False);
            Assert.That(loaded.Occupant, Is.Null);
            Assert.That(loaded.TryReserve(key, Target, false, 3, 10, true, true, Vector2.one, 2, 80), Is.True);
            Assert.That(loaded.Cancel(key), Is.True);
            Assert.That(loaded.TryCommit(key, 3, true, true, () => true), Is.False);
        }
    }
}
