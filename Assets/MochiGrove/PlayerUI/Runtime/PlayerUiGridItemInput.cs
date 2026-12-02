using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MochiGrove.PlayerUI
{
    [AddComponentMenu("")]
    public sealed class PlayerUiGridItemInput : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        internal Action PointerEnter;
        internal Action PointerExit;
        internal Action<PointerEventData> Click;
        internal Action<PointerEventData> BeginDrag;
        internal Action<PointerEventData> Drag;
        internal Action<PointerEventData> EndDrag;

        public void OnPointerEnter(PointerEventData eventData) => PointerEnter?.Invoke();
        public void OnPointerExit(PointerEventData eventData) => PointerExit?.Invoke();
        public void OnPointerClick(PointerEventData eventData) => Click?.Invoke(eventData);
        public void OnBeginDrag(PointerEventData eventData) => BeginDrag?.Invoke(eventData);
        public void OnDrag(PointerEventData eventData) => Drag?.Invoke(eventData);
        public void OnEndDrag(PointerEventData eventData) => EndDrag?.Invoke(eventData);
    }
}
