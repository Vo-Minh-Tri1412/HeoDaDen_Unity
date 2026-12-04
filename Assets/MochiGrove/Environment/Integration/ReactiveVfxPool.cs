using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    /// <summary>Bounded pool for state VFX instances, preventing GC churn across dense reactive areas.</summary>
    public sealed class ReactiveVfxPool
    {
        private struct ActiveEntry
        {
            public GameObject Prefab;
            public GameObject Instance;
            public float ExpiresAt;
            public bool Persistent;
        }

        private readonly Transform poolRoot;
        private readonly Dictionary<GameObject, Queue<GameObject>> inactive = new();
        private readonly List<ActiveEntry> active = new();
        private readonly Dictionary<GameObject, GameObject> instanceToPrefab = new();
        private int maxActive;

        public int ActiveCount => active.Count;

        public ReactiveVfxPool(Transform owner, int maxActiveInstances = 64)
        {
            var container = new GameObject("Reactive VFX Pool");
            if (owner) container.transform.SetParent(owner, false);
            poolRoot = container.transform;
            maxActive = Mathf.Max(8, maxActiveInstances);
        }

        public void SetCapacity(int maxActiveInstances) => maxActive = Mathf.Max(8, maxActiveInstances);

        public GameObject Rent(GameObject prefab, Transform parent, Vector3 worldPosition, Quaternion rotation,
            Vector3 scale, float autoReleaseSeconds = 0f)
        {
            if (!prefab) return null;
            if (active.Count >= maxActive) RecycleOne();

            GameObject instance = null;
            if (inactive.TryGetValue(prefab, out var queue))
            {
                while (queue.Count > 0 && !instance) instance = queue.Dequeue();
            }
            if (!instance)
            {
                instance = Object.Instantiate(prefab);
                foreach (var light in instance.GetComponentsInChildren<Light>(true))
                {
                    light.shadows = LightShadows.None;
                    light.renderMode = LightRenderMode.Auto;
                }
            }

            instanceToPrefab[instance] = prefab;
            var t = instance.transform;
            t.SetParent(parent ? parent : poolRoot, false);
            t.SetPositionAndRotation(worldPosition, rotation);
            t.localScale = scale.sqrMagnitude > 0.0001f ? scale : Vector3.one;
            instance.SetActive(true);
            foreach (var ps in instance.GetComponentsInChildren<ParticleSystem>(true))
            {
                ps.Clear(true);
                ps.Play(true);
            }

            bool persistent = autoReleaseSeconds <= 0f;
            active.Add(new ActiveEntry
            {
                Prefab = prefab,
                Instance = instance,
                Persistent = persistent,
                ExpiresAt = persistent ? float.PositiveInfinity : Time.time + autoReleaseSeconds
            });
            return instance;
        }

        public void Return(GameObject instance)
        {
            if (!instance) return;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (active[i].Instance == instance)
                {
                    active.RemoveAt(i);
                    break;
                }
            }
            foreach (var ps in instance.GetComponentsInChildren<ParticleSystem>(true))
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            instance.SetActive(false);
            // Returning during the anchor's OnDisable must leave its hierarchy alone.
            // A later Rent reparents the inactive instance after the anchor finishes unloading.
            if (instanceToPrefab.Remove(instance, out var prefab) && prefab)
            {
                if (!inactive.TryGetValue(prefab, out var queue))
                {
                    queue = new Queue<GameObject>();
                    inactive.Add(prefab, queue);
                }
                queue.Enqueue(instance);
            }
            else
            {
                DestroySafe(instance);
            }
        }

        public void Step()
        {
            float now = Time.time;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var entry = active[i];
                if (!entry.Instance)
                {
                    instanceToPrefab.Remove(entry.Instance);
                    active.RemoveAt(i);
                    continue;
                }
                if (!entry.Persistent && now >= entry.ExpiresAt)
                    Return(entry.Instance);
            }
        }

        private void RecycleOne()
        {
            int victim = -1;
            for (int i = 0; i < active.Count; i++)
            {
                if (!active[i].Persistent) { victim = i; break; }
            }
            if (victim < 0 && active.Count > 0) victim = 0;
            if (victim >= 0 && active[victim].Instance) Return(active[victim].Instance);
            else if (victim >= 0) active.RemoveAt(victim);
        }

        public void Dispose()
        {
            for (int i = active.Count - 1; i >= 0; i--)
                if (active[i].Instance) DestroySafe(active[i].Instance);
            active.Clear();
            foreach (var queue in inactive.Values)
            {
                while (queue.Count > 0)
                {
                    var obj = queue.Dequeue();
                    if (obj) DestroySafe(obj);
                }
            }
            inactive.Clear();
            instanceToPrefab.Clear();
            if (poolRoot) DestroySafe(poolRoot.gameObject);
        }

        private static void DestroySafe(Object target)
        {
            if (Application.isPlaying) Object.Destroy(target);
            else Object.DestroyImmediate(target);
        }
    }
}
