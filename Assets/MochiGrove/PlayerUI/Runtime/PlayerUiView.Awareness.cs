using MochiGrove.Agents.Runtime.Awareness;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    public sealed partial class PlayerUiView
    {
        private const float AwarenessSpan = .10f;
        private AwarenessHud _awarenessHud;

        public IAwarenessHud BindAwareness(Camera camera, int observerCount)
        {
            if (_awarenessHud) return _awarenessHud;
            // The inventory HUD already builds its resolution-scaled hierarchy through PlayerUiLayout.
            var edge = PlayerUiLayout.Rect(_screens[PlayerUiScreen.Hud].Body, "AwarenessEdge", 0, 0, 0, 0);
            PlayerUiLayout.Stretch(edge);
            edge.pivot = Vector2.one * .5f;
            edge.offsetMin = new Vector2(58, 58);
            edge.offsetMax = new Vector2(-58, -58);
            _awarenessHud = edge.gameObject.AddComponent<AwarenessHud>();
            var slots = new AwarenessHudSlot[observerCount];
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = PlayerUiLayout.Dock(edge, $"Attention {i + 1}", Vector2.one * .5f, Vector2.zero, 1, 1);
                slots[i] = new AwarenessHudSlot(slot, BuildAwarenessArc(slot, "Arc", 64),
                    BuildAwarenessArc(slot, "Detection", 64), AwarenessSpan);
            }
            var hit = PlayerUiLayout.Dock(edge, "Incoming Hit", Vector2.one * .5f, Vector2.zero, 1, 1);
            _awarenessHud.Bind(camera, edge, slots, new AwarenessHudSlot(hit, BuildAwarenessArc(hit, "Arc", 94)));
            return _awarenessHud;
        }

        private Image BuildAwarenessArc(RectTransform slot, string label, float size)
        {
            var arc = PlayerUiLayout.Image(slot, label, -size * .5f, -size * .14f, size, size, Color.white);
            arc.sprite = _layout.RingSprite;
            arc.type = Image.Type.Filled;
            arc.fillMethod = Image.FillMethod.Radial360;
            arc.fillOrigin = (int)Image.Origin360.Top;
            arc.fillAmount = AwarenessSpan;
            arc.rectTransform.pivot = Vector2.one * .5f;
            arc.rectTransform.anchoredPosition = new Vector2(0, -size * .36f);
            arc.rectTransform.localRotation = Quaternion.Euler(0, 0, 180 * AwarenessSpan);
            return arc;
        }
    }
}
