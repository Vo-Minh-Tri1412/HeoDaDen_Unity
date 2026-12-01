using UnityEngine;

namespace MochiGrove.PlayerFoundation.Contracts
{
    public readonly struct PlayerMapObservation
    {
        public string Id { get; }
        public string Name { get; }
        public Vector3 Position { get; }
        public string Detail { get; }
        public float Heading { get; }
        public bool HasHeading { get; }
        public double ObservedAt { get; }

        public PlayerMapObservation(string id, string name, Vector3 position, string detail, float heading,
            bool hasHeading, double observedAt)
        {
            Id = id; Name = name; Position = position; Detail = detail;
            Heading = heading; HasHeading = hasHeading; ObservedAt = observedAt;
        }
    }
}
