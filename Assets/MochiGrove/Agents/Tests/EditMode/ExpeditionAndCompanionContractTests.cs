using System;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Contracts.Companions;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using NUnit.Framework;

namespace MochiGrove.Agents.Tests.EditMode
{
    public sealed class ExpeditionAndCompanionContractTests
    {
        [Test]
        public void LossRecordsDistinguishPhysicalEggAndRevision()
        {
            var egg = new Guid("3f455730-e87f-4af9-b637-af087b071c14");
            var other = new Guid("e28fc23e-83ff-4d68-af10-f4aa93d99bd4");
            var loss = new EggLost(egg, EggLoss.Broken, 32, 5);

            Assert.That(loss, Is.EqualTo(new EggLost(egg, EggLoss.Broken, 32, 5)));
            Assert.That(loss, Is.Not.EqualTo(new EggLost(egg, EggLoss.Broken, 32, 6)));
            Assert.That(loss, Is.Not.EqualTo(new EggLost(other, EggLoss.Broken, 32, 5)));
        }

        [Test]
        public void VacatingASeatRetainsTheDepartingRider()
        {
            var rider = new SubjectRef(SubjectKind.Agent, "rider", 1);
            var horse = new SubjectRef(SubjectKind.Agent, "horse", 4);
            var execution = new ActionExecutionId(rider, 13);
            var changed = new SeatChanged(execution, horse, "saddle", new AgentId("rider"), false, 48, 3);

            Assert.That(changed.Occupied, Is.False);
            Assert.That(changed.Rider, Is.EqualTo(new AgentId("rider")));
            Assert.That(changed.Horse, Is.EqualTo(horse));
        }

        [Test]
        public void KnowingTheRouteDoesNotCertifyTheGuardCount()
        {
            var partial = new PlanReading(true, true, false, false, true, 0.25f, 20f, 5f, 4f, 1, false);
            var complete = new PlanReading(true, true, false, false, true, 0.25f, 20f, 5f, 4f, 1, true);

            Assert.That(partial.KnownRoute, Is.True);
            Assert.That(partial.GuardContacts, Is.EqualTo(1));
            Assert.That(partial.GuardCountComplete, Is.False);
            Assert.That(partial, Is.Not.EqualTo(complete));
        }

        [Test]
        public void OptionalNoticePreservesTheOriginalAuthorAndObservationTick()
        {
            var author = new AgentId("scout");
            var notice = new CompanionNotice("notice", "arrival", "request", null, author, default, 4f, 21);
            var report = new AgentReport("report", author, null, null, null, 23, 60, notice);
            var legacy = new AgentReport("check-in", author, null, null, "checkpoint", 23, 60);

            Assert.That(legacy.Notice, Is.Null);
            Assert.That(report.Notice, Is.EqualTo(notice));
            Assert.That(report.OriginalObserver, Is.EqualTo(author));
            Assert.That(report.Notice.Value.ObservedTick, Is.EqualTo(21));
            Assert.That(report.CreatedTick, Is.EqualTo(23));
        }
    }
}
