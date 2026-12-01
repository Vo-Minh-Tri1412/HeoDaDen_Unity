using System;
using System.Collections.Generic;
using MochiGrove.Environment.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MochiGrove.Environment.Integration
{
    internal sealed class DynamicMatterPool : IDisposable
    {
        private const int MaxEarthMounds = 48;
        private const int MaxWaterPools = 24;
        private readonly EnvironmentWorldHost host;
        private readonly Transform root;
        private readonly List<GameObject> earthMounds = new();
        private readonly List<GameObject> waterPools = new();
        private bool disposed;

        internal DynamicMatterPool(EnvironmentWorldHost host)
        {
            this.host = host;
            var container = new GameObject("Dynamic elemental matter");
            container.transform.SetParent(host.transform, false);
            root = container.transform;
        }

        internal bool HasEarthNear(Vector3 point, float minSpacing) => HasEntryNear(earthMounds, point, minSpacing);
        internal bool HasWaterNear(Vector3 point, float minSpacing) => HasEntryNear(waterPools, point, minSpacing);

        internal MatterVolume SpawnEarthMound(Vector3 groundPoint, Quaternion yaw, Vector3 size,
            EnvironmentalMaterialDefinition material, Material visualMaterial)
        {
            if (disposed || !material) return null;
            if (earthMounds.Count >= MaxEarthMounds) RecycleOldest(earthMounds, isWater: false);

            var mound = new GameObject("Earth mound");
            mound.SetActive(false);
            mound.layer = 2;
            mound.transform.SetParent(root, false);
            mound.transform.SetPositionAndRotation(groundPoint, yaw);

            var trigger = mound.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = Vector3.up * (size.y * .5f);
            trigger.size = new Vector3(size.x * 1.15f, size.y + .35f, size.z * 1.15f);

            var bodyObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bodyObj.name = "Earth surface";
            bodyObj.layer = 0; // Solid blocker & terrain cover for LOS/navigation.
            bodyObj.transform.SetParent(mound.transform, false);
            bodyObj.transform.localPosition = Vector3.up * (size.y * .5f);
            bodyObj.transform.localScale = size;
            if (visualMaterial) bodyObj.GetComponent<Renderer>().sharedMaterial = visualMaterial;
            var solidCollider = bodyObj.GetComponent<BoxCollider>();

            var volume = mound.AddComponent<MatterVolume>();
            volume.ConfigureRuntime(material, bodyObj.transform, isSolid: true, solidCollider, maxCapacity: 1.5f, initialAmount: .75f);
            mound.SetActive(true);
            Physics.SyncTransforms();
            earthMounds.Add(mound);
            return volume;
        }

        internal ThermalSupportTile SpawnWaterPool(Vector3 groundPoint, Vector3 size,
            EnvironmentalMaterialDefinition material, Material waterVisual, Material iceVisual)
        {
            if (disposed || !material) return null;
            if (waterPools.Count >= MaxWaterPools) RecycleOldest(waterPools, isWater: true);

            var pool = new GameObject("Water pool");
            pool.SetActive(false);
            pool.layer = 0; // Walkable & solid when frozen.
            pool.transform.SetParent(root, false);
            pool.transform.position = groundPoint;

            var iceDeck = pool.AddComponent<BoxCollider>();
            iceDeck.center = Vector3.up * .08f;
            iceDeck.size = new Vector3(size.x, .14f, size.z);
            iceDeck.enabled = false;

            var waterBody = pool.AddComponent<EnvironmentBody>();
            waterBody.ConfigureRuntime(Guid.NewGuid(), material, iceDeck,
                celsius: .2, liquidFraction: 1,
                boxCenter: Vector3.up * .18f, boxSize: new Vector3(size.x, .24f, size.z));

            var waterMesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            waterMesh.name = "Water surface";
            waterMesh.layer = 2;
            Object.DestroyImmediate(waterMesh.GetComponent<Collider>());
            waterMesh.transform.SetParent(pool.transform, false);
            waterMesh.transform.localPosition = Vector3.up * .03f;
            waterMesh.transform.localScale = new Vector3(size.x, .03f, size.z);
            if (waterVisual) waterMesh.GetComponent<Renderer>().sharedMaterial = waterVisual;

            var iceObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            iceObj.name = "Frozen surface";
            iceObj.layer = 2;
            Object.DestroyImmediate(iceObj.GetComponent<Collider>());
            iceObj.transform.SetParent(pool.transform, false);
            iceObj.transform.localPosition = Vector3.up * .08f;
            iceObj.transform.localScale = new Vector3(size.x, .14f, size.z);
            var iceRenderer = iceObj.GetComponent<MeshRenderer>();
            if (iceVisual) iceRenderer.sharedMaterial = iceVisual;
            iceRenderer.enabled = false;

            var tile = pool.AddComponent<ThermalSupportTile>();
            tile.ConfigureRuntime(waterBody, iceDeck, iceRenderer, .85f);

            pool.SetActive(true);
            Physics.SyncTransforms();
            host.RegisterPhaseSurface(tile);
            waterPools.Add(pool);
            return tile;
        }

        private static bool HasEntryNear(List<GameObject> entries, Vector3 point, float minSpacing)
        {
            float sqr = minSpacing * minSpacing;
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                var entry = entries[i];
                if (!entry)
                {
                    entries.RemoveAt(i);
                    continue;
                }
                Vector3 delta = entry.transform.position - point;
                delta.y = 0;
                if (delta.sqrMagnitude < sqr) return true;
            }
            return false;
        }

        private void RecycleOldest(List<GameObject> entries, bool isWater)
        {
            var oldest = entries[0];
            entries.RemoveAt(0);
            if (!oldest) return;
            if (isWater && oldest.TryGetComponent<ThermalSupportTile>(out var tile))
                host.UnregisterPhaseSurface(tile);
            oldest.SetActive(false);
            Object.Destroy(oldest);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (var pool in waterPools)
            {
                if (!pool) continue;
                if (pool.TryGetComponent<ThermalSupportTile>(out var tile))
                    host.UnregisterPhaseSurface(tile);
                pool.SetActive(false);
                Object.Destroy(pool);
            }
            waterPools.Clear();
            foreach (var mound in earthMounds)
            {
                if (!mound) continue;
                mound.SetActive(false);
                Object.Destroy(mound);
            }
            earthMounds.Clear();
            if (root) Object.Destroy(root.gameObject);
        }
    }
}
