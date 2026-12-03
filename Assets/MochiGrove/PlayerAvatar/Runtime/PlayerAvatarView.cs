using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MochiGrove.PlayerAvatar.Runtime
{
    [DisallowMultipleComponent]
    public sealed class PlayerAvatarView : MonoBehaviour
    {
        private readonly Dictionary<string, Transform> sockets = new();
        private readonly Dictionary<string, GameObject> instances = new();
        private readonly Dictionary<string, GameObject> prefabs = new();
        private Transform modelRoot;
        private AvatarBodyBindings bodyBindings;
        private uint? renderingLayerMask;

        public void Bind(Transform root, uint? previewRenderingLayerMask = null)
        {
            if (modelRoot == root && renderingLayerMask == previewRenderingLayerMask)
                return;

            ResetVisuals();
            modelRoot = root;
            bodyBindings = root ? root.GetComponentInParent<AvatarBodyBindings>() : null;
            renderingLayerMask = previewRenderingLayerMask;
            sockets.Clear();
            if (!modelRoot)
                return;

            foreach (var bone in modelRoot.GetComponentsInChildren<Transform>(true))
                sockets.TryAdd(bone.name, bone);
        }

        public bool SetSlot(string slot, GameObject attachmentPrefab) =>
            SetSlot(slot, slot switch
            {
                "head" => "head",
                "body" => "chest",
                "hands" => "hand_R",
                "feet" => "foot_R",
                "main-hand" => "hand_R",
                "off-hand" => "hand_L",
                "accessory" => bodyBindings ? "accessory" : "neck",
                _ => string.Empty
            }, attachmentPrefab);

        public bool SetSlot(string slot, string boneName, GameObject attachmentPrefab)
        {
            if (string.IsNullOrEmpty(slot))
                return false;
            if (!attachmentPrefab)
            {
                RemoveSlot(slot);
                return true;
            }

            if (!modelRoot || string.IsNullOrEmpty(boneName))
                return false;
            if ((!bodyBindings || !bodyBindings.TryGetSocket(boneName, out var socket)) &&
                (!sockets.TryGetValue(boneName, out socket) || !socket))
                return false;

            if (prefabs.TryGetValue(slot, out var previous) && previous == attachmentPrefab &&
                instances.TryGetValue(slot, out var current) && current && current.transform.parent == socket)
                return true;

            RemoveSlot(slot);
            var instance = Instantiate(attachmentPrefab, socket, false);
            foreach (var node in instance.GetComponentsInChildren<Transform>(true))
                node.gameObject.layer = modelRoot.gameObject.layer;

            if (renderingLayerMask.HasValue)
            {
                foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.renderingLayerMask = renderingLayerMask.Value;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            instances.Add(slot, instance);
            prefabs.Add(slot, attachmentPrefab);
            return true;
        }

        public void ResetVisuals()
        {
            foreach (var instance in instances.Values)
                Retire(instance);
            instances.Clear();
            prefabs.Clear();
        }

        private void RemoveSlot(string slot)
        {
            if (instances.Remove(slot, out var instance))
                Retire(instance);
            prefabs.Remove(slot);
        }

        private static void Retire(GameObject instance)
        {
            if (!instance)
                return;
            instance.SetActive(false);
            Destroy(instance);
        }

        private void OnDestroy() => ResetVisuals();
    }
}
