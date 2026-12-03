using System;
using MochiGrove.PlayerFoundation.Contracts;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Tests.EditMode
{
    public sealed class PlayerMapObservationContractTests
    {
        [Test]
        public void LegacyMapObservationKeepsItsTimeWithoutInventingProvenance()
        {
            var observation = new PlayerMapObservation("obs", "Scout", Vector3.zero, "Here", 0f, false, 9.5);

            Assert.That(observation.ObservedAt, Is.EqualTo(9.5));
            Assert.That(observation.SourceId, Is.Null);
            Assert.That(observation.ObservedTick, Is.Null);
            Assert.That(observation.ReceivedTick, Is.Null);
        }

        [Test]
        public void ReceivedObservationRetainsDistinctSourceAndArrivalTicks()
        {
            var observation = new PlayerMapObservation("obs", "Scout", Vector3.zero, "Here", 0f, false, 9.5,
                "scout", 3.5f, 20L, 30L);

            Assert.That(observation.SourceId, Is.EqualTo("scout"));
            Assert.That(observation.UncertaintyMeters, Is.EqualTo(3.5f));
            Assert.That(observation.ObservedTick, Is.EqualTo(20L));
            Assert.That(observation.ReceivedTick, Is.EqualTo(30L));
        }

        [Test]
        public void RejectsNonFiniteUncertaintyAndReversedReceiptTime()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PlayerMapObservation(
                "obs", "Scout", Vector3.zero, "Here", 0f, false, 9.5, "scout", float.NaN, 20L, 30L));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PlayerMapObservation(
                "obs", "Scout", Vector3.zero, "Here", 0f, false, 9.5, "scout", 3.5f, 30L, 20L));
        }
    }
}
