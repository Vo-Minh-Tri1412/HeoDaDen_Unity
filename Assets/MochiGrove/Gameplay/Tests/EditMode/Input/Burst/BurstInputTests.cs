using System.Collections.Generic;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Input.Burst;
using NUnit.Framework;

namespace MochiGrove.Gameplay.Tests.EditMode.Input.Burst
{
    public sealed class BurstInputTests
    {
        private BurstInputArbiter arbiter;
        private List<BurstInputIntent> output;

        [SetUp]
        public void Reset()
        {
            arbiter = new BurstInputArbiter(100);
            output = new List<BurstInputIntent>();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void EitherOrderAtExactly100MillisecondsConsumesBothMaps(bool qFirst)
        {
            Step(10, q: qFirst, e: !qFirst, qDown: qFirst, eDown: !qFirst);
            Assert.That(output, Is.Empty);
            Step(110, q: true, e: true, qDown: !qFirst, eDown: qFirst, element: "new-slot");
            Step(120, q: true, e: true);
            Step(130, q: true, qDown: true, qUp: true);
            Step(140, qUp: true);
            AssertCommands(BurstInputCommand.Burst);
            Assert.That(output[0].ElementId, Is.EqualTo("new-slot"));
        }

        [Test]
        public void ShiftCanAlreadyBeHeldAndBothEdgesCanArriveTogether()
        {
            Step(0);
            Step(1000, q: true, e: true, qDown: true, eDown: true);
            AssertCommands(BurstInputCommand.Burst);
        }

        [Test]
        public void TimedOutPrefixReleasesTheOriginalDrawInOrder()
        {
            Step(10, q: true, qDown: true);
            Step(111, q: true, e: true, eDown: true);
            Assert.That(output[0].EdgeTimeMicroseconds, Is.EqualTo(10000));
            Step(120, qUp: true);
            AssertCommands(BurstInputCommand.DrawPressed, BurstInputCommand.Interact, BurstInputCommand.DrawReleased);
        }

        [Test]
        public void ReleasingQBeforeTheSecondEdgePreservesOneDrawPressAndRelease()
        {
            Step(10, q: true, qDown: true);
            Step(20, qUp: true);
            AssertCommands(BurstInputCommand.DrawPressed, BurstInputCommand.DrawReleased);
        }

        [Test]
        public void NoModifierDeliversSingleInputsImmediately()
        {
            Step(10, shift: false, q: true, qDown: true);
            Step(20, shift: false, eDown: true, qUp: true);
            AssertCommands(BurstInputCommand.DrawPressed, BurstInputCommand.DrawReleased, BurstInputCommand.Interact);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ContextOrBindingRevisionCancelsPrefixUntilFreshEdges(bool rebind)
        {
            Step(4, q: true, qDown: true);
            Step(5, q: true, e: true, eDown: true, enabled: rebind, revision: rebind ? 1 : 0);
            Step(6, q: true, e: true, revision: rebind ? 1 : 0);
            Step(7, qUp: true, revision: rebind ? 1 : 0);
            Assert.That(output, Is.Empty);
            Step(8, q: true, e: true, qDown: true, eDown: true, revision: rebind ? 1 : 0);
            AssertCommands(BurstInputCommand.Burst);
        }

        [Test]
        public void DedicatedBindingUsesSameIntentAndDoesNotLeakInteract()
        {
            Step(10, shift: false, e: true, eDown: true, dedicate: true, dedicatedDown: true);
            Step(11, shift: false, e: true, dedicate: true);
            AssertCommands(BurstInputCommand.Burst);
        }

        private void Step(long ms, bool shift = true, bool q = false, bool e = false, bool qDown = false,
            bool qUp = false, bool eDown = false, bool enabled = true, int revision = 0, string element = "fixture",
            bool dedicate = false, bool dedicatedDown = false)
        {
            arbiter.Step(new BurstInputFrame(ms * 1000, revision, element, enabled, shift, q, e, qDown,
                qUp, eDown, dedicate, dedicatedDown), output);
        }

        private void AssertCommands(params BurstInputCommand[] expected) =>
            Assert.That(output.Select(intent => intent.Command), Is.EqualTo(expected));
    }
}
