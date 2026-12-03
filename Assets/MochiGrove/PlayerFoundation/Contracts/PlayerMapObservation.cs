using System;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Contracts
{
    /// <summary>Player knowledge projects an observation with provenance and age for the map view.</summary>
    public readonly struct PlayerMapObservation
    {
        public string Id { get; }
        public string Name { get; }
        public Vector3 Position { get; }
        public string Detail { get; }
        public float Heading { get; }
        public bool HasHeading { get; }
        public double ObservedAt { get; }
        public string SourceId { get; }
        public float UncertaintyMeters { get; }
        public long? ObservedTick { get; }
        public long? ReceivedTick { get; }

        public PlayerMapObservation(string id, string name, Vector3 position, string detail, float heading,
            bool hasHeading, double observedAt)
            : this(id, name, position, detail, heading, hasHeading, observedAt, null, 0, null, null)
        {
        }

        public PlayerMapObservation(string id, string name, Vector3 position, string detail, float heading,
            bool hasHeading, double observedAt, string sourceId, float uncertaintyMeters,
            long? observedTick, long? receivedTick)
        {
            if (!float.IsFinite(uncertaintyMeters) || uncertaintyMeters < 0)
                throw new ArgumentOutOfRangeException(nameof(uncertaintyMeters));
            if (observedTick < 0)
                throw new ArgumentOutOfRangeException(nameof(observedTick));
            if (receivedTick < 0 || receivedTick < observedTick)
                throw new ArgumentOutOfRangeException(nameof(receivedTick));

            Id = id; Name = name; Position = position; Detail = detail;
            Heading = heading; HasHeading = hasHeading; ObservedAt = observedAt;
            SourceId = sourceId;
            UncertaintyMeters = uncertaintyMeters;
            ObservedTick = observedTick;
            ReceivedTick = receivedTick;
        }
    }
}
