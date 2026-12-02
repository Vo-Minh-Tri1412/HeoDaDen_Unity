using MochiGrove.Agents.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.Information
{
    public sealed class BodyEvidenceStoreTests
    {
        private static readonly AgentId Deceased = new("deceased");
        private static readonly AgentId Carrier = new("carrier");
        private static readonly AgentWorldPoint Site = new("region", Vector3.zero);
        private static readonly AgentWorldPoint Hidden = new("region", Vector3.right * 4);

        [Test]
        public void OneDeathKeepsItsBodyAndLootIdentityThroughCarryDropAndDestruction()
        {
            IBodyEvidenceStore store = new BodyEvidenceStore();
            var death = new CasualtyFact("death", Deceased, "unit", "area", "body", Site, 1);
            Assert.That(store.TryCreateBody(death, Body("body", Site, BodyDisposition.AtRest, 0)), Is.True);
            var replay = new CasualtyFact("death", Deceased, "unit", "area", "body-other", Site, 1);
            Assert.That(store.TryCreateBody(replay,
                Body("body-other", Site, BodyDisposition.AtRest, 0, loot: "loot-other")), Is.False);

            Assert.That(store.TryUpdateBody(Body("body", Site, BodyDisposition.Carried, 1, Carrier, "back"), 0), Is.True);
            Assert.That(store.TryUpdateBody(Body("body", Hidden, BodyDisposition.AtRest, 1), 0), Is.False);
            Assert.That(store.TryUpdateBody(Body("body", Hidden, BodyDisposition.AtRest, 2, loot: "replacement"), 1),
                Is.False);
            Assert.That(store.TryUpdateBody(Body("body", Hidden, BodyDisposition.AtRest, 2), 1), Is.True);
            Assert.That(store.TryUpdateBody(Body("body", Hidden, BodyDisposition.Destroyed, 3, material: "burned"), 2),
                Is.True);
            Assert.That(store.TryUpdateBody(Body("body", Site, BodyDisposition.AtRest, 4), 3), Is.False);
            Assert.That(store.TryGetBody("body", out var record), Is.True);
            Assert.That(record.Location.Position, Is.EqualTo(Hidden.Position));
            Assert.That(record.Disposition, Is.EqualTo(BodyDisposition.Destroyed));
            Assert.That(record.LootContainerId, Is.EqualTo("loot"));
            Assert.That(record.Revision, Is.EqualTo(3));
        }

        [Test]
        public void ASecondBodyCannotClaimTheSameOccupiedSocketOrLootContainer()
        {
            var initial = new BodyEvidenceStore();
            IBodyEvidenceStore store = initial;
            Assert.That(store.TryCreateBody(new CasualtyFact("d1", Deceased, "unit", "area", "b1", Site, 1),
                Body("b1", Site, BodyDisposition.AtRest, 0)), Is.True);
            var second = new CasualtyFact("d2", Deceased, "unit", "area", "b2", Site, 2);
            Assert.That(store.TryCreateBody(second, Body("b2", Site, BodyDisposition.AtRest, 0)), Is.False);
            Assert.That(store.TryCreateBody(second, Body("b2", Site, BodyDisposition.AtRest, 0, loot: "loot2")), Is.True);
            Assert.That(store.TryUpdateBody(Body("b1", Site, BodyDisposition.Carried, 1, Carrier, "back"), 0), Is.True);
            store = BodyEvidenceStore.Restore(initial.CaptureSnapshot());
            Assert.That(store.TryUpdateBody(Body("b2", Site, BodyDisposition.Carried, 1, Carrier, "back", "loot2"), 0),
                Is.False);
            Assert.That(store.TryGetBody("b2", out var record), Is.True);
            Assert.That(record.Disposition, Is.EqualTo(BodyDisposition.AtRest));
            Assert.That(record.Revision, Is.Zero);
        }

        private static BodyEvidence Body(string id, in AgentWorldPoint point, BodyDisposition disposition, long revision,
            AgentId carrier = default, string socket = null, string loot = "loot", string material = "intact") =>
            new(id, Deceased, point, Quaternion.identity, 50, material, loot, disposition, carrier, socket, revision);
    }
}
