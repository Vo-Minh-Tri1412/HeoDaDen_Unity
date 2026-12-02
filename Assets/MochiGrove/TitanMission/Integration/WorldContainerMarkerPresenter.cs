using System;
using System.Collections.Generic;
using MochiGrove.Inventory;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    /// <summary>
    /// Lightweight presenter showing a no-collider visual marker for every in-world container
    /// (ground piles, dropped backpack) tracked by <see cref="InventoryLedger"/>.
    /// </summary>
    internal sealed class WorldContainerMarkerPresenter : IDisposable
    {
        private readonly InventoryLedger ledger;
        private readonly TitanV004Field field;
        private readonly GameObject pilePrefab;
        private readonly GameObject backpackPrefab;
        private readonly Transform root;
        private readonly Dictionary<string, GameObject> markers = new(StringComparer.Ordinal);
        private readonly HashSet<string> activeIds = new(StringComparer.Ordinal);
        private readonly List<string> staleIds = new();
        private Material pileMaterial;
        private Material backpackMaterial;
        private bool disposed;

        internal WorldContainerMarkerPresenter(InventoryLedger ledger, TitanV004Field field,
            GameObject pilePrefab = null, GameObject backpackPrefab = null)
        {
            this.ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
            this.field = field;
            this.pilePrefab = pilePrefab;
            this.backpackPrefab = backpackPrefab;
            root = new GameObject("WorldContainerMarkers").transform;
            ledger.Changed += Refresh;
            Refresh();
        }

        internal void Refresh()
        {
            if (disposed) return;
            activeIds.Clear();
            foreach (var container in ledger.Containers)
            {
                var location = ledger.LocationOf(container);
                if (!location.InWorld) continue;
                activeIds.Add(container.Id);
                if (!markers.TryGetValue(container.Id, out var marker) || !marker)
                {
                    marker = CreateMarker(container);
                    markers[container.Id] = marker;
                }
                marker.transform.position = GroundedPosition(location.Position, container.Kind == InventoryKinds.Backpack);
            }

            staleIds.Clear();
            foreach (var pair in markers)
                if (!activeIds.Contains(pair.Key)) staleIds.Add(pair.Key);
            for (int i = 0; i < staleIds.Count; i++)
            {
                string id = staleIds[i];
                if (markers[id]) UnityEngine.Object.Destroy(markers[id]);
                markers.Remove(id);
            }
        }

        private GameObject CreateMarker(GridContainer container)
        {
            bool isBackpack = container.Kind == InventoryKinds.Backpack;
            GameObject prefab = isBackpack ? backpackPrefab : pilePrefab;
            GameObject instance;
            if (prefab != null)
            {
                instance = UnityEngine.Object.Instantiate(prefab, root);
                StripColliders(instance);
            }
            else
            {
                instance = GameObject.CreatePrimitive(isBackpack ? PrimitiveType.Cube : PrimitiveType.Cylinder);
                instance.transform.SetParent(root, false);
                StripColliders(instance);
                instance.transform.localScale = isBackpack ? new Vector3(0.46f, 0.56f, 0.30f) : new Vector3(0.42f, 0.16f, 0.42f);
                if (instance.TryGetComponent<Renderer>(out var renderer))
                    renderer.sharedMaterial = isBackpack ? GetBackpackMaterial() : GetPileMaterial();
            }
            instance.name = $"ContainerMarker_{container.Kind}_{container.Id}";
            return instance;
        }

        private Vector3 GroundedPosition(Vector3 position, bool isBackpack)
        {
            float lift = isBackpack ? 0.28f : 0.16f;
            if (field != null && field.TrySurface(position, out var ground))
                return ground.point + Vector3.up * lift;
            return position + Vector3.up * lift;
        }

        private static void StripColliders(GameObject go)
        {
            foreach (var col in go.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.Destroy(col);
        }

        private Material GetPileMaterial()
        {
            if (pileMaterial) return pileMaterial;
            pileMaterial = CreateMarkerMaterial(new Color(0.76f, 0.62f, 0.42f, 1f));
            return pileMaterial;
        }

        private Material GetBackpackMaterial()
        {
            if (backpackMaterial) return backpackMaterial;
            backpackMaterial = CreateMarkerMaterial(new Color(0.46f, 0.28f, 0.16f, 1f));
            return backpackMaterial;
        }

        private static Material CreateMarkerMaterial(Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;
            return mat;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            ledger.Changed -= Refresh;
            foreach (var marker in markers.Values)
                if (marker) UnityEngine.Object.Destroy(marker);
            markers.Clear();
            if (root) UnityEngine.Object.Destroy(root.gameObject);
            if (pileMaterial) UnityEngine.Object.Destroy(pileMaterial);
            if (backpackMaterial) UnityEngine.Object.Destroy(backpackMaterial);
            pileMaterial = null;
            backpackMaterial = null;
        }
    }
}
