using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MochiGrove.PlayerUI
{
    [AddComponentMenu("")]
    public sealed class PlayerUiMapInput : MonoBehaviour, IDragHandler, IScrollHandler, IPointerClickHandler
    {
        internal Action<PointerEventData> Drag;
        internal Action<PointerEventData> Scroll;
        internal Action<PointerEventData> Click;

        public void OnDrag(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left) Drag?.Invoke(data);
        }

        public void OnScroll(PointerEventData data) => Scroll?.Invoke(data);
        public void OnPointerClick(PointerEventData data)
        {
            if (!data.dragging) Click?.Invoke(data);
        }
    }
}
