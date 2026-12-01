using System;
using MochiGrove.Environment.Runtime;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    [DisallowMultipleComponent]
    public sealed class MatterVolume : MonoBehaviour
    {
        [SerializeField] private EnvironmentalMaterialDefinition material;
        [SerializeField] private Transform surface;
        [SerializeField, Min(.01f)] private float capacity = 1;
        [SerializeField, Min(0)] private float amount;
        [SerializeField] private bool solid;
        [SerializeField] private BoxCollider solidSurface;
        private Vector3 fullScale, basePosition;

        private bool initialized;

        public float Amount => amount;
        public float Capacity => capacity;
        public EnvironmentalMaterialDefinition Material => material;

        private void Awake()
        {
            if (material && surface) InitializeState();
        }

        public void ConfigureRuntime(EnvironmentalMaterialDefinition definition, Transform visualSurface,
            bool isSolid, BoxCollider collider, float maxCapacity, float initialAmount)
        {
            material = definition;
            surface = visualSurface;
            solid = isSolid;
            solidSurface = collider;
            capacity = maxCapacity;
            amount = initialAmount;
            initialized = false;
            InitializeState();
        }

        private void InitializeState()
        {
            if (initialized) return;
            if (!material || !surface || !float.IsFinite(capacity) || capacity <= 0 ||
                !float.IsFinite(amount) || amount < 0 || amount > capacity || solid && !solidSurface)
                throw new InvalidOperationException("Invalid matter volume: " + name);
            fullScale = surface.localScale;
            basePosition = surface.localPosition - Vector3.up * (fullScale.y * .5f);
            initialized = true;
            RefreshSurface();
        }

        public float TransferTo(MatterVolume receiver, float limit)
        {
            if (!isActiveAndEnabled || !receiver || !receiver.isActiveAndEnabled || receiver == this ||
                material != receiver.material || !float.IsFinite(limit) || limit <= 0) return 0;
            float moved = Mathf.Min(limit, amount, receiver.capacity - receiver.amount);
            if (!(moved > 0)) return 0;
            amount -= moved;
            receiver.amount += moved;
            RefreshSurface();
            receiver.RefreshSurface();
            return moved;
        }

        private void RefreshSurface()
        {
            float height = fullScale.y * (amount / capacity);
            surface.localScale = new Vector3(fullScale.x, Mathf.Max(.001f, height), fullScale.z);
            surface.localPosition = basePosition + Vector3.up * (height * .5f);
            surface.gameObject.SetActive(amount > .001f);
            if (solid) solidSurface.enabled = amount > .001f;
        }
    }
}
