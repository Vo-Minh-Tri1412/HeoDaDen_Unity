using UnityEngine;

namespace MochiGrove.PlayerFoundation.Contracts
{
    public readonly struct PlayerMapPoint
    {
        public string Id { get; }
        public string Name { get; }
        public string Category { get; }
        public Vector3 Position { get; }

        public PlayerMapPoint(string id, string name, string category, Vector3 position)
        { Id = id; Name = name; Category = category; Position = position; }
    }
}
