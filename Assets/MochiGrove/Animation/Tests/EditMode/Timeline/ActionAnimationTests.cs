using System.Collections.Generic;
using System.Linq;
using MochiGrove.Animation.Runtime.Contracts;
using MochiGrove.Animation.Runtime.Timeline;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using NUnit.Framework;

namespace MochiGrove.Animation.Tests.EditMode.Timeline
{
    public sealed class ActionAnimationTests
    {
        private readonly SubjectRef driver = new(SubjectKind.Agent, "driver", 0);
        private readonly SubjectRef partner = new(SubjectKind.Agent, "partner", 0);
        private readonly AnimationRigIdentity human = new("human", "biped", "humanoid");
        private readonly AnimationRigIdentity other = new("other", "biped", "humanoid");
        private readonly AnimationRigIdentity horse = new("horse", "quadruped", "horse-generation-1");
        private readonly List<AnimationFact> facts = new();
        private ActionExecutionId Execution => new(driver, 1);

        [SetUp]
        public void ClearFacts() => facts.Clear();

        [Test]
        public void SameTickAnchorsAreKeptInOrderAcrossUnrenderedPhases()
        {
            var timeline = Create();
            Assert.That(Bind(timeline), Is.EqualTo(BindResult.Bound));
            Assert.That(timeline.Sync(new AnimationPhaseRead(Execution, 1, VisualPhase.Entry, "entry", 0, 0, 5)), Is.True);
            Assert.That(timeline.Sync(new AnimationPhaseRead(Execution, 2, VisualPhase.Execute, "active", 5, 5, 10)), Is.True);
            Assert.That(timeline.Mark(new AnimationAnchorRead(Execution, 3, "open", 5)), Is.True);
            Assert.That(timeline.Mark(new AnimationAnchorRead(Execution, 4, "contact", 5)), Is.True);
            Assert.That(timeline.Mark(new AnimationAnchorRead(Execution, 4, "contact", 5)), Is.False);
            Assert.That(timeline.Sync(new AnimationPhaseRead(Execution, 5, VisualPhase.Recovery, "recovery", 5, 5, 8)), Is.True);
            timeline.Advance(8, false, facts);
            Assert.That(facts.Select(f => f.SourceSequence), Is.EqualTo(new[] { 1, 2, 3, 4, 5 }));
            Assert.That(facts[3].SegmentId, Is.EqualTo("active"));
            Assert.That(timeline.TrySample(driver, 90, out var track), Is.True);
            Assert.That(track.ClipSeconds, Is.EqualTo(2.0));
            Assert.That(Bind(timeline), Is.EqualTo(BindResult.AlreadyBound));
        }

        [Test]
        public void RestoreSamplesSavedSliceAndNeverReplaysPreviousCuesOrAnchors()
        {
            var timeline = Create();
            Assert.That(Bind(timeline, 27, BindMode.Restore), Is.EqualTo(BindResult.Bound));
            Assert.That(timeline.Sync(new AnimationPhaseRead(Execution, 6, VisualPhase.Execute, "active", 27, 2, null)), Is.True);
            timeline.SetCueDemand(driver, true, 27);
            timeline.Advance(27, true, facts);
            Assert.That(facts, Is.Empty);
            Assert.That(timeline.Mark(new AnimationAnchorRead(Execution, 6, "contact", 27)), Is.False);
            Assert.That(timeline.TrySample(driver, 27, out var track), Is.True);
            Assert.That(track.ClipSeconds, Is.EqualTo(.75).Within(.00001));
            Assert.That(timeline.Mark(new AnimationAnchorRead(Execution, 7, "contact", 29)), Is.True);
            timeline.Advance(38, true, facts);
            Assert.That(facts.Select(f => f.MarkerId), Is.EqualTo(new[] { "contact", "cue-a", "cue-b" }));
            Assert.That(facts[1].Occurrence, Is.EqualTo(3L));
        }

        [Test]
        public void DetailPromotionSkipsOldLoopsAndEmitsEachFutureCrossing()
        {
            var timeline = Create();
            timeline.SetCueDemand(driver, true, 0);
            Bind(timeline);
            timeline.Sync(new AnimationPhaseRead(Execution, 1, VisualPhase.Execute, "active", 0, 0, null));
            timeline.Advance(6, true, facts);
            Assert.That(facts.Select(f => f.MarkerId), Is.EqualTo(new[] { null, "cue-a", "cue-b" }));
            facts.Clear();
            timeline.SetCueDemand(driver, false, 7);
            timeline.Advance(46, true, facts);
            Assert.That(facts, Is.Empty);
            timeline.SetCueDemand(driver, true, 46);
            timeline.Advance(66, true, facts);
            Assert.That(facts.Select(f => f.Tick), Is.EqualTo(new[] { 55L, 55L, 65L, 65L }));
            Assert.That(facts.Select(f => f.Occurrence), Is.EqualTo(new[] { 5L, 5L, 6L, 6L }));
        }

