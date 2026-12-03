using System.Collections.Generic;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Movement;
using MochiGrove.Gameplay.Runtime.Movement;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Gameplay.Tests.EditMode.Movement
{
    public sealed class FixedGaitTests
    {
        [Test]
        public void BatchingDistanceProducesSameOrderedContacts()
        {
            Assert.That(Contacts(.25, 12), Is.EqualTo(Contacts(1.5, 2)));
            Assert.That(Contacts(3, 1), Is.EqualTo(new[] { 0L, 1L, 2L }));
        }

        [Test]
        public void UnsupportedTravelDoesNotAccumulateAndIdSurvivesGaitRestart()
        {
            var subject = new SubjectRef(SubjectKind.Agent, "rider", 1);
            var stream = new LocomotionStream(subject, 1);
            var contacts = new List<GroundContact>();
            stream.GroundContactCommitted += contacts.Add;
            var clock = new GaitClock();
            clock.Advance(false, 10, out long first, out long last);
            Assert.That(last, Is.LessThan(first));
            Assert.That(stream.Publish(1, "crouch-sneak", "air", Vector3.zero, false, 0), Is.True);
            Assert.That(stream.CommitContact(1, "field", "left-foot", "dirt", Vector3.zero), Is.False);

            Assert.That(stream.Publish(2, "crouch-sneak", "walk", Vector3.forward, true, .25f), Is.True);
            Assert.That(stream.CommitContact(2, "field", "left-foot", "grass", Vector3.zero), Is.True);
            Assert.That(stream.Publish(2, "stand", "run", Vector3.zero, true, 0), Is.False);
            Assert.That(stream.TryRead(subject, 2, out var read), Is.True);
            Assert.That(read.StanceId, Is.EqualTo("crouch-sneak"));
            Assert.That(stream.Publish(3, "mounted", "trot", Vector3.forward, true, .75f), Is.True);
            Assert.That(stream.CommitContact(3, "field", "right-front-hoof", "stone", Vector3.zero), Is.True);
            Assert.That(contacts.Select(x => x.Key.Ordinal), Is.EqualTo(new[] { 1, 2 }));
            Assert.That(contacts.Select(x => x.PartId), Is.EqualTo(new[] { "left-foot", "right-front-hoof" }));
        }

        private static List<long> Contacts(double distance, int count)
        {
            var clock = new GaitClock();
            var contacts = new List<long>();
            for (int i = 0; i < count; i++)
            {
                clock.Advance(true, distance, out long first, out long last);
                for (long index = first; index <= last; index++) contacts.Add(index);
            }
            return contacts;
        }
    }
}
