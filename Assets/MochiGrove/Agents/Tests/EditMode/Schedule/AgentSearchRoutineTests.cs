using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.Schedule
{
    public sealed class AgentSearchRoutineTests
    {
        private static readonly AgentId Other = new("replacement");
        private static readonly AgentWorldPoint Center = new("region", Vector3.zero);

        // TODO(author) Fixture timings and staffing are representative, independent of route authoring.
        private static SearchRoutineProfile Profile() => new(30, 10, 2, 1, 3, 1, 18, 0.2f);

        [Test]
        public void SimultaneousApplicantsLeaveOneGuardAndNeverShareASite()
        {
            using var fixture = new RoutineFixture();
            var world = Bind(fixture);
            var search = new AgentSearchRoutine(fixture.Service, fixture.World, world, Profile());
            world.TravelSeconds[Other] = 0.5f;
            var order = Order("order", 1, Center);
            Assert.That(search.TryApplyOrder(Other, order, 1), Is.True);
            Assert.That(search.TryApplyOrder(RoutineFixture.Actor, order, 1), Is.True);

            search.Step(1);

            Assert.That(search.TryGetClaim(RoutineFixture.Actor, 1, out _), Is.False);
            Assert.That(search.TryGetClaim(Other, 1, out var first), Is.True);
            Assert.That(first.Site.SiteId, Is.EqualTo("a"));

            world.PostStaff = 3;
            fixture.World.Reading = (_, _) => RoutineTravelStatus.Moving;
            search.Step(2);
            Assert.That(search.TryGetClaim(RoutineFixture.Actor, 2, out var second), Is.True);
            Assert.That(second.Site.SiteId, Is.EqualTo("b"));

            world.PostStaff = 2;
            search.Step(3);
            Assert.That(search.TryGetClaim(RoutineFixture.Actor, 3, out _), Is.False);
            Assert.That(search.TryGetClaim(Other, 3, out _), Is.True);
        }

        [Test]
        public void AnUninformedGuardCannotTakeTheClaimAndInvalidPathIsSkipped()
        {
            using var fixture = new RoutineFixture();
            var world = Bind(fixture);
            world.Informed.Remove(Other);
            world.BlockedSites.Add("a");
            var search = new AgentSearchRoutine(fixture.Service, fixture.World, world, Profile());
            var order = Order("order", 1, Center);

            Assert.That(search.TryApplyOrder(Other, order, 1), Is.False);
            Assert.That(search.TryApplyOrder(RoutineFixture.Actor, order, 1), Is.True);
            search.Step(1);
            Assert.That(search.TryGetClaim(Other, 1, out _), Is.False);
            Assert.That(search.TryGetClaim(RoutineFixture.Actor, 1, out var claim), Is.True);
            Assert.That(claim.Site.SiteId, Is.EqualTo("b"));
        }

        [Test]
        public void CheckedEmptySitesAndInterruptedClaimResumeTheCurrentWatch()
        {
            using var fixture = new RoutineFixture();
            var world = Bind(fixture);
            var search = new AgentSearchRoutine(fixture.Service, fixture.World, world, Profile());
            var results = new List<SearchSiteResult>();
            search.SiteChecked += results.Add;
            fixture.Step(0, 11.9f);
            Assert.That(search.TryInvestigate(RoutineFixture.Actor, Clue("clue", 1, Center), 1), Is.True);
            search.Step(1);
            fixture.Step(2, 12.1f);
            Assert.That(fixture.Activity().IsInterrupted, Is.True);

            search.Step(2);

            Assert.That(results.Count, Is.EqualTo(1));
            Assert.That(results[0].Result, Is.EqualTo(SearchInspection.Empty));
            Assert.That(results[0].Claim.Site.SiteId, Is.EqualTo("a"));
            Assert.That(fixture.World.Facings, Does.Contain(Vector3.forward));
            Assert.That(search.TryGetClaim(RoutineFixture.Actor, 2, out _), Is.False);

            fixture.Step(3, 12.1f);
            search.Step(3);
            Assert.That(search.TryGetClaim(RoutineFixture.Actor, 3, out var next), Is.True);
            Assert.That(next.Site.SiteId, Is.EqualTo("b"));
            Assert.That(search.InterruptSearch(RoutineFixture.Actor), Is.True);
            fixture.Step(4, 12.2f);
            Assert.That(fixture.Activity().BlockId, Is.EqualTo("late"));
            Assert.That(fixture.Activity().IsInterrupted, Is.False);
        }

        [Test]
        public void NewerLocationOnlyReplansForRecipientsAndSameOrderCannotExtendSearch()
        {
            using var fixture = new RoutineFixture();
            var world = Bind(fixture);
            world.PostStaff = 3;
            fixture.World.Reading = (_, _) => RoutineTravelStatus.Moving;
            world.Sites.Add(new SearchSite("c", "new", new AgentWorldPoint("region", Vector3.right * 10), Vector3.forward));
            var search = new AgentSearchRoutine(fixture.Service, fixture.World, world, Profile());
            var original = Order("original", 1, Center);

            Assert.That(search.TryApplyOrder(RoutineFixture.Actor, original, 1), Is.True);
            Assert.That(search.TryApplyOrder(Other, original, 1), Is.True);
            search.Step(1);
            Assert.That(search.TryGetSearchFocus(RoutineFixture.Actor, 2, out _, out float radius), Is.True);
            Assert.That(radius, Is.EqualTo(2 + 1f / 60).Within(1e-5));

            var updated = Order("update", 3, new AgentWorldPoint("region", Vector3.right * 10));
            Assert.That(search.TryApplyOrder(Other, updated, 3), Is.True);
            search.Step(3);
            Assert.That(search.TryGetSearchFocus(RoutineFixture.Actor, 3, out var stillKnown, out _), Is.True);
            Assert.That(stillKnown, Is.EqualTo(Center));
            Assert.That(search.TryGetClaim(Other, 3, out _), Is.False);
            search.Step(4);
            Assert.That(search.TryGetClaim(Other, 4, out var redirected), Is.True);
            Assert.That(redirected.Site.SiteId, Is.EqualTo("c"));

            Assert.That(search.TryApplyOrder(Other, original, 30), Is.True);
            search.Step(31);
            Assert.That(search.TryGetSearchFocus(Other, 31, out _, out _), Is.False);
            Assert.That(search.CaptureSnapshot().Incidents[0].ExpiresTick, Is.EqualTo(31));
        }

        [Test]
        public void RestoreBindsOriginalTokenAndReplayingAnOrderDoesNotAcquireASecondClaim()
        {
            using var fixture = new RoutineFixture();
            var world = Bind(fixture);
            var search = new AgentSearchRoutine(fixture.Service, fixture.World, world, Profile());
            var order = Order("order", 1, Center);
            Assert.That(search.TryApplyOrder(RoutineFixture.Actor, order, 1), Is.True);
            search.Step(1);
            var section = search.CaptureSnapshot();
            var routineSection = fixture.Service.CaptureSnapshot();

            using var restored = new RoutineFixture();
            var loadedWorld = Bind(restored);
            var loaded = new AgentSearchRoutine(restored.Service, restored.World, loadedWorld, Profile());
            Assert.That(loaded.TryRestore(section), Is.False);
            Assert.That(restored.Service.TryRestore(routineSection), Is.True);
            Assert.That(loaded.TryRestore(section), Is.True);
            Assert.That(loaded.TryApplyOrder(RoutineFixture.Actor, order, 1), Is.True);
            Assert.That(loaded.TryGetClaim(RoutineFixture.Actor, 1, out var claim), Is.True);
            Assert.That(claim.ResumeToken, Is.EqualTo(section.Claims[0].ResumeToken));
            Assert.That(loaded.CaptureSnapshot().Claims.Count, Is.EqualTo(1));
        }

        private static SearchRoutineTestWorld Bind(RoutineFixture fixture)
        {
            var definition = fixture.Define(("early", 0, 12, "first", null, null, 0),
                ("late", 12, 24, "second", null, null, 0));
            fixture.Bind(definition);
            fixture.Bind(definition, actor: Other);
            var world = new SearchRoutineTestWorld();
            world.Available.UnionWith(new[] { RoutineFixture.Actor, Other });
            world.Informed.UnionWith(world.Available);
            world.Sites.Add(new SearchSite("b", "second", RoutineTestWorld.Second, Vector3.forward));
            world.Sites.Add(new SearchSite("a", "first", RoutineTestWorld.First, Vector3.forward));
            return world;
        }

        private static AgentEvidence Clue(string id, long tick, in AgentWorldPoint position) =>
            new(id, AgentEvidenceKind.IndirectClue, "fixture.sound", RoutineFixture.Actor, default,
                position, 2, StimulusChannel.Hearing, 1, tick, tick + 10);

        private static SearchOrder Order(string id, long tick, in AgentWorldPoint position) =>
            new(id, "incident", "node", "unit", "trigger", position, 2, tick, tick, tick);
    }
}
