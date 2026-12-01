using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MochiGrove.Gameplay.Runtime.WorldObjects
{
    // Session-owned scene instances. Prefabs supply capabilities; content owners supply IDs and save policy.
    public sealed class WorldObjectRegistry : IDisposable
    {
        private readonly Transform root;
        private readonly Dictionary<Guid, GameObject> objects = new();
        private bool disposed;

        public WorldObjectRegistry(Transform root)
        {
            this.root = root ? root : throw new ArgumentNullException(nameof(root));
        }

        public T Spawn<T>(Guid id, T prefab, Vector3 position, bool placed = true) where T : Component
        {
            if (disposed) throw new ObjectDisposedException(nameof(WorldObjectRegistry));
            if (id == Guid.Empty || !prefab || !root) throw new ArgumentException("Spawn requires an instance ID, prefab and live scene parent.");
            if (!objects.TryAdd(id, null)) throw new InvalidOperationException("Duplicate world object: " + id);
            T instance = null;
            try
            {
                instance = Object.Instantiate(prefab, position, Quaternion.identity, root);
                instance.gameObject.SetActive(placed);
                if (disposed) throw new ObjectDisposedException(nameof(WorldObjectRegistry));
                objects[id] = instance.gameObject;
                return instance;
            }
            catch
            {
                objects.Remove(id);
                if (instance) Object.Destroy(instance.gameObject);
                throw;
            }
        }

        // Suspending keeps the same component instances and their state until the next placement.
        public void SetPlacement(Guid id, Vector3? position)
        {
            if (!objects.TryGetValue(id, out var instance) || !instance)
                throw new InvalidOperationException("Unknown world object: " + id);
            if (position.HasValue) instance.transform.position = position.Value;
            if (instance.activeSelf != position.HasValue) instance.SetActive(position.HasValue);
        }

        public void Despawn(Guid id)
        {
            if (!objects.Remove(id, out var instance) || !instance) return;
            instance.SetActive(false);
            Object.Destroy(instance);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            var instances = new List<GameObject>(objects.Values);
            objects.Clear();
            foreach (var instance in instances)
                if (instance) { instance.SetActive(false); Object.Destroy(instance); }
        }
    }
}
