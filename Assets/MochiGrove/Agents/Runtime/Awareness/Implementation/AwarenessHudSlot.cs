using System;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.Agents.Runtime.Awareness
{
    [Serializable]
    public sealed class AwarenessHudSlot
    {
        [SerializeField] private RectTransform root;
        [SerializeField] private Image cue;
        [SerializeField] private Image detectionFill;

        public AwarenessHudSlot(RectTransform root, Image cue, Image detectionFill = null)
        {
            this.root = root;
            this.cue = cue;
            this.detectionFill = detectionFill;
        }

        internal RectTransform Root => root;

        internal bool IsBoundTo(RectTransform edge, bool needsFill) =>
            root && root.parent == edge && cue && (cue.transform == root || cue.transform.IsChildOf(root)) &&
            (!needsFill || (detectionFill && detectionFill != cue && detectionFill.type == Image.Type.Filled &&
                detectionFill.transform.IsChildOf(root)));

        internal void Show(Vector2 position, Vector2 direction, Color color, float detection)
        {
            root.localPosition = new Vector3(position.x, position.y, root.localPosition.z);
            root.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-direction.x, direction.y) * Mathf.Rad2Deg);
            cue.color = color;
            if (detectionFill)
            {
                detectionFill.enabled = detection > 0;
                detectionFill.fillAmount = detection;
                detectionFill.color = color;
            }
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
        }

        internal void Hide()
        {
            if (root && root.gameObject.activeSelf) root.gameObject.SetActive(false);
        }
    }
}
