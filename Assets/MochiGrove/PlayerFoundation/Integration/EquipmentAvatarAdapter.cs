using System;
using System.Collections.Generic;
using MochiGrove.PlayerAvatar.Runtime;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerFoundation.Runtime;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Integration
{
    public sealed class EquipmentAvatarAdapter : MonoBehaviour, IFoundationAvatarBridge
    {
        [SerializeField] private Camera gameplayCamera;
        [SerializeField] private PlayerAvatarView gameplayView;
        [SerializeField] private EquipmentAvatarPreview preview;
        [SerializeField] private GameObject modelPrefab, podiumPrefab;
        [SerializeField] private AnimationClip idle;
        [SerializeField, Range(0, 31)] private int previewLayer = 31;
        private IReadOnlyDictionary<string, FoundationItem> items;
        private IReadOnlyList<EquipmentView> gear = Array.Empty<EquipmentView>();
        private int originalMask;
        private bool bound;
        public Texture Preview => preview ? preview.Texture : null;

        public void Bind(Transform modelRoot, IReadOnlyDictionary<string, FoundationItem> definitions)
        {
            if (!modelRoot || !gameplayCamera || !gameplayView || !preview || !modelPrefab || !idle)
                throw new InvalidOperationException("Foundation avatar bindings are incomplete.");
            items = definitions;
            gameplayView.Bind(modelRoot);
            originalMask = gameplayCamera.cullingMask;
            gameplayCamera.cullingMask &= ~(1 << previewLayer);
            bound = true;
        }

        public void Apply(IReadOnlyList<EquipmentView> equipped)
        {
            gear = equipped;
            foreach (var entry in gear)
            {
                var prefab = entry.Item.Id != null && items.TryGetValue(entry.Item.Id, out var item)
                    ? item.Attachment : null;
                string slot = Key(entry.Slot);
                if (!gameplayView.SetSlot(slot, prefab))
                    Debug.LogWarning("Missing avatar socket: " + slot, this);
                if (preview.Texture && !preview.SetSlot(slot, prefab))
                    Debug.LogWarning("Missing preview avatar socket: " + slot, this);
            }
        }

        public void SetPreviewOpen(bool open)
        {
            if (!open) { preview.Close(); return; }
            if (!preview.Open(modelPrefab, idle, previewLayer, podiumPrefab))
                throw new InvalidOperationException("Avatar preview failed to create its RenderTexture.");
            Apply(gear);
        }

        public void Rotate(float degrees) => preview.Rotate(degrees);
        public void Zoom(float scale) => preview.SetZoom(scale);
        public void ResetView() => preview.ResetView();

        public void Unbind()
        {
            if (preview) preview.Close();
            if (gameplayView) gameplayView.Bind(null);
            if (bound && gameplayCamera) gameplayCamera.cullingMask = originalMask;
            gear = Array.Empty<EquipmentView>();
            items = null;
            bound = false;
        }

        private static string Key(EquipmentSlot slot) => slot switch
        {
            EquipmentSlot.Head => "head",
            EquipmentSlot.Body => "body",
            EquipmentSlot.Hands => "hands",
            EquipmentSlot.Feet => "feet",
            EquipmentSlot.MainHand => "main-hand",
            EquipmentSlot.OffHand => "off-hand",
            EquipmentSlot.Accessory => "accessory",
            _ => ""
        };
    }
}
