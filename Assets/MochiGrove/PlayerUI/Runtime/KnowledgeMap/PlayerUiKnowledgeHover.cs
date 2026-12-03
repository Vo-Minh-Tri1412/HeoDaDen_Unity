using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MochiGrove.PlayerUI
{
    [AddComponentMenu("")]
    internal sealed class PlayerUiKnowledgeHover : MonoBehaviour, IPointerMoveHandler, IPointerExitHandler
    {
        internal Action<PointerEventData> Move;
        internal Action Exit;

        public void OnPointerMove(PointerEventData eventData) => Move?.Invoke(eventData);
        public void OnPointerExit(PointerEventData eventData) => Exit?.Invoke();
        private void OnDisable() => Exit?.Invoke();
    }
}
