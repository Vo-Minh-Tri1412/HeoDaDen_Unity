using System;
using System.Collections.Generic;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;
using MochiGrove.Gameplay.Runtime.Melee;
using NUnit.Framework;
using UnityEngine;
using static MochiGrove.Gameplay.Tests.EditMode.Melee.MeleeFixture;

namespace MochiGrove.Gameplay.Tests.EditMode.Melee
{
    public sealed class MeleeHitZonesTests
    {
        private GameObject rig;
        private Transform head, hand;
        private List<ContactRead> contacts;

        [SetUp]
        public void SetUp()
        {
            rig = new GameObject("Fixture rig");
            head = new GameObject("Fixture head").transform;
            hand = new GameObject("Fixture hand").transform;
            head.SetParent(rig.transform);
            hand.SetParent(rig.transform);
            hand.localPosition = Vector3.right;
            contacts = new List<ContactRead>();
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(rig);

        [Test]
        public void ContactUsesCurrentBonePoseAndRecordsThePartAndImpactPoint()
        {
            var zones = Bind(new MeleeHitZone("head", "fixture.part", "flesh", HumanBodyBones.Head,
                Vector3.right, .25f, 2));
            head.localRotation = Quaternion.Euler(0, 0, 90);

            Assert.That(Collect(zones, new Vector3(0, 1, -1), new Vector3(0, 1, 1)), Is.EqualTo(ContactQuery.Complete));
            var contact = contacts.Single();
            Assert.That(contact.Kind, Is.EqualTo(ContactKind.Part));
            Assert.That(contact.Recipient, Is.EqualTo(B));
            Assert.That(contact.PartId, Is.EqualTo("fixture.part"));
            Assert.That(contact.FeatureId, Is.EqualTo("head"));
            Assert.That(contact.Priority, Is.EqualTo(2));
            Assert.That(contact.TimeOfImpact, Is.EqualTo(MeleeRules.QuantizeTime(.3125)));
            Assert.That(contact.Point.y, Is.EqualTo(1).Within(.001f));
            Assert.That(contact.Point.z, Is.EqualTo(-.25f).Within(.001f));
            Assert.That(contact.Incoming, Is.EqualTo((0f, 0f, 1f)));
        }

        [TestCase(.375f, true)]
        [TestCase(.376f, false)]
        public void TangentCountsOnlyWhenTheStrikeReachesTheZone(float height, bool lands)
        {
            var zones = Bind(Zone("head", "fixture.part", HumanBodyBones.Head));
            Assert.That(Collect(zones, new Vector3(0, height, -1), new Vector3(0, height, 1)),
                Is.EqualTo(ContactQuery.Complete));
            Assert.That(contacts.Count, Is.EqualTo(lands ? 1 : 0));
        }

        [Test]
        public void InitialOverlapIsAtZeroAndOnlyAppearsInTheMatchingPartition()
        {
            var zones = Bind(Zone("head", "fixture.part", HumanBodyBones.Head));
            Assert.That(Collect(zones, Vector3.zero, Vector3.zero, 1, ushort.MaxValue), Is.EqualTo(ContactQuery.Complete));
            Assert.That(contacts, Is.Empty);

            Assert.That(Collect(zones, Vector3.zero, Vector3.zero, 0, 0), Is.EqualTo(ContactQuery.Complete));
            var contact = contacts.Single();
            Assert.That(contact.TimeOfImpact, Is.Zero);
            Assert.That(contact.Point.z, Is.EqualTo(-.25f));
        }

        [Test]
        public void MissingRegisteredBoneDiscardsOnlyThisRigsPartialContacts()
        {
            var zones = Bind(Zone("head", "fixture.part", HumanBodyBones.Head),
                Zone("hand", "fixture.uncovered", HumanBodyBones.LeftHand));
            UnityEngine.Object.DestroyImmediate(hand.gameObject);
            var existing = Contact(C);
            contacts.Add(existing);

            Assert.That(Collect(zones, Vector3.back, Vector3.forward), Is.EqualTo(ContactQuery.Indeterminate));
            Assert.That(contacts, Is.EqualTo(new[] { existing }));
        }

        [Test]
        public void BindingRejectsDuplicateFeaturesMissingBonesAndUnmappedAvatars()
        {
            var zone = Zone("head", "fixture.part", HumanBodyBones.Head);
            Assert.That(MeleeHitZones.TryBind(new[] { zone, zone }, ResolveBone, out _), Is.False);
            Assert.That(MeleeHitZones.TryBind(new[] { zone }, _ => null, out _), Is.False);
            Assert.That(MeleeHitZones.TryBindHumanoid(rig.AddComponent<Animator>(), new[] { zone }, out _), Is.False);
        }

        [TestCase(0, true, 2.5f, "metal", "head")]
        [TestCase(0, false, 10f, "flesh", "head")]
        [TestCase(1, true, 20f, "flesh", "hand")]
        public void PunchAppliesOneHitWithTheActualPartAndCoverageAngle(float lateral, bool front, float damage,
            string surface, string feature)
        {
            var zones = Bind(Zone("head", "fixture.part", HumanBodyBones.Head),
                new MeleeHitZone("head.other", "fixture.part", "flesh", HumanBodyBones.Head, Vector3.zero, .25f, 1),
                Zone("hand", "fixture.uncovered", HumanBodyBones.LeftHand));
            var side = new Vector3(lateral, 0, 0);
            var direction = front ? Vector3.back : Vector3.forward;
            Assert.That(zones.CollectContacts(B, "fixture.region", side - direction, side + direction, .125f,
                direction, 0, ushort.MaxValue, contacts), Is.EqualTo(ContactQuery.Complete));

            var f = new MeleeFixture();
            f.Add(A);
            f.Add(B);
            f.World.Actors[B].Coverage.Add((new Guid("00000000-0000-0000-0000-000000000001"), "outer", 2));
            f.World.Contacts[A] = contacts;
            Assert.That(f.Submit(A, 1, 0, "punch"), Is.EqualTo(MeleeAdmission.Accepted));
            f.Advance(0, 18);

            var hit = f.Hits.Single();
            Assert.That(hit.Contact.FeatureId, Is.EqualTo(feature));
            Assert.That(hit.Contact.SurfaceId, Is.EqualTo(surface));
            Assert.That(hit.Health.appliedHp, Is.EqualTo(damage));
            Assert.That(f.World.OwnerWrites, Is.EqualTo(1));
        }

        private static MeleeHitZone Zone(string feature, string part, HumanBodyBones bone) =>
            new(feature, part, "flesh", bone, Vector3.zero, .25f);

        private Transform ResolveBone(HumanBodyBones bone) => bone == HumanBodyBones.Head ? head : hand;

        private MeleeHitZones Bind(params MeleeHitZone[] zones)
        {
            Assert.That(MeleeHitZones.TryBind(zones, ResolveBone, out var result), Is.True);
            return result;
        }

        private ContactQuery Collect(MeleeHitZones zones, Vector3 start, Vector3 end,
            ushort from = 0, ushort to = ushort.MaxValue) =>
            zones.CollectContacts(B, "fixture.region", start, end, .125f, Vector3.forward * 2, from, to, contacts);
    }
}