        [Test]
        public void MissingBindingKeepsOwnerFactsAndIncompatibleGenericCannotRetarget()
        {
            var timeline = Create();
            Assert.That(Bind(timeline, rig: horse.ProfileId), Is.EqualTo(BindResult.NoVisualBinding));
            Assert.That(timeline.Sync(new AnimationPhaseRead(Execution, 1, VisualPhase.Execute, "active", 0, 0, 1)), Is.True);
            Assert.That(timeline.Mark(new AnimationAnchorRead(Execution, 2, "contact", 0)), Is.True);
            Assert.That(timeline.TrySample(driver, 0, out _), Is.False);
            timeline.Advance(1, false, facts);
            Assert.That(facts.Select(f => f.Kind), Is.EqualTo(new[] { FactKind.Phase, FactKind.OwnerMarker }));
        }

        [Test]
        public void ExactVariantWinsAndRecycledRoleRejectsOldExecutionWithoutReusingPartnerLease()
        {
            var timeline = Create();
            Bind(timeline);
            timeline.Sync(new AnimationPhaseRead(Execution, 1, VisualPhase.Execute, "active", 0, 0, 10));
            Assert.That(timeline.TrySample(driver, 0, out var track), Is.True);
            Assert.That(track.ClipId, Is.EqualTo("exact"));
            var next = new SubjectRef(SubjectKind.Agent, driver.InstanceId, 1);
            Assert.That(timeline.Register(next), Is.True);
            Assert.That(timeline.Mark(new AnimationAnchorRead(Execution, 2, "contact", 1)), Is.False);
            Assert.That(timeline.Register(driver), Is.False);
            Assert.That(Bind(timeline), Is.EqualTo(BindResult.Rejected));
            var id = new ActionExecutionId(next, 1);
            var pair = new AnimationRequest("pair", id, new AnimationRoleRead(next, human.ProfileId),
                new AnimationRoleRead(partner, horse.ProfileId), 1, BindMode.Live);
            Assert.That(timeline.Bind(pair), Is.EqualTo(BindResult.Bound));
            Assert.That(timeline.Sync(new AnimationPhaseRead(id, 1, VisualPhase.Execute, "active", 1, 1, null)), Is.True);
            Assert.That(timeline.TrySample(partner, 1, out track), Is.True);
            Assert.That(track.ClipId, Is.EqualTo("horse-loop"));
            Assert.That(timeline.Sync(new AnimationPhaseRead(id, 2, VisualPhase.Finished, null, 3, 3, 3)), Is.True);
            Assert.That(timeline.TrySample(partner, 3, out _), Is.False);
            Assert.That(timeline.Bind(pair), Is.EqualTo(BindResult.Rejected));
        }

        private BindResult Bind(ActionAnimation timeline, long tick = 0, BindMode mode = BindMode.Live, string rig = "human") =>
            timeline.Bind(new AnimationRequest("punch", Execution, new AnimationRoleRead(driver, rig), null, tick, mode));

        private ActionAnimation Create()
        {
            AnimationVariant Variant(string clip, bool exact) => new(human, null, exact,
                new AnimationSegment("entry", VisualPhase.Entry, new ClipSlice(clip, 0, .5)),
                new AnimationSegment("active", VisualPhase.Execute, new ClipSlice(clip, .5, 1, 10)),
                new AnimationSegment("recovery", VisualPhase.Recovery, new ClipSlice(clip, 1, 2)));
            var punch = new AnimationActionDefinition("punch", new[] { Variant("fallback", false), Variant("exact", true) },
                new AnimationMarker("open", "active", MarkerKind.HitOpen),
                new AnimationMarker("contact", "active", MarkerKind.Contact),
                new AnimationMarker("cue-a", "active", MarkerKind.Noise, false, .5),
                new AnimationMarker("cue-b", "active", MarkerKind.Footstep, false, .5));
            var pair = new AnimationActionDefinition("pair", new[]
            {
                new AnimationVariant(human, horse, true,
                    new AnimationSegment("active", VisualPhase.Execute, new ClipSlice("rider", 0, 1, 10),
                        new ClipSlice("horse-loop", 0, 1, 10)))
            });
            var timeline = new ActionAnimation(new[] { punch, pair }, new[] { human, other, horse });
            timeline.Register(driver);
            timeline.Register(partner);
            return timeline;
        }
    }
}
