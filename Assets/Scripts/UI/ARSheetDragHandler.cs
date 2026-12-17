using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NyawangSunda.UI
{
    public sealed class ARSheetDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public event Action<float> OnDragBegin;
        public event Action<float> OnDragging;
        public event Action<float> OnDragEnd;

        private float _startY;

        public void OnBeginDrag(PointerEventData eventData)
        {
            _startY = eventData.position.y;
            OnDragBegin?.Invoke(_startY);
        }

        public void OnDrag(PointerEventData eventData)
        {
            OnDragging?.Invoke(eventData.position.y);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            OnDragEnd?.Invoke(eventData.position.y - _startY);
        }
    }
}
